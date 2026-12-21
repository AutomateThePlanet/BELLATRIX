// <copyright file="Categories.cs" company="Automate The Planet Ltd.">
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
namespace Bellatrix.Desktop.Tests;

public static class Categories
{
    public const string CI = "CI";
    // Tests excluded from the CI runs until their issue is resolved; the issue number is next to the attribute.
    public const string Quarantine = "Quarantine";
    public const string Layout = "Layout";
    public const string Desktop = "Desktop";

    // Tests that need no desktop session, no app, no WinAppDriver and no Appium. Only these run in the Windows CI workflow
    // (filter: Unit and none of Desktop, WPF, WinForms, Universal). Never put Unit on a test that derives from DesktopTest.
    public const string Unit = "Unit";
    
    public const string WPF = "WPF";
    public const string WinForms = "WinForms";
    public const string Universal = "Universal";
}
