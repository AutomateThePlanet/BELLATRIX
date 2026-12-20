// <copyright file="App.cs" company="Automate The Planet Ltd.">
// Copyright 2025 Automate The Planet Ltd.
// Licensed under the Apache License, Version 2.0 (the "License");
// You may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// </copyright>
// <author>Anton Angelov</author>
// <site>https://bellatrix.solutions/</site>
using Bellatrix;
using Bellatrix.Assertions;
using Bellatrix.AWS;
using Bellatrix.CognitiveServices;
using Bellatrix.Desktop.Configuration;
using Bellatrix.Desktop.EventHandlers;
using Bellatrix.Desktop.PageObjects;
using Bellatrix.Desktop.Services;
using Bellatrix.DynamicTestCases;
using Bellatrix.LLM;
using Bellatrix.Plugins;
using Bellatrix.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using OpenQA.Selenium.Appium.Service;
using OpenQA.Selenium.Appium.Service.Options;

namespace Bellatrix.Desktop;

public class App : IDisposable
{
    public App()
    {
        ServicesCollection.Main.RegisterInstance<IViewSnapshotProvider>(AppService);
    }
    private static readonly bool ShouldStartLocalService = ConfigurationService.GetSection<DesktopSettings>().ExecutionSettings.ShouldStartLocalService;
    private static Process _appiumServerProcess;

    public AppService AppService => ServicesCollection.Current.Resolve<AppService>();
    public ComponentWaitService Wait => ServicesCollection.Current.Resolve<ComponentWaitService>();
    public ComponentCreateService Components => ServicesCollection.Current.Resolve<ComponentCreateService>();

    public DynamicTestCasesService TestCases => ServicesCollection.Current.Resolve<DynamicTestCasesService>();
    public ComputerVision ComputerVision => ServicesCollection.Current.Resolve<ComputerVision>();
    public FormRecognizer FormRecognizer => ServicesCollection.Current.Resolve<FormRecognizer>();
    public AWSServicesFactory AWS => ServicesCollection.Current.Resolve<AWSServicesFactory>();
    public IAssert Assert => ServicesCollection.Current.Resolve<IAssert>();

