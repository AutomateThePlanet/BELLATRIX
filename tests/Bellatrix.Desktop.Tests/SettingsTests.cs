// <copyright file="SettingsTests.cs" company="Automate The Planet Ltd.">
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
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Desktop.Tests;

// Pure configuration tests: no app or Appium server needed.
[TestClass]
[TestCategory(Categories.CI)]
[TestCategory(Categories.Unit)]
public class SettingsTests
{
    [TestMethod]
    public void GetSectionByName_ReadsNestedSection()
    {
        var byName = ConfigurationService.GetSection<ExecutionSettings>("desktopSettings:executionSettings");

        Assert.AreEqual(ConfigurationService.GetSection<DesktopSettings>().ExecutionSettings.Url, byName.Url);
    }

    [TestMethod]
    public void AutomationName_IsNovaWindows_When_ConfiguredInTestSettings()
    {
        Assert.AreEqual("NovaWindows", ConfigurationService.GetSection<DesktopSettings>().ExecutionSettings.AutomationName);
    }

    // The server App.StartAppiumServer starts has the NovaWindows driver installed, so that is the default when a user config sets nothing.
    [TestMethod]
    public void AutomationName_DefaultsToNovaWindows_When_NotSetInConfig()
    {
        Assert.AreEqual("NovaWindows", new ExecutionSettings().AutomationName);
        Assert.AreEqual("NovaWindows", BindExecutionSettings(new Dictionary<string, string> { ["url"] = "http://127.0.0.1:4723" }).AutomationName);
    }

    // A user config that names WinAppDriver explicitly keeps it: the default only applies when the key is absent.
    [TestMethod]
    public void AutomationName_KeepsWinAppDriver_When_SetExplicitlyInConfig()
    {
        var settings = BindExecutionSettings(new Dictionary<string, string> { ["url"] = "http://127.0.0.1:4723", ["automationName"] = "WinAppDriver" });

        Assert.AreEqual("WinAppDriver", settings.AutomationName);
    }

    [TestMethod]
    public void AppName_ResolvesToConfiguredAppPath_IgnoringCase()
    {
        var appConfiguration = new Configuration.AppInitializationInfo { AppPath = "wpfsample" };

        ApplicationSettings.ResolveAppName(appConfiguration, appConfiguration.AppPath);

        Assert.AreEqual("WpfSample", appConfiguration.AppName);
        Assert.EndsWith(@"Demos\Wpf\WPFSampleApp.exe", appConfiguration.AppPath);
    }

    [TestMethod]
    public void AppPath_IsKept_When_NotAConfiguredAppName()
    {
        var appConfiguration = new Configuration.AppInitializationInfo { AppPath = Constants.WinFormsAppPath };

        ApplicationSettings.ResolveAppName(appConfiguration, appConfiguration.AppPath);

        Assert.IsNull(appConfiguration.AppName);
        Assert.EndsWith(@"Demos\WinForms\WindowsFormsSampleApp.exe", appConfiguration.AppPath);
    }

    private static ExecutionSettings BindExecutionSettings(Dictionary<string, string> values)
        => new ConfigurationBuilder().AddInMemoryCollection(values).Build().Get<ExecutionSettings>();
}
