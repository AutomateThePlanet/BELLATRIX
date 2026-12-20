// <copyright file="Controls1DiagnosticsTests.cs" company="Automate The Planet Ltd.">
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
using System;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Mobile.Android.Tests;

/// <summary>
/// Diagnostics for issue #115 (the label "textColorPrimary" is not found in ApiDemos). Not part of the CI run: the Android job runs
/// these (TestCategory=Diagnostic) before the CI-tagged tests and uploads what they write (ANDROID_DIAGNOSTICS_DIR, in the
/// android-tests-results artifact): the page source of the screen at .view.Controls1, and for several ways of looking the label up,
/// whether it was found, and the page source afterwards. They never fail on a missing label.
/// </summary>
[TestClass]
[Android(Constants.AndroidNativeAppPath,
    "",
    Constants.AndroidDefaultAndroidVersion,
    Constants.AndroidDefaultDeviceName,
    ".view.Controls1",
    Lifecycle.RestartEveryTime)]
[AllureSuite("Label Control")]
[AllureFeature("Diagnostics")]
public class Controls1DiagnosticsTests : MSTest.AndroidTest
{
    private const string Text = "textColorPrimary";

    [TestMethod]
    [TestCategory(Categories.Diagnostic)]
    public void Controls1_PageSource_IsDumped()
    {
        Write("controls1-start.xml", App.AppService.PageSource);
    }

    [TestMethod]
    [TestCategory(Categories.Diagnostic)]
    public void Lookup_EmptySelectorContainer_AsCreateByTextDoes()
        => Lookup("empty-selector", $"new UiScrollable(new UiSelector()).scrollIntoView(new UiSelector().text(\"{Text}\"));");

    [TestMethod]
    [TestCategory(Categories.Diagnostic)]
    public void Lookup_ScrollableContainer()
        => Lookup("scrollable-container", $"new UiScrollable(new UiSelector().scrollable(true)).scrollIntoView(new UiSelector().text(\"{Text}\"));");

    [TestMethod]
    [TestCategory(Categories.Diagnostic)]
    public void Lookup_ScrollableContainer_VerticalList()
        => Lookup("scrollable-vertical", $"new UiScrollable(new UiSelector().scrollable(true)).setAsVerticalList().scrollIntoView(new UiSelector().text(\"{Text}\"));");

    [TestMethod]
    [TestCategory(Categories.Diagnostic)]
    public void Lookup_ScrollViewContainer()
        => Lookup("scrollview-class", $"new UiScrollable(new UiSelector().className(\"android.widget.ScrollView\")).scrollIntoView(new UiSelector().text(\"{Text}\"));");

    [TestMethod]
    [TestCategory(Categories.Diagnostic)]
    public void Lookup_TextContains_EmptySelectorContainer()
        => Lookup("contains-empty-selector", $"new UiScrollable(new UiSelector()).scrollIntoView(new UiSelector().textContains(\"{Text}\"));");

    private void Lookup(string name, string uiAutomator)
    {
        var clock = Stopwatch.StartNew();
        string result;
        try
        {
            var label = App.Components.CreateByAndroidUIAutomator<Label>(uiAutomator);
            result = $"FOUND, GetText() = '{label.GetText()}'";
        }
        catch (Exception ex)
        {
            result = $"NOT FOUND: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}";
        }

        Write($"lookup-{name}.txt", $"{uiAutomator}{Environment.NewLine}{result}{Environment.NewLine}after {clock.Elapsed}{Environment.NewLine}");
        Write($"lookup-{name}-after.xml", PageSourceOrError());
    }

    private string PageSourceOrError()
    {
        try
        {
            return App.AppService.PageSource;
        }
        catch (Exception ex)
        {
            return $"<!-- page source failed: {ex.Message.Split('\n')[0]} -->";
        }
    }

    /// <summary>Writes what the app shows when a Label test cannot find its label (called from the two quarantined-then-retried tests).</summary>
    public static void DumpFailure(string name, Func<string> pageSource, Func<string> activity)
    {
        string source;
        string current;
        try { source = pageSource(); } catch (Exception ex) { source = $"<!-- page source failed: {ex.Message.Split('\n')[0]} -->"; }
        try { current = activity(); } catch (Exception ex) { current = $"activity failed: {ex.Message.Split('\n')[0]}"; }
        Write($"failure-{name}.xml", source);
        Write($"failure-{name}-activity.txt", current);
    }

    private static void Write(string fileName, string content)
    {
        var dir = Environment.GetEnvironmentVariable("ANDROID_DIAGNOSTICS_DIR");
        if (string.IsNullOrEmpty(dir))
        {
            dir = Path.Combine(Path.GetTempPath(), "android-diagnostics");
        }

        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, fileName), content);
    }
}
