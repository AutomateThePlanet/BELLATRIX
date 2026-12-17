// <copyright file="ProcessCleanupService.cs" company="Automate The Planet Ltd.">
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
// <author>Miriam Kyoseva</author>
// <site>https://bellatrix.solutions/</site>

using Bellatrix.Playwright.Settings;
using Bellatrix.Utilities;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Bellatrix.Playwright.Services;
public static class ProcessCleanupService
{
    private static readonly WebSettings ProcessCleanupSettings = ConfigurationService.GetSection<WebSettings>();
    private static readonly bool IsParallelExecutionEnabled = ProcessCleanupSettings?.IsParallelExecutionEnabled ?? false;

    public static void KillPreviousBrowsersOsAgnostic(DateTime? executionStartDate)
    {
        var browsersToCheck = new List<string>
        {
            "chrome",
            "chromium",
            "msedge",
            "firefox",
            // playwright stands for webkit
            "playwright",
        };

        KillProcessStartedAfterTime(browsersToCheck, executionStartDate);
    }

    public static void KillAllBrowsersAdnChildProcessesWindows()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            var osxProcessesToCheck = new List<string>
            {
                "Chromium",
                "Google Chrome",
                "Microsoft Edge",
                "firefox",
                "Playwright"
            };

            KillProcessStartedAfterTime(osxProcessesToCheck, DisposeBrowserService.TestRunStartTime);
        }

        if (IsParallelExecutionEnabled)
        {
            return;
        }

        var browsersToCheck = new List<string>
        {
            "chrome",
            "chromium",
            "msedge",
            "firefox",
            // playwright stands for webkit
            "playwright",
        };

        KillAllProcessesStartedAfterTime(browsersToCheck, DisposeBrowserService.TestRunStartTime);
    }

    private static void KillAllProcessesStartedAfterTime(List<string> processesToKill, DateTime? executionStartDate)
    {
        var ownedProcessIds = GetOwnedProcessIds(executionStartDate);
        var processes = Process.GetProcesses().Where(p => ownedProcessIds.Contains(p.Id) && processesToKill.Any(x => p.ProcessName.ToLower().Contains(x)));

        foreach (var process in processes)
        {
            try
            {
                if (!OperatingSystem.IsWindows())
                {
                    continue;
                }

                var children = process.GetChildProcesses();
                foreach (var child in children)
                {
                    if (child.StartTime > executionStartDate) child.Kill();
                }

                if(process.StartTime > executionStartDate) process.Kill();
            }
            catch (Exception ex)
            {
                ex.PrintStackTrace();
            }
        }
    }

    private static void KillProcessStartedAfterTime(List<string> processesToKill, DateTime? executionStartDate)
    {
        var ownedProcessIds = GetOwnedProcessIds(executionStartDate);
        var processes = Process.GetProcesses().Where(p => ownedProcessIds.Contains(p.Id) && processesToKill.Any(x => p.ProcessName.ToLower().Contains(x)));
        foreach (var process in processes)
        {
            try
            {
                Debug.WriteLine(process.ProcessName);
                if (process.StartTime > executionStartDate)
                {
                    process.Kill();
                }
            }
            catch (Exception ex)
            {
                ex.PrintStackTrace();
            }
        }
    }

    /// <summary>
    /// Ids of all processes below the given one in the process tree (children, grandchildren, ...), not including the process itself.
    /// The browsers of a test run are started by the Playwright driver, which is started by the test process, so they are in this set;
    /// a browser the user or another tool started is not. Returns an empty set when the process tree cannot be read.
    /// </summary>
    public static HashSet<int> GetDescendantProcessIds(int rootProcessId)
    {
        var parentIds = GetParentProcessIds();
        var descendants = new HashSet<int>();
        var pending = new Queue<int>();
        pending.Enqueue(rootProcessId);

        while (pending.Count > 0)
        {
            var parentId = pending.Dequeue();
            foreach (var pair in parentIds)
            {
                if (pair.Value == parentId && pair.Key != rootProcessId && descendants.Add(pair.Key))
                {
                    pending.Enqueue(pair.Key);
                }
            }
        }

        return descendants;
    }

    // Only processes started by this test run may be killed: nothing is eligible until a browser was started (start time set).
    private static HashSet<int> GetOwnedProcessIds(DateTime? executionStartDate)
    {
        return executionStartDate == null ? new HashSet<int>() : GetDescendantProcessIds(Environment.ProcessId);
    }

    private static Dictionary<int, int> GetParentProcessIds()
    {
        var parentIds = new Dictionary<int, int>();
        try
        {
            if (OperatingSystem.IsWindows())
            {
                ReadParentProcessIdsWindows(parentIds);
            }
            else
            {
                ReadParentProcessIdsPs(parentIds);
            }
        }
        catch (Exception ex)
        {
            ex.PrintStackTrace();
            parentIds.Clear();
        }

        return parentIds;
    }

    [SupportedOSPlatform("windows")]
    private static void ReadParentProcessIdsWindows(Dictionary<int, int> parentIds)
    {
        using var searcher = new ManagementObjectSearcher("SELECT ProcessId, ParentProcessId FROM Win32_Process");
        foreach (var process in searcher.Get())
        {
            parentIds[Convert.ToInt32(process["ProcessId"])] = Convert.ToInt32(process["ParentProcessId"]);
        }
    }

    private static void ReadParentProcessIdsPs(Dictionary<int, int> parentIds)
    {
        using var ps = Process.Start(new ProcessStartInfo("ps", "-A -o pid= -o ppid=") { RedirectStandardOutput = true, UseShellExecute = false });
        var output = ps.StandardOutput.ReadToEnd();
        ps.WaitForExit();

        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && int.TryParse(parts[0], out var pid) && int.TryParse(parts[1], out var parentPid))
            {
                parentIds[pid] = parentPid;
            }
        }
    }
}
