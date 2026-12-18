// <copyright file="LocatorCandidateValidatorTests.cs" company="Automate The Planet Ltd.">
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
using System.Linq;
using Bellatrix.LLM.Locators;
using Bellatrix.LLM.Snapshots.Lines;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class LocatorCandidateValidatorTests
{
    private static RawElementRecord Button(string text, params string[] hostChain) => new RawElementRecord
    {
        Tag = "button",
        Visible = true,
        OwnText = text,
        TextContent = text,
        Attrs = new Dictionary<string, string> { ["data-testid"] = "save" },
        HostChain = hostChain.ToList(),
    };

    private static LocatorCandidate Css(string value, params string[] shadowPath) => new LocatorCandidate { Kind = "css", Value = value, ShadowPath = shadowPath.ToList() };

    private static LocatorCandidate XPath(string value, params string[] shadowPath) => new LocatorCandidate { Kind = "xpath", Value = value, ShadowPath = shadowPath.ToList() };

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Validate_AppliesEveryCheck_OnePerRow()
    {
        var target = Button("Save");
        var other = Button("Cancel");
        var inShadow = Button("Save", "app-shell");

        // candidate, what the page says, the element picked, expected reason ("" = accepted)
        var rows = new (string Name, LocatorCandidate Candidate, ProbeResult Found, RawElementRecord Target, string Reason)[]
        {
            ("unique and on target", Css("[data-testid='save']"), new ProbeResult { Matches = 1, Only = target }, target, ""),
            ("no match", Css("[data-testid='save']"), new ProbeResult { Matches = 0 }, target, "matched no element"),
            ("two matches", Css("[data-testid='save']"), new ProbeResult { Matches = 2 }, target, "2 elements"),
            ("another element", Css("[data-testid='save']"), new ProbeResult { Matches = 1, Only = other }, target, "another element"),
            ("lookup failed", Css("[data-testid='save'"), new ProbeResult { Error = "invalid selector" }, target, "could not run"),
            ("generated id", Css("[id='ember1234567']"), new ProbeResult { Matches = 1, Only = target }, target, "generated"),
            ("generated class", Css(".css-1m3qz4e"), new ProbeResult { Matches = 1, Only = target }, target, "generated"),
            ("positional css", Css("li:nth-child(2) button"), new ProbeResult { Matches = 1, Only = target }, target, "positional"),
            ("positional xpath", XPath("(//button)[2]"), new ProbeResult { Matches = 1, Only = target }, target, "positional"),
            ("state", Css("button[aria-checked='true']"), new ProbeResult { Matches = 1, Only = target }, target, "state"),
            ("xpath with a shadow path", XPath("//button[@data-testid='save']", "app-shell"), new ProbeResult { Matches = 1, Only = inShadow }, inShadow, "XPath is not supported inside a shadow root"),
            ("xpath for an element in a shadow root", XPath("//button[@data-testid='save']"), new ProbeResult { Matches = 1, Only = inShadow }, inShadow, "XPath is not supported inside a shadow root"),
            ("digits in free text are data", XPath("//button[normalize-space()='Add 15 items']"), new ProbeResult { Matches = 1, Only = target }, target, ""),
        };

        foreach (var row in rows)
        {
            var probe = new FakeProbe((hosts, kind, value) => row.Found);

            var result = LocatorCandidateValidator.Validate(new[] { row.Candidate }, row.Target, probe);

            if (row.Reason.Length == 0)
            {
                Assert.AreEqual(1, result.Accepted.Count, row.Name);
            }
            else
            {
                Assert.AreEqual(0, result.Accepted.Count, row.Name);
                StringAssert.Contains(result.Rejected.Single().Reason, row.Reason, row.Name);
            }
        }
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Validate_FollowsShadowPathHostByHost_AndKeepsTheOrder()
    {
        var target = Button("Save", "app-shell");
        var shell = new RawElementRecord { Tag = "app-shell", Visible = true };
        var probe = new FakeProbe((hosts, kind, value) =>
        {
            if (hosts.Count == 0 && value == "app-shell")
            {
                return new ProbeResult { Matches = 1, Only = shell };
            }

            if (hosts.Count == 0 && value == "div.host")
            {
                return new ProbeResult { Matches = 2 };
            }

            return hosts.SequenceEqual(new[] { "app-shell" }) && value == "[data-testid='save']" ? new ProbeResult { Matches = 1, Only = target } : new ProbeResult { Matches = 0 };
        });

        var candidates = new[]
        {
            Css("[data-testid='save']"),                  // not found at document level
            Css("[data-testid='save']", "div.host"),      // the host matches two elements
            Css("[data-testid='save']", "app-shell"),     // the one that works
            Css("button", "app-shell"),                   // nothing found below the host
        };

        var result = LocatorCandidateValidator.Validate(candidates, target, probe);

        Assert.AreEqual(1, result.Accepted.Count);
        CollectionAssert.AreEqual(new[] { "app-shell" }, result.Accepted[0].ShadowPath);
        StringAssert.Contains(result.Rejected[1].Reason, "host");
        Assert.IsTrue(probe.Calls.Contains("|css|app-shell"), "the host is looked up in the document first");
        Assert.IsTrue(probe.Calls.Contains("app-shell|css|[data-testid='save']"), "the selector is looked up below the host");
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Validate_WithoutAnElementReference_AcceptsWhatIsUnique_AndKeepsThree()
    {
        var found = Button("Save");
        var probe = new FakeProbe((hosts, kind, value) => new ProbeResult { Matches = 1, Only = found });
        var candidates = new[] { Css("#a"), Css("#b"), Css("#c"), Css("#d") };

        var result = LocatorCandidateValidator.Validate(candidates, null, probe);

        Assert.IsFalse(result.OnTargetChecked);
        CollectionAssert.AreEqual(new[] { "#a", "#b", "#c" }, result.Accepted.Select(c => c.Value).ToArray());
    }
}
