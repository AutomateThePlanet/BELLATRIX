// <copyright file="LocatorCandidateParserTests.cs" company="Automate The Planet Ltd.">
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
using System.Linq;
using Bellatrix.LLM.Locators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class LocatorCandidateParserTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Parse_ReadsRefAndRankedCandidates_FromJsonInAnyWrapping()
    {
        const string Json = "{\"ref\":\"n12\",\"candidates\":[{\"kind\":\"css\",\"value\":\"[data-testid='save']\"},{\"kind\":\"css\",\"value\":\"button[aria-label='Save']\",\"shadowPath\":[\"app-shell\",\"panel\"]},{\"kind\":\"xpath\",\"value\":\"//button[@data-testid='save']\"}]}";

        foreach (var reply in new[] { Json, "```json\n" + Json + "\n```", "Here you go:\n" + Json + "\nHope that helps." })
        {
            var parsed = LocatorCandidateParser.Parse(reply);

            Assert.AreEqual("n12", parsed.Ref, reply);
            Assert.AreEqual(3, parsed.Candidates.Count, reply);
            Assert.AreEqual("css", parsed.Candidates[0].Kind);
            Assert.AreEqual("[data-testid='save']", parsed.Candidates[0].Value);
            CollectionAssert.AreEqual(new[] { "app-shell", "panel" }, parsed.Candidates[1].ShadowPath);
            Assert.IsTrue(parsed.Candidates[2].IsXPath);
        }
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Parse_AcceptsOtherShapes_AndCapsAtThree()
    {
        var bareArray = LocatorCandidateParser.Parse("[{\"value\":\"//a[@id='x']\"},{\"kind\":\"css\",\"value\":\"#x\"}]");
        Assert.IsNull(bareArray.Ref);
        Assert.AreEqual("xpath", bareArray.Candidates[0].Kind, "a missing kind is read from the shape");
        Assert.AreEqual("css", bareArray.Candidates[1].Kind);

        var single = LocatorCandidateParser.Parse("{\"kind\":\"css\",\"value\":\"#save\"}");
        Assert.AreEqual("#save", single.Candidates.Single().Value);

        foreach (var plain in new[] { "//input[@name='q']", "xpath=//input[@name='q']", "  `//input[@name='q']`  " })
        {
            var parsed = LocatorCandidateParser.Parse(plain);
            Assert.AreEqual("xpath", parsed.Candidates.Single().Kind, plain);
            Assert.AreEqual("//input[@name='q']", parsed.Candidates.Single().Value, plain);
            Assert.IsNull(parsed.Ref, plain);
        }

        Assert.AreEqual("css", LocatorCandidateParser.Parse("css=.card-title").Candidates.Single().Kind);

        var many = LocatorCandidateParser.Parse("{\"candidates\":[{\"value\":\"#a\"},{\"value\":\"#a\"},{\"value\":\"#b\"},{\"value\":\"#c\"},{\"value\":\"#d\"}]}");
        CollectionAssert.AreEqual(new[] { "#a", "#b", "#c" }, many.Candidates.Select(c => c.Value).ToArray(), "duplicates are dropped, at most three are kept");
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Parse_GivesNothing_ForUnknownAndGarbage()
    {
        foreach (var reply in new[] { null, "", "   ", "Unknown", "I could not find that element on this page.", "{\"ref\":null,\"candidates\":[]}", "{ not json" })
        {
            Assert.AreEqual(0, LocatorCandidateParser.Parse(reply).Candidates.Count, reply);
        }
    }
}
