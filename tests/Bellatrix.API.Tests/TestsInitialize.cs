// <copyright file="TestsInitialize.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Api;
using Bellatrix.Api.Configuration;
using Bellatrix.Utilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics;
using System.IO;

namespace Bellatrix.API.Tests;

[TestClass]
public class TestsInitialize
{
    private static Process _testApiProcess;

    [AssemblyInitialize]
    public static void AssemblyInitialize(TestContext testContext)
    {
        AllurePlugin.Add();
        string workingDir = Path.Combine(ProcessProvider.GetEntryProcessApplicationPath(), "Demos", "TestAPI");
        // The only place the port is set is apiSettings.baseUrl in testFrameworkSettings; the test API is started on it.
        int port = new Uri(ConfigurationService.GetSection<ApiSettings>().BaseUrl).Port;
        // The test API of the Bellatrix.API.DemoApps package targets net6.0; it is built and run on net10.0 instead
        // (TargetFrameworks for the restore, TargetFramework for the build; its launch profile is replaced by the arguments below).
        _testApiProcess = ProcessProvider.StartProcess("dotnet", workingDir, $" run -p:TargetFrameworks=net10.0 -p:TargetFramework=net10.0 --no-launch-profile -- --urls http://127.0.0.1:{port} --environment Development", true);
        // "dotnet run" builds the test API before it listens; the default 30 s is not enough on a CI runner.
        ProcessProvider.WaitPortToGetBusy(port, 180000);
    }

    [AssemblyCleanup]
    public static void AssemblyCleanUp()
    {
        // CloseProcess only releases the handle: the test API (a child of "dotnet run") would keep running after the tests.
        ProcessProvider.StopProcessTree(_testApiProcess);
    }
}