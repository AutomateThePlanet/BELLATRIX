// <copyright file="TestExecutionEngine.cs" company="Automate The Planet Ltd.">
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
using System;
using Bellatrix.Desktop.Configuration;
using Bellatrix.Desktop.Services;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

namespace Bellatrix.Desktop;

public class TestExecutionEngine
{
    public void StartApp(AppInitializationInfo appConfiguration, ServicesCollection childContainer)
    {
        var currentContainer = ServicesCollection.Current;
        try
        {
            var wrappedWebDriver = WrappedWebDriverCreateService.Create(appConfiguration, childContainer);
            childContainer.RegisterInstance(wrappedWebDriver);
            if (!childContainer.IsRegistered<AppSessionService>())
            {
                childContainer.RegisterInstance(new AppSessionService());
            }

            var appSessionService = childContainer.Resolve<AppSessionService>();
            var appName = appConfiguration.AppName ?? appConfiguration.AppPath;
            appSessionService.Register(appName, wrappedWebDriver, appConfiguration, isPrimary: true);
            ////childContainer.RegisterInstance(new AppService(wrappedWebDriver));
            ////childContainer.RegisterInstance(new ComponentCreateService());
            childContainer.RegisterNull<int?>();
            childContainer.RegisterNull<IWebElement>();
            childContainer.RegisterNull<AppiumElement>();

            // Also register on Current (Main outside [Test]) so SetUp/TearDown don't auto-construct a driver.
            currentContainer.RegisterInstance(wrappedWebDriver);
            currentContainer.RegisterNull<int?>();
            currentContainer.RegisterNull<IWebElement>();
            currentContainer.RegisterNull<AppiumElement>();
            IsAppStartedCorrectly = true;
        }
        catch (Exception e)
        {
            e.PrintStackTrace();
            IsAppStartedCorrectly = false;
            throw;
        }
    }

    public bool IsAppStartedCorrectly { get; set; }

    public void Dispose(ServicesCollection childContainer) => DisposeDriverService.Dispose(childContainer);

    public void DisposeAll()
    {
        foreach (var childContainer in ServicesCollection.Current.GetChildServicesCollections())
        {
            var driver = childContainer.Resolve<WindowsDriver>();
            DisposeDriverService.Dispose(driver, childContainer);
        }
    }
}
