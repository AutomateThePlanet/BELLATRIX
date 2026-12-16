// <copyright file="ShadowRoot.cs" company="Automate The Planet Ltd.">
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

using Bellatrix.Playwright.Contracts;

namespace Bellatrix.Playwright.Components;
public class ShadowRoot : Component, IComponentInnerHtml
{
    public string InnerHtml => WrappedElement.Evaluate<string>("element => element.shadowRoot ? element.shadowRoot.innerHTML : null");

    internal static void EnsureFindStrategyIsSupported(FindStrategy by)
    {
        if (by is FindXpathStrategy)
        {
            throw new NotSupportedException("XPath is not supported inside a shadow root since BELLATRIX 5.0. Use CSS (CreateByCss, CreateById, CreateByClass, ...) or a role/aria-label based CSS selector.");
        }
    }
}
