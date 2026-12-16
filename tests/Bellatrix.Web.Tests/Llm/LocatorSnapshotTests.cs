// <copyright file="LocatorSnapshotTests.cs" company="Automate The Planet Ltd.">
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
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
[Browser(BrowserType.EdgeHeadless, Lifecycle.ReuseIfStarted)]
[AllureSuite("LLM")]
public class LocatorSnapshotTests : MSTest.WebTest
{
    public override void TestInit() => App.Navigation.NavigateToLocalPage(ConfigurationService.GetSection<TestPagesSettings>().ShadowDOMPage);

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void GetLocatorSnapshot_ReturnsCompactLinesInDocumentOrder()
    {
        var snapshot = App.Browser.GetLocatorSnapshot();
        var legacySnapshot = App.Browser.GetCurrentViewSnapshot();
        var lines = snapshot.Split('\n');

        Console.WriteLine($"locator snapshot: {lines.Length} lines, ~{(snapshot.Length + 3) / 4} tokens; current snapshot: ~{(legacySnapshot.Length + 3) / 4} tokens");
        Console.WriteLine(string.Join("\n", lines.Take(15)));

        Assert.IsTrue(lines[0].StartsWith("n1 ", StringComparison.Ordinal), snapshot);
        Assert.IsFalse(snapshot.Contains("\"class\":", StringComparison.Ordinal), snapshot);
        Assert.IsFalse(Regex.IsMatch(snapshot, @"\b(css-|sc-)\w|data-v-|_ngcontent|:r\d+:"), snapshot);
        Assert.IsTrue(lines.Any(x => x.Contains(" [S:", StringComparison.Ordinal)), snapshot);

        var last = -1;
        foreach (var marker in new[] { "This is a Shadow DOM Testing Page.", "Select element inside the shadow root.", "The next shadow root is more complex" })
        {
            var at = snapshot.IndexOf(marker, last + 1, StringComparison.Ordinal);
            Assert.IsGreaterThan(last, at, $"'{marker}' is missing or out of order in:\n{snapshot}");
            last = at;
        }

        Assert.IsLessThan(legacySnapshot.Length, snapshot.Length);
    }
}
