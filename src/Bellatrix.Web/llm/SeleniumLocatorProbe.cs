// <copyright file="SeleniumLocatorProbe.cs" company="Automate The Planet Ltd.">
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
// <note>This file is part of an academic research project exploring autonomous test agents using LLMs and Semantic Kernel.
// The architecture and agent logic are original contributions by Anton Angelov, forming the foundation for a PhD dissertation.
// Please cite or credit appropriately if reusing in academic or commercial work.</note>
using Bellatrix.LLM.Locators;
using OpenQA.Selenium;
using System.Collections.Generic;

namespace Bellatrix.Web.LLM;

/// <summary>
/// The browser side of the locator checks for Selenium: runs the lookup in the page (open shadow roots followed host by host,
/// XPath only in the document) and, for exactly one match, the collector's record of that element.
/// </summary>
public sealed class SeleniumLocatorProbe : ILocatorProbe
{
    private readonly IWebDriver _driver;

    public SeleniumLocatorProbe(IWebDriver driver) => _driver = driver;

    public ProbeResult Probe(IReadOnlyList<string> hostPath, string kind, string value)
    {
        try
        {
            var json = ((IJavaScriptExecutor)_driver).ExecuteScript(
                "return (" + LocatorProbeScript.Function + ")(arguments[0]);",
                LocatorProbeScript.Arguments(hostPath, kind, value)) as string;
            return LocatorProbeScript.Parse(json);
        }
        catch (WebDriverException ex)
        {
            return new ProbeResult { Error = ex.Message };
        }
    }
}
