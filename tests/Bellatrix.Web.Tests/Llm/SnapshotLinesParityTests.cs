// <copyright file="SnapshotLinesParityTests.cs" company="Automate The Planet Ltd.">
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
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Bellatrix.LLM.Snapshots.Lines;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class SnapshotLinesParityTests
{
    // SHA-256 of snapshot-lines-collector.js in BELLATRIX-Agent at 541e93cae232a552837c0dfb289e3f4d50432738 (LF line endings).
    private const string AgentCollectorSha256 = "95c24715e4c28e9d03d381c5f6b1a045839bcc7ea3f6bd7f0d7299f0a35c3bbe";

    [TestMethod]
    [TestCategory(Categories.CI)]
    [DataRow("react-hashed")]
    [DataRow("shadow-dom")]
    [DataRow("deep-wrappers")]
    public void Formatter_ReproducesTheAgentGoldenLines(string fixture)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "Llm", "Fixtures");
        var records = RawElementRecord.ParseArray(File.ReadAllText(Path.Combine(dir, fixture + ".records.json")));
        var expected = File.ReadAllText(Path.Combine(dir, fixture + ".lines.txt")).Replace("\r\n", "\n").TrimEnd('\n');

        Assert.AreEqual(expected, SnapshotLinesFormatter.Format(records).Text);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void EmbeddedCollectorScript_MatchesTheAgentCollector()
    {
        var script = SnapshotLinesCollector.Script.Replace("\r\n", "\n");
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(script))).ToLowerInvariant();

        Assert.AreEqual(AgentCollectorSha256, hash);
    }
}
