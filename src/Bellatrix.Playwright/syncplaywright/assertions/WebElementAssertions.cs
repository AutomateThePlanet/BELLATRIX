// <copyright file="WebElementAssertions.cs" company="Automate The Planet Ltd.">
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

using System.Text.RegularExpressions;

namespace Bellatrix.Playwright.SyncPlaywright;

public class WebElementAssertions
{
    public WebElementAssertions(WebElement element)
    {
        Element = element;
        NativeAssertions = Expect(Element.WrappedLocator);
    }

    public WebElement Element { get; init; }
    public ILocatorAssertions NativeAssertions { get; init; }

    public WebElementAssertions Not
    {
        get
        {
            _ = NativeAssertions.Not;
            return this;
        }
    }

    public void ToBeAttached(LocatorAssertionsToBeAttachedOptions options = null)
    {
        NativeAssertions.ToBeAttachedAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeChecked(LocatorAssertionsToBeCheckedOptions options = null)
    {
        NativeAssertions.ToBeCheckedAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeDisabled(LocatorAssertionsToBeDisabledOptions options = null)
    {
        NativeAssertions.ToBeDisabledAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeEditable(LocatorAssertionsToBeEditableOptions options = null)
    {
        NativeAssertions.ToBeEditableAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeEmpty(LocatorAssertionsToBeEmptyOptions options = null)
    {
        NativeAssertions.ToBeEmptyAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeEnabled(LocatorAssertionsToBeEnabledOptions options = null)
    {
        NativeAssertions.ToBeEnabledAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeFocused(LocatorAssertionsToBeFocusedOptions options = null)
    {
        NativeAssertions.ToBeFocusedAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeHidden(LocatorAssertionsToBeHiddenOptions options = null)
    {
        NativeAssertions.ToBeHiddenAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeInViewport(LocatorAssertionsToBeInViewportOptions options = null)
    {
        NativeAssertions.ToBeInViewportAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToBeVisible(LocatorAssertionsToBeVisibleOptions options = null)
    {
        NativeAssertions.ToBeVisibleAsync(options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToContainText(string expected, LocatorAssertionsToContainTextOptions options = null)
    {
        NativeAssertions.ToContainTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToContainText(Regex expected, LocatorAssertionsToContainTextOptions options = null)
    {
        NativeAssertions.ToContainTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToContainText(IEnumerable<string> expected, LocatorAssertionsToContainTextOptions options = null)
    {
        NativeAssertions.ToContainTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToContainText(IEnumerable<Regex> expected, LocatorAssertionsToContainTextOptions options = null)
    {
        NativeAssertions.ToContainTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveAttribute(string name, string value, LocatorAssertionsToHaveAttributeOptions options = null)
    {
        NativeAssertions.ToHaveAttributeAsync(name, value, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveAttribute(string name, Regex value, LocatorAssertionsToHaveAttributeOptions options = null)
    {
        NativeAssertions.ToHaveAttributeAsync(name, value, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveClass(string expected, LocatorAssertionsToHaveClassOptions options = null)
    {
        NativeAssertions.ToHaveClassAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveClass(Regex expected, LocatorAssertionsToHaveClassOptions options = null)
    {
        NativeAssertions.ToHaveClassAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveClass(IEnumerable<string> expected, LocatorAssertionsToHaveClassOptions options = null)
    {
        NativeAssertions.ToHaveClassAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveClass(IEnumerable<Regex> expected, LocatorAssertionsToHaveClassOptions options = null)
    {
        NativeAssertions.ToHaveClassAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveCount(int count, LocatorAssertionsToHaveCountOptions options = null)
    {
        NativeAssertions.ToHaveCountAsync(count, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveCSS(string name, string value, LocatorAssertionsToHaveCSSOptions options = null)
    {
        NativeAssertions.ToHaveCSSAsync(name, value, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveCSS(string name, Regex value, LocatorAssertionsToHaveCSSOptions options = null)
    {
        NativeAssertions.ToHaveCSSAsync(name, value, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveId(string id, LocatorAssertionsToHaveIdOptions options = null)
    {
        NativeAssertions.ToHaveIdAsync(id, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveId(Regex id, LocatorAssertionsToHaveIdOptions options = null)
    {
        NativeAssertions.ToHaveIdAsync(id, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveJSProperty(string name, object value, LocatorAssertionsToHaveJSPropertyOptions options = null)
    {
        NativeAssertions.ToHaveJSPropertyAsync(name, value, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveText(string expected, LocatorAssertionsToHaveTextOptions options = null)
    {
        NativeAssertions.ToHaveTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveText(Regex expected, LocatorAssertionsToHaveTextOptions options = null)
    {
        NativeAssertions.ToHaveTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveText(IEnumerable<string> expected, LocatorAssertionsToHaveTextOptions options = null)
    {
        NativeAssertions.ToHaveTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();

    }

    public void ToHaveText(IEnumerable<Regex> expected, LocatorAssertionsToHaveTextOptions options = null)
    {
        NativeAssertions.ToHaveTextAsync(expected, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveValue(string value, LocatorAssertionsToHaveValueOptions options = null)
    {
        NativeAssertions.ToHaveValueAsync(value, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveValue(Regex value, LocatorAssertionsToHaveValueOptions options = null)
    {
        NativeAssertions.ToHaveValueAsync(value, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveValues(IEnumerable<string> values, LocatorAssertionsToHaveValuesOptions options = null)
    {
        NativeAssertions.ToHaveValuesAsync(values, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void ToHaveValues(IEnumerable<Regex> values, LocatorAssertionsToHaveValuesOptions options = null)
    {
        NativeAssertions.ToHaveValuesAsync(values, options).ConfigureAwait(false).GetAwaiter().GetResult();
    }
}
