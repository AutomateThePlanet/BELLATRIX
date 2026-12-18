// <copyright file="ByXpath.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.LLM.Locators;
using Bellatrix.Playwright.Locators;

namespace Bellatrix.Playwright;

/// <summary>
/// A CSS selector inside shadow roots: the host selectors are followed one after the other and the selector is looked up
/// below the last host (Playwright CSS goes through open shadow roots). Needs open shadow roots.
/// </summary>
public class FindShadowPathStrategy : FindStrategy
{
    private readonly IReadOnlyList<string> _hosts;

    public FindShadowPathStrategy(IEnumerable<string> hosts, string value)
        : base(value)
    {
        _hosts = hosts.ToList();
    }

    /// <summary>The strategy that finds a locator candidate: CSS, XPath, or CSS inside shadow roots.</summary>
    public static FindStrategy From(LocatorCandidate candidate)
    {
        if (candidate.ShadowPath.Count > 0)
        {
            return new FindShadowPathStrategy(candidate.ShadowPath, candidate.Value);
        }

        return candidate.IsXPath ? new FindXpathStrategy(candidate.Value) : new FindCssStrategy(candidate.Value);
    }

    public override WebElement Resolve(BrowserPage searchContext)
    {
        var element = searchContext.Locate($"css={_hosts[0]}");
        return Below(element, _hosts.Skip(1));
    }

    public override WebElement Resolve(WebElement searchContext)
    {
        return Below(searchContext, _hosts);
    }

    private WebElement Below(WebElement element, IEnumerable<string> hosts)
    {
        foreach (var host in hosts)
        {
            element = element.Locate($"css={host}");
        }

        return element.Locate($"css={Value}");
    }

    public override string ToString()
    {
        return $"CSS = {Value} (in shadow roots of {string.Join(" > ", _hosts)})";
    }
}
