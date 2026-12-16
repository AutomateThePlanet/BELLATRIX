using Bellatrix.Web.Components;
using NUnit.Framework;

namespace Bellatrix.Web.GettingStarted;

[TestFixture]
public class ShadowDomTests : NUnit.WebTest
{
    [Test]
    public void TestFindingElementsInShadowDOM()
    {
        App.Navigation.Navigate("https://web.dev/articles/shadowdom-v1");
        var iframe = App.Components.CreateByXpath<Frame>("//iframe[contains(@src, 'raw/fancy-tabs-demo.html')]");
        iframe.ScrollToVisible();
        App.Browser.SwitchToFrame(iframe);

        // Inside a shadow root BELLATRIX supports only CSS locators (XPath is not supported there since 5.0).
        // Create one ShadowRoot component per nesting level and find the elements in it with CSS.

        // Let's test a simply shadow DOM:
        // <div id="tabs">
        //   <slot id="tabsSlot" name="title"></slot>
        // </div>
        // <div id="panels">
        //   <slot id="panelsSlot"></slot>
        // </div>

        var shadowRoot = App.Components.CreateByCss<ShadowRoot>("fancy-tabs");

        var elementInShadow = shadowRoot.CreateByCss<Div>("#tabs #tabsSlot");

        // What if we wanted to go back in the DOM? CSS cannot do that, but an XPath relative to an element
        // that is already inside the shadow DOM works.
        var parentInShadow = elementInShadow.CreateByXpath<Div>("./parent::div");

        var slot = parentInShadow.CreateByCss<Div>("slot");

        Assert.That(slot.GetAttribute("name").Equals("title"));

        // A ShadowRoot itself accepts CSS locators only; XPath on it throws NotSupportedException.
    }
}
