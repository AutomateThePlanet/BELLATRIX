// <copyright file="ShadowDomTests.cs" company="Automate The Planet Ltd.">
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

using System;
using System.Linq;
using Bellatrix.Web.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Controls.ShadowDom;

[TestClass]
[Browser(BrowserType.Chrome, Lifecycle.ReuseIfStarted)]
public class ShadowDomTests : MSTest.WebTest
{
    public override void TestInit()
    {
        base.TestInit();

        var url = ConfigurationService.GetSection<TestPagesSettings>().ShadowDOMPage;
        App.Navigation.NavigateToLocalPage(url);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void CreatingShadowRootComponent()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("basicShadowHost");

        Assert.IsFalse(string.IsNullOrEmpty(shadowRoot.InnerHtml));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void FindingElementWithCss_Basic()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("basicShadowHost");
        var select = shadowRoot.CreateByCss<Select>("[name='select']");

        select.SelectByText("Is");

        Assert.AreEqual("Is", select.GetSelected().InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void CreateByXpath_OnShadowRoot_ThrowsNotSupported()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("basicShadowHost");

        var exception = Assert.ThrowsExactly<NotSupportedException>(() => shadowRoot.CreateByXpath<Select>(".//select[@name='select']"));
        StringAssert.Contains(exception.Message, "not supported inside a shadow root");
        Assert.IsFalse(exception.Message.Contains("BELLATRIX 5", StringComparison.Ordinal) || exception.Message.Contains("5.0", StringComparison.Ordinal));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void CreateAllByXpath_OnShadowRoot_ThrowsNotSupported()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("complexShadowHost");

        Assert.ThrowsExactly<NotSupportedException>(() => shadowRoot.CreateAllByXpath<Anchor>(".//a[@href='#edit']"));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void DirectlyFindingElementInNestedShadowRoot_WithCss()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("complexShadowHost");
        var firstActionsRoot = shadowRoot.CreateByCss<ShadowRoot>("tbody tr:first-child td:last-child > div");

        var firstEditAnchor = firstActionsRoot.CreateByCss<Anchor>("[href='#edit']");
        Assert.AreEqual("edit", firstEditAnchor.InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void FindingElementWithXpathFromElementInsideShadowRoot_UsesNativeSearch()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("complexShadowHost");

        var table = shadowRoot.CreateByCss<Grid>("[id='shadowTable']");
        var firstHeader = table.CreateByXpath<Span>(".//thead//th[1]/span");

        Assert.AreEqual("Last Name", firstHeader.InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void FindingElementByAnotherElementInNestedShadowRoot_WithCss()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("complexShadowHost");

        var table = shadowRoot.CreateByCss<Grid>("[id='shadowTable']");

        var row = table.CreateAllByCss<GridRow>("tbody tr").First(r => r.InnerHtml.Contains("jsmith@gmail.com"));

        var actionsRoot = row.CreateByCss<ShadowRoot>("td:last-child > div");
        var edit = actionsRoot.CreateByCss<Anchor>("[href='#edit']");
        Assert.AreEqual("edit", edit.InnerText);
    }
}
