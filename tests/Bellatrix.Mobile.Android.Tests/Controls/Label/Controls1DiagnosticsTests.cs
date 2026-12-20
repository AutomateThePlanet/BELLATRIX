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
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Mobile.Android.Tests;

/// <summary>
/// Dumps the page source of the screen the Label tests start on (.view.Controls1), for issue #115. Not part of the CI run: the
/// Android job runs it (TestCategory=Diagnostic) before the CI-tagged tests and uploads what it writes (ANDROID_DIAGNOSTICS_DIR, in
/// the android-tests-results artifact), so a Label test that cannot find its label can be compared with the screen as it should be.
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
    [TestMethod]
    [TestCategory(Categories.Diagnostic)]
    public void Controls1_PageSource_IsDumped()
    {
        var dir = Environment.GetEnvironmentVariable("ANDROID_DIAGNOSTICS_DIR");
        if (string.IsNullOrEmpty(dir))
        {
            dir = Path.Combine(Path.GetTempPath(), "android-diagnostics");
        }

        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "controls1-page-source.xml"), App.AppService.PageSource);
    }
}
