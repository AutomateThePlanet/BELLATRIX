// <copyright file="ApiDynamicTestCases.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Api;

namespace Bellatrix.DynamicTestCases.Api;

/// <summary>
/// Registers the dynamic test cases plugin and the API assert extensions handlers for Bellatrix.Api. Call it once, e.g. from an assembly initialize method.
/// </summary>
public static class ApiDynamicTestCases
{
    public static void Add()
    {
        DynamicTestCasesPlugin.Add();

        var dynamicTestCasesAssertExtensions = new DynamicTestCasesAssertExtensions();
        dynamicTestCasesAssertExtensions.SubscribeToAll();
    }
}
