// <copyright file="LocatorPromptTests.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Web.LLM.Plugins;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class LocatorPromptTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void BuildLocatorPrompt_DoesNotPreferClass_AndPrefersTestIdBeforeId()
    {
        var prompt = new LocatorSkill().BuildLocatorPrompt("{}", "click the button", new List<string>());

        Assert.IsFalse(prompt.Contains("contains(@class", StringComparison.Ordinal));
        var testIdIndex = prompt.IndexOf("data-testid", StringComparison.Ordinal);
        var idIndex = prompt.IndexOf("@id", StringComparison.Ordinal);
        Assert.IsTrue(testIdIndex >= 0 && idIndex >= 0 && testIdIndex < idIndex);
    }
}
