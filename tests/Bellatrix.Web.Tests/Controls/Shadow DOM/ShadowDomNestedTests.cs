// <copyright file="ShadowDomNestedTests.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Web.Components;
using Bellatrix.Web.Tests.Controls.Table;
using Microsoft.TeamFoundation.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Controls.ShadowDom;

[TestClass]
[Browser(BrowserType.EdgeHeadless, Lifecycle.ReuseIfStarted)]
public class ShadowDomNestedTests : MSTest.WebTest
{
    public override void TestInit()
    {
        base.TestInit();

        App.Navigation.NavigateToLocalPage(ConfigurationService.GetSection<TestPagesSettings>().ShadowDOMNestedPage);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void FindingElementWithCss_AtDepthThree()
    {
        var outer = App.Components.CreateById<ShadowRoot>("outerHost");
        var middle = outer.CreateByCss<ShadowRoot>("#middleHost");
        var inner = middle.CreateByCss<ShadowRoot>("#innerHost");

        var deepButton = inner.CreateByCss<Button>("#deepButton");

        Assert.AreEqual("Deep button", deepButton.InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void CreateAllByCss_InsideShadowRoot_ReturnsAllMatches()
    {
        var middle = App.Components.CreateById<ShadowRoot>("outerHost").CreateByCss<ShadowRoot>("#middleHost");

        var items = middle.CreateAllByCss<Span>("li.item");

        Assert.AreEqual(3, items.Count());
        Assert.AreEqual("Two", items[1].InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ChainingFromDepthTwoComponent_FindsElementsAtDepthTwoAndThree()
    {
        var middle = App.Components.CreateById<ShadowRoot>("outerHost").CreateByCss<ShadowRoot>("#middleHost");

        var levelTwoLabel = middle.CreateByCss<Span>("#level2Label");
        var levelThreeLabel = middle.CreateByCss<ShadowRoot>("#innerHost").CreateByCss<Span>("#level3Label");

        Assert.AreEqual("Level 2", levelTwoLabel.InnerText);
        Assert.AreEqual("Level 3", levelThreeLabel.InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void SlottedElement_IsFoundInLightDomOfTheHost_AndTheSlotInTheShadowRoot()
    {
        var shadowRoot = App.Components.CreateById<ShadowRoot>("slotHost");

        var slot = shadowRoot.CreateByCss<Div>("slot");
        var slottedButton = App.Components.CreateById<Div>("slotHost").CreateById<Button>("slottedButton");

        Assert.IsTrue(slot.IsPresent);
        Assert.AreEqual("Slotted button", slottedButton.InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ClosedShadowRoot_IsSearchedThroughTheDriver()
    {
        var closedButton = App.Components.CreateById<ShadowRoot>("closedHost").CreateByCss<Button>("#closedButton");

        Assert.AreEqual("Closed button", closedButton.InnerText);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void SupportedStrategies_OnShadowRoot_FindElements()
    {
        var outer = App.Components.CreateById<ShadowRoot>("outerHost");

        Assert.AreEqual("Level 1", outer.CreateById<Span>("level1Label").InnerText);
        Assert.AreEqual("Level 1", outer.CreateByClass<Span>("level").InnerText);
        Assert.AreEqual("Outer link", outer.CreateByLinkText<Anchor>("Outer link").InnerText);
        Assert.IsTrue(outer.CreateByCss<TextField>("[name='outerInput']").IsPresent);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void CreateByTag_OnShadowRoot_ThrowsNotSupported()
    {
        var outer = App.Components.CreateById<ShadowRoot>("outerHost");

        var exception = Assert.ThrowsExactly<NotSupportedException>(() => outer.CreateByTag<Span>("span"));
        StringAssert.Contains(exception.Message, "not supported inside a shadow root");
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void CreateByInnerTextContaining_OnShadowRoot_ThrowsNotSupported()
    {
        var outer = App.Components.CreateById<ShadowRoot>("outerHost");

        Assert.ThrowsExactly<NotSupportedException>(() => outer.CreateByInnerTextContaining<Span>("Level"));
    }
}
