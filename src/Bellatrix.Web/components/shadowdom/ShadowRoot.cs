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

using Bellatrix.Web.Contracts;
using OpenQA.Selenium;
using System;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Linq;

namespace Bellatrix.Web.Components;
public class ShadowRoot : Component, IComponentInnerHtml
{
    public override IWebElement WrappedElement
    {
        get => new ShadowSearchContext(base.WrappedElement);
        set => base.WrappedElement = value;
    }

    public string InnerHtml => (string)((IJavaScriptExecutor)WrappedDriver).ExecuteScript("return arguments[0].innerHTML;", WrappedElement.GetShadowRoot());

    // Evidence (Chrome 159, chromedriver, ShadowRoot.FindElement): the "css selector" (By.Id, By.Name, By.ClassName, By.CssSelector),
    // "link text" and "partial link text" mechanisms work; "tag name" and "xpath" fail with "invalid locator".
    private static readonly string[] SupportedMechanisms = { "css selector", "link text", "partial link text" };

    internal static void EnsureFindStrategyIsSupported(FindStrategy by)
    {
        var mechanism = by.Convert().Mechanism;
        if (SupportedMechanisms.Contains(mechanism))
        {
            return;
        }

        var locator = mechanism == "xpath" ? "XPath" : $"The '{mechanism}' locator";
        throw new NotSupportedException($"{locator} is not supported inside a shadow root since BELLATRIX 5.0. Use CSS (CreateByCss, CreateById, CreateByClass, ...) or a role/aria-label based CSS selector.");
    }

    // The host element, whose searches go to its shadow root. Built only from public Selenium API: the host's driver
    // and element reference, and IWebElement.GetShadowRoot(). One ShadowRoot component per nesting level.
    private class ShadowSearchContext : IWebElement, IWrapsElement
    {
        private readonly IWebElement _host;

        public ShadowSearchContext(IWebElement host) => _host = host;

        public IWebElement WrappedElement => _host;

        public string TagName => _host.TagName;

        public string Text => _host.Text;

        public bool Enabled => _host.Enabled;

        public bool Selected => _host.Selected;

        public Point Location => _host.Location;

        public Size Size => _host.Size;

        public bool Displayed => _host.Displayed;

        public IWebElement FindElement(By by) => _host.GetShadowRoot().FindElement(by);

        public ReadOnlyCollection<IWebElement> FindElements(By by) => _host.GetShadowRoot().FindElements(by);

        public ISearchContext GetShadowRoot() => _host.GetShadowRoot();

        public void Clear() => _host.Clear();

        public void SendKeys(string text) => _host.SendKeys(text);

        public void Submit() => _host.Submit();

        public void Click() => _host.Click();

        public string GetAttribute(string attributeName) => _host.GetAttribute(attributeName);

        public string GetDomAttribute(string attributeName) => _host.GetDomAttribute(attributeName);

        public string GetDomProperty(string propertyName) => _host.GetDomProperty(propertyName);

        public string GetCssValue(string propertyName) => _host.GetCssValue(propertyName);

        public Screenshot GetScreenshot() => ((ITakesScreenshot)_host).GetScreenshot();
    }
}
