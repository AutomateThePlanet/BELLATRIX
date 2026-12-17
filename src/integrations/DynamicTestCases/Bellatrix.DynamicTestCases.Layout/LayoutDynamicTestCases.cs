// <copyright file="LayoutDynamicTestCases.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Layout;

namespace Bellatrix.DynamicTestCases.Layout;

/// <summary>
/// Registers the layout assertions handlers that add steps to the dynamic test cases. Call it once, e.g. from an assembly initialize method, together with the platform registration (WebDynamicTestCases, DesktopDynamicTestCases, ...).
/// </summary>
public static class LayoutDynamicTestCases
{
    public static void Add()
    {
        var dynamicTestCasesLayoutAssertionsExtensions = new DynamicTestCasesAssertionExtensions();
        dynamicTestCasesLayoutAssertionsExtensions.SubscribeToAll();
    }
}
