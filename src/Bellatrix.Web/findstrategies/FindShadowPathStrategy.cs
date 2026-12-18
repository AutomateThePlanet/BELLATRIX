// <copyright file="FindShadowPathStrategy.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.LLM.Locators;
using OpenQA.Selenium;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Bellatrix.Web;

/// <summary>
/// A CSS selector inside shadow roots: each host selector is looked up in the root reached so far (CSS only, one root per hop)
/// and the selector in the innermost shadow root. Needs open shadow roots.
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

    public override By Convert()
    {
        var hosts = _hosts;
        var css = Value;

        ISearchContext Innermost(ISearchContext context)
        {
            foreach (var host in hosts)
            {
                context = context.FindElement(By.CssSelector(host)).GetShadowRoot();
            }

            return context;
        }

        return new ShadowPathBy(
            context => Innermost(context).FindElement(By.CssSelector(css)),
            context => Innermost(context).FindElements(By.CssSelector(css)));
    }

    // By has only a protected constructor for custom finders.
    private sealed class ShadowPathBy : By
    {
        public ShadowPathBy(Func<ISearchContext, IWebElement> findElement, Func<ISearchContext, ReadOnlyCollection<IWebElement>> findElements)
            : base(findElement, findElements)
        {
        }
    }

    public override string ToString()
    {
        return $"CSS = {Value} (in shadow roots of {string.Join(" > ", _hosts)})";
    }
}
