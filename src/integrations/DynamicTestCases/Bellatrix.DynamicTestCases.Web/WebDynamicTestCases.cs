// <copyright file="WebDynamicTestCases.cs" company="Automate The Planet Ltd.">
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
using System.Collections.Generic;
using Bellatrix.Web.Controls.EventHandlers;
using Bellatrix.Web.Extensions.Controls.Controls.EventHandlers;
using Bellatrix.Web.EventHandlers.DynamicTestCases;

namespace Bellatrix.DynamicTestCases.Web;

/// <summary>
/// Registers the dynamic test cases plugin, the element event handlers and the validate extensions handlers for Bellatrix.Web. Call it once, e.g. from an assembly initialize method.
/// </summary>
public static class WebDynamicTestCases
{
    public static void Add()
    {
        DynamicTestCasesPlugin.Add();

        var dynamicTestCasesValidateExtensions = new DynamicTestCasesValidateExtensionsEventHandlers();
        dynamicTestCasesValidateExtensions.SubscribeToAll();

        var elementEventHandlers = new List<ComponentEventHandlers>()
                                   {
                                       new DynamicTestCasesTextFieldEventHandlers(),
                                       new DynamicTestCasesDateEventHandlers(),
                                       new DynamicTestCasesColorEventHandlers(),
                                       new DynamicTestCasesCheckboxEventHandlers(),
                                       new DynamicTestCasesDateTimeLocalEventHandlers(),
                                       new DynamicTestCasesElementEventHandlers(),
                                       new DynamicTestCasesEmailEventHandlers(),
                                       new DynamicTestCasesInputFileEventHandlers(),
                                       new DynamicTestCasesMonthEventHandlers(),
                                       new DynamicTestCasesNumberEventHandlers(),
                                       new DynamicTestCasesPasswordEventHandlers(),
                                       new DynamicTestCasesPhoneEventHandlers(),
                                       new DynamicTestCasesRangeEventHandlers(),
                                       new DynamicTestCasesSearchEventHandlers(),
                                       new DynamicTestCasesSelectEventHandlers(),
                                       new DynamicTestCasesTextAreaEventHandlers(),
                                       new DynamicTestCasesTimeEventHandlers(),
                                       new DynamicTestCasesUrlEventHandlers(),
                                       new DynamicTestCasesWeekEventHandlers(),
                                   };
        foreach (var elementEventHandler in elementEventHandlers)
        {
            elementEventHandler.SubscribeToAll();
        }
    }
}
