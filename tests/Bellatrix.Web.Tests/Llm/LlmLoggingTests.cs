// <copyright file="LlmLoggingTests.cs" company="Automate The Planet Ltd.">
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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bellatrix.LLM.Snapshots.Lines;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class LlmLoggingTests
{
    // The logger formats its message with string.Format, so data inside the format string that contains braces throws a FormatException.
    private static readonly Regex InterpolatedLogCall = new Regex(@"Logger\s*\.\s*Log(Information|Warning|Error)\s*\(\s*(\$@?|@\$)""", RegexOptions.Compiled);

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void LoggingASnapshotLineWithBraces_DoesNotThrow_AndTheLlmCodeNeverPutsDataInTheFormatString()
    {
        // A snapshot line shows the visible text of the element in braces, and the text can have braces of its own.
        var records = new List<RawElementRecord>
        {
            new RawElementRecord { Tag = "main", Parent = -1, Visible = true },
            new RawElementRecord { Tag = "button", Parent = 0, Visible = true, OwnText = "Pay {amount} now", TextContent = "Pay {amount} now" },
        };
        var line = SnapshotLinesFormatter.Format(records).Entries.Single(e => e.Line.Contains("Pay")).Line;
        StringAssert.Contains(line, "{Pay {amount} now}");

        Logger.CurrentTestFullName.Value = nameof(LoggingASnapshotLineWithBraces_DoesNotThrow_AndTheLlmCodeNeverPutsDataInTheFormatString);
        try
        {
            Logger.LogInformation("[Attempt {0}] Selector failed: {1}", 1, line);
            Logger.LogWarning("✅ Suggest: {0}", line);
            Logger.LogError("❌ Failed to index {0}: {1}", line, line);

            StringAssert.Contains(Logger.GetLogs(), "Selector failed: " + line);
        }
        finally
        {
            Logger.CurrentTestFullName.Value = null;
        }

        // Every log call of the LLM code passes its data as format arguments (no interpolated format string): the LLM code of every project
        // and the self-healing warning of the Web, Desktop and Mobile components.
        var root = FindRepositoryRoot();
        var offenders = new List<string>();
        var sources = new[]
        {
            ("Bellatrix.LLM", "*.cs"),
            (Path.Combine("src", "Bellatrix.Web", "llm"), "*.cs"),
            (Path.Combine("src", "Bellatrix.Playwright", "llm"), "*.cs"),
            (Path.Combine("src", "Bellatrix.Desktop", "llm"), "*.cs"),
            (Path.Combine("src", "Bellatrix.Mobile", "llm"), "*.cs"),
            (Path.Combine("src", "Bellatrix.Web", "components", "core"), "Component.cs"),
            (Path.Combine("src", "Bellatrix.Desktop", "components", "Core"), "Component.cs"),
            (Path.Combine("src", "Bellatrix.Mobile", "components", "Core"), "Component.cs"),
        };
        foreach (var (folder, pattern) in sources)
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, folder), pattern, SearchOption.AllDirectories))
            {
                var relative = file.Substring(root.Length);
                if (relative.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar) || relative.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
                {
                    continue;
                }

                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    if (!lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal) && InterpolatedLogCall.IsMatch(lines[i]))
                    {
                        offenders.Add($"{relative}:{i + 1}");
                    }
                }
            }
        }

        Assert.AreEqual(0, offenders.Count, "Pass the values as format arguments: " + string.Join(", ", offenders));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "BellatrixTestFramework.sln")))
        {
            directory = directory.Parent;
        }

        if (directory == null)
        {
            Assert.Inconclusive("The source files are not next to the test assembly.");
        }

        return directory.FullName;
    }
}
