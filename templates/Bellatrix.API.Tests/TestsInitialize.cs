using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Bellatrix;
using Bellatrix.Api.Configuration;
using Bellatrix.Utilities;
////using Microsoft.VisualStudio.TestTools.UnitTesting;
using NUnit.Framework;

[SetUpFixture]
public class TestsInitialize
{
    private static Process _testApiProcess;

    [OneTimeSetUp]
    public void AssemblyInitialize()
    {
        // TODO: Remove this code once you use your own web service! It is needed only to run the sample tests.
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            string workingDir = Path.Combine(ProcessProvider.GetEntryProcessApplicationPath(), "Demos", "TestAPI");
            // The only place the port is set is apiSettings.baseUrl in testFrameworkSettings; the test API is started on it.
            int port = new Uri(ConfigurationService.GetSection<ApiSettings>().BaseUrl).Port;
            // The test API of the Bellatrix.API.DemoApps package targets net6.0; it is built and run on net10.0 instead
            // (TargetFrameworks for the restore, TargetFramework for the build; its launch profile is replaced by the arguments below).
            _testApiProcess = ProcessProvider.StartProcess("dotnet", workingDir, $" run -p:TargetFrameworks=net10.0 -p:TargetFramework=net10.0 --no-launch-profile -- --urls http://127.0.0.1:{port} --environment Development", true);
            // "dotnet run" builds the test API before it listens; the default 30 s may not be enough.
            ProcessProvider.WaitPortToGetBusy(port, 180000);
        }
    }

    // TODO: Remove this code once you use your own web service! It is needed only to run the sample tests.
    [OneTimeTearDown]
    public void AssemblyCleanUp()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // CloseProcess only releases the handle: the test API (a child of "dotnet run") would keep running after the tests.
            ProcessProvider.StopProcessTree(_testApiProcess);
        }
    }

    // Uncomment if you want to use MSTest
    ////[TestClass]
    ////public class TestsInitialize
    ////{
    ////    private static Process _testApiProcess;

    ////    [AssemblyInitialize]
    ////    public static void AssemblyInitialize(TestContext testContext)
    ////    {
    ////        // TODO: Remove this code once you use your own web service! It is needed only to run the sample tests.
    ////        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    ////        {
    ////            string workingDir = Path.Combine(ProcessProvider.GetEntryProcessApplicationPath(), "Demos", "TestAPI");
    ////            // The only place the port is set is apiSettings.baseUrl in testFrameworkSettings; the test API is started on it.
    ////            int port = new Uri(ConfigurationService.GetSection<ApiSettings>().BaseUrl).Port;
    ////            // The test API of the Bellatrix.API.DemoApps package targets net6.0; it is built and run on net10.0 instead.
    ////            _testApiProcess = ProcessProvider.StartProcess("dotnet", workingDir, $" run -p:TargetFrameworks=net10.0 -p:TargetFramework=net10.0 --no-launch-profile -- --urls http://127.0.0.1:{port} --environment Development", true);
    ////            ProcessProvider.WaitPortToGetBusy(port, 180000);
    ////        }
    ////    }

    ////    // TODO: Remove this code once you use your own web service! It is needed only to run the sample tests.
    ////    [AssemblyCleanup]
    ////    public static void AssemblyCleanUp()
    ////    {
    ////        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    ////        {
    ////            ProcessProvider.StopProcessTree(_testApiProcess);
    ////        }
    ////    }
    ////}
}