// <copyright file="ProcessCleanupServiceTests.cs" company="Automate The Planet Ltd.">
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
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Bellatrix.Utilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests;

// No browser is started. The "drivers" are renamed copies of ping.exe whose names contain "chromedriver": one is started by this
// test process (so it belongs to this test run), the other is detached from it (like a driver started by the user).
[TestClass]
public class ProcessCleanupServiceTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void DescendantProcessIdsContainOnlyProcessesStartedByThisProcess()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("The fake driver processes are Windows executables.");
        }

        using var fakes = new FakeDrivers();

        var descendants = ProcessCleanupService.GetDescendantProcessIds(Environment.ProcessId);

        Assert.Contains(fakes.Owned.Id, descendants);
        Assert.DoesNotContain(fakes.Detached.Id, descendants);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void KillPreviousDriversKillsOnlyDriversStartedByThisTestRun()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("The fake driver processes are Windows executables.");
        }

        var startDate = DateTime.Now;
        using var fakes = new FakeDrivers();

        ProcessCleanupService.KillPreviousDriversAndBrowsersOsAgnostic(null);
        Assert.IsFalse(fakes.Owned.WaitForExit(500), "Nothing may be killed while no driver was started (no start time).");

        ProcessCleanupService.KillPreviousDriversAndBrowsersOsAgnostic(startDate);

        Assert.IsTrue(fakes.Owned.WaitForExit(10000), "The driver started by this test process should be killed.");
        Assert.IsFalse(fakes.Detached.HasExited, "A driver started by somebody else must survive.");
    }

    private sealed class FakeDrivers : IDisposable
    {
        private readonly List<string> _files = new();

        public FakeDrivers()
        {
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var ownedPath = CopyPing("chromedriver-bellatrix-owned-" + suffix);
            var detachedPath = CopyPing("chromedriver-bellatrix-detached-" + suffix);

            Owned = Process.Start(new ProcessStartInfo(ownedPath, "-n 120 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true });

            // cmd starts the process and exits, so the new process is no longer below this test process in the process tree.
            using var launcher = Process.Start(new ProcessStartInfo("cmd.exe", $"/c start \"\" /b \"{detachedPath}\" -n 120 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true });
            launcher.WaitForExit(10000);
            Detached = WaitForProcess(Path.GetFileNameWithoutExtension(detachedPath));
        }

        public Process Owned { get; }

        public Process Detached { get; }

        public void Dispose()
        {
            foreach (var process in new[] { Owned, Detached })
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit(5000);
                    }
                }
                catch (Exception)
                {
                    // already gone
                }

                process.Dispose();
            }

            foreach (var file in _files)
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception)
                {
                    // best effort, it is in the temp folder
                }
            }
        }

        private string CopyPing(string name)
        {
            var path = Path.Combine(Path.GetTempPath(), name + ".exe");
            File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), path, true);
            _files.Add(path);
            return path;
        }

        private static Process WaitForProcess(string name)
        {
            for (var i = 0; i < 50; i++)
            {
                var process = Process.GetProcessesByName(name).FirstOrDefault();
                if (process != null)
                {
                    return process;
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException($"Process {name} did not start.");
        }
    }
}
