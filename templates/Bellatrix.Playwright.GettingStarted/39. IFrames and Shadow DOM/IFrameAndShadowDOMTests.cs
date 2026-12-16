using Bellatrix.Playwright.Components;
using Bellatrix.Playwright.Enums;
using Microsoft.Playwright;
using NUnit.Framework.Internal;
using Assert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace Bellatrix.Playwright.GettingStarted;

[TestFixture]
[Browser(BrowserTypes.Chrome, Lifecycle.ReuseIfStarted)]
public class IFrameAndShadowDOMTests : NUnit.WebTest
{
    [Test]
    public void TestFindingIFramesOnThePage()
    {
        App.Navigation.Navigate("https://www.w3schools.com/tags/tryit.asp?filename=tryhtml_iframe");
        App.Components.CreateById<Button>("accept-choices").Click();

        // If you create a Frame component, it automatically will start searching for elements inside an <iframe> html element
        // You can work with iframes in bellatrix.playwright module as if they were any other component
        var parentIFrame = App.Components.CreateByXpath<Frame>("//iframe[@id='iframeResult']");

        // This <iframe> is located inside the parentIFrame
        var iframe = parentIFrame.CreateByXpath<Frame>("//iframe[@src='https://www.w3schools.com']");

        // This button is located inside iframe
        iframe.CreateByXpath<Button>("//div[@id='accept-choices']").Click();

        // In case you want to reuse the component locating logic, but stop looking inside the <iframe>, you can use the As<Component>() method;
        // It will automatically switch to using normal locating strategies and you will stop being able to pierce the <iframe>
        var iframeAsDiv = iframe.As<Div>();
        iframeAsDiv.CreateByXpath<Heading>("//preceding-sibling::h1").ValidateInnerTextContains("The iframe element");

        // Again, if you create a 'normal' component and want to reuse it, this time to search inside it, as if it is <iframe>, you use As<Component>() method again
        var iframeAsNormalComponent = parentIFrame.CreateByXpath<Div>("//iframe[@src='https://www.w3schools.com']");
        var iframeAsFrame = iframeAsNormalComponent.As<Frame>();

        Assert.IsTrue(iframeAsFrame.CreateByXpath<Div>("//div[@id='subtopnav']//a[@title='HTML Tutorial']").InnerText.Equals("HTML"));
    }

    [Test]
    public void TestFindingElementsInShadowDOM()
    {
        App.Navigation.Navigate("https://web.dev/articles/shadowdom-v1");
        var iframe = App.Components.CreateByXpath<Frame>("//iframe[contains(@src, 'raw/fancy-tabs-demo.html')]");
        iframe.ScrollToVisible();

        // Inside a shadow root BELLATRIX supports only CSS locators (XPath is not supported there since 5.0).
        // Create one ShadowRoot component per nesting level and find the elements in it with CSS.

        // Let's test a simply shadow DOM:
        // <div id="tabs">
        //   <slot id="tabsSlot" name="title"></slot>
        // </div>
        // <div id="panels">
        //   <slot id="panelsSlot"></slot>
        // </div>

        var shadowRoot = iframe.CreateByCss<ShadowRoot>("fancy-tabs");

        var elementInShadow = shadowRoot.CreateByCss<Div>("#tabs #tabsSlot");

        // What if we wanted to go back in the DOM? CSS cannot do that, but an XPath relative to an element
        // that is already inside the shadow DOM works.
        var parentInShadow = elementInShadow.CreateByXpath<Div>("./parent::div");

        var slot = parentInShadow.CreateByCss<Div>("slot");

        Assert.IsTrue(slot.GetAttribute("name").Equals("title"));

        // A ShadowRoot itself accepts CSS locators only; XPath on it throws NotSupportedException.
    }
}