    public static void StartAppiumServer()
    {
        if (!ShouldStartLocalService)
        {
            return;
        }

        var uri = new Uri(ConfigurationService.GetSection<DesktopSettings>().ExecutionSettings.Url);

        switch (AppiumServerCheck.Check(uri))
        {
            case AppiumServerState.AppiumServer:
                Logger.LogInformation("An Appium server already answers on port {0}; it is used and not started again.", uri.Port);
                return;
            case AppiumServerState.PortInUse:
                throw new InvalidOperationException($"Port {uri.Port} (executionSettings.url {uri}) is already in use by something that does not answer as an Appium server on /status. Stop it or change the port in the Desktop settings.");
        }

        var appiumPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm");
        if (!Directory.Exists(appiumPath))
        {
            throw new ArgumentException("Node.js is not installed on the machine. To use BELLATRIX Desktop libraries you need to install it first. You can download it from here: https://nodejs.org/en/download");
        }

        var appiumPs1Path = Path.Combine(appiumPath, "appium.ps1");

        // Minimum Appium Version Check
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy RemoteSigned -File \"{appiumPs1Path}\" -v",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            }
        };

        process.Start();
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();

        if (Version.TryParse(output, out var version) && version < new Version(3, 0, 0))
        {
            throw new ArgumentException("Appium version 3.0.0 or higher is required. Please update Appium by running: npm install -g appium@latest");
        }

        process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy RemoteSigned -File \"{appiumPs1Path}\" driver list --installed --json",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            }
        };

        process.Start();
        output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        var json = System.Text.Json.JsonDocument.Parse(output);
        // TODO: remove latestVersion when Appium 3 version is officially out
        if (!json.RootElement.TryGetProperty("novawindows", out var driver))
        {
            Console.WriteLine("NovaWindows driver not found. Installing...");
            Process.Start(
                "powershell.exe",
                $"-NoProfile -ExecutionPolicy RemoteSigned -File \"{appiumPs1Path}\" driver install --source=npm appium-novawindows-driver"
            )?.WaitForExit();
        }
        else
        {
            // TODO: Cache latest version in a temporary file, check the latest version of the npm package
            Console.WriteLine("Updating NovaWindows driver to latest version...");
            Process.Start(
                "powershell.exe",
                $"-NoProfile -ExecutionPolicy RemoteSigned -File \"{appiumPs1Path}\" driver update novawindows"
            )?.WaitForExit();
        }

        _appiumServerProcess = ProcessProvider.StartProcess(
            "powershell.exe",
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            $"-NoProfile -ExecutionPolicy RemoteSigned -File \"{appiumPs1Path}\" -a {uri.Host} -p {uri.Port} --allow-insecure=novawindows:power_shell",
            true);

        ProcessProvider.WaitPortToGetBusy(uri.Port);
    }

    public static void StopAppiumServer()
    {
        // CloseProcess only releases the handle; the server (powershell.exe running appium, and the node process below it) started by StartAppiumServer is stopped with its child processes.
        ProcessProvider.StopProcessTree(_appiumServerProcess);
    }

    public void AddAdditionalCapability(string name, object value)
    {
        string fullClassName = DetermineTestClassFullNameAttributes();
        var dictionary = ServicesCollection.Main.Resolve<Dictionary<string, object>>($"caps-{fullClassName}") ?? new Dictionary<string, object>();
        dictionary.Add(name, value);
        ServicesCollection.Main.RegisterInstance(dictionary, $"caps-{fullClassName}");
    }

    public void AddElementEventHandler<TComponentsEventHandler>()
        where TComponentsEventHandler : ComponentEventHandlers
    {
        var elementEventHandler = (TComponentsEventHandler)Activator.CreateInstance(typeof(TComponentsEventHandler));
        elementEventHandler?.SubscribeToAll();
    }

    public void RemoveElementEventHandler<TComponentsEventHandler>()
        where TComponentsEventHandler : ComponentEventHandlers
    {
        var elementEventHandler = (TComponentsEventHandler)Activator.CreateInstance(typeof(TComponentsEventHandler));
        elementEventHandler?.UnsubscribeToAll();
    }

    public void AddPlugin<TExecutionExtension>()
        where TExecutionExtension : Plugin
    {
        ServicesCollection.Current.RegisterType<Plugin, TExecutionExtension>(Guid.NewGuid().ToString());
    }

    public static readonly TimeSpan AppExitTimeout = TimeSpan.FromSeconds(15);

    // Makes appName the active app of the current test class. Starts it (RestartEveryTime) if it is not open yet.
    // appName is a key from desktopSettings.applicationsSettings or an app path. The app is closed after the test.
    public void SwitchApp(string appName)
    {
        var container = ServicesCollection.Current;
        if (!container.IsRegistered<AppSessionService>())
        {
            container.RegisterInstance(new AppSessionService());
        }

        var appSessionService = container.Resolve<AppSessionService>();
        if (!appSessionService.Contains(appName))
        {
            var primaryAppConfiguration = container.IsRegistered<AppInitializationInfo>() ? container.Resolve<AppInitializationInfo>() : null;
            var appConfiguration = new AppInitializationInfo
            {
                AppPath = appName,
                Lifecycle = Lifecycle.RestartEveryTime,
                AppiumOptions = new OpenQA.Selenium.Appium.AppiumOptions(),
                ClassFullName = primaryAppConfiguration?.ClassFullName,
            };
            ApplicationSettings.ResolveAppName(appConfiguration, appName);
            var driver = WrappedWebDriverCreateService.Create(appConfiguration, container);
            appSessionService.Register(appName, driver, appConfiguration, isPrimary: false);
        }

        appSessionService.Activate(appName, container);
        Logger.LogInformation("Switched to app '{0}'", appName);
    }

    // Closes appName through the UI, then waits up to AppExitTimeout for its process to exit and kills it if needed.
    // Never throws. Killing needs the Appium power_shell insecure feature.
    public void CloseOrKill(string appName, Action closeThroughUi)
    {
        try
        {
            closeThroughUi?.Invoke();
        }
        catch (Exception ex)
        {
            Logger.LogWarning("Couldn't close {0} through the UI: {1}", appName, ex.Message);
        }

        try
        {
            var container = ServicesCollection.Current;
            if (container.IsRegistered<AppSessionService>())
            {
                container.Resolve<AppSessionService>().EnsureExited(appName, AppExitTimeout);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("Couldn't verify that {0} exited (is power_shell allowed on the Appium server?): {1}", appName, ex.Message);
        }
    }

    public void Dispose()
    {
        DisposeDriverService.DisposeAll();
        GC.SuppressFinalize(this);
    }

    public TPage Create<TPage>()
        where TPage : DesktopPage
    {
        TPage page = ServicesCollection.Current.Resolve<TPage>();
        return page;
    }

    private string DetermineTestClassFullNameAttributes()
    {
        string fullClassName = string.Empty;
        var callStackTrace = new StackTrace();
        var currentAssembly = GetType().Assembly;

        foreach (var frame in callStackTrace.GetFrames())
        {
            var frameMethodInfo = frame.GetMethod() as MethodInfo;
            if (!frameMethodInfo?.ReflectedType?.Assembly.Equals(currentAssembly) == true &&
                frameMethodInfo.Name.Equals("TestsArrange") || frameMethodInfo.Name.Equals("ScenarioInitialize"))
            {
                fullClassName = frameMethodInfo.DeclaringType.FullName;
                break;
            }
        }

        return fullClassName;
    }
}