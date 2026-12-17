// <copyright file="AndroidDynamicTestCases.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Mobile.EventHandlers.Android;
using Bellatrix.Mobile.Android;
using Bellatrix.Mobile.DynamicTestCases.Android;

namespace Bellatrix.DynamicTestCases.Mobile;

/// <summary>
/// Registers the dynamic test cases plugin, the element event handlers and the validate extensions handlers for Bellatrix.Mobile (Android). Call it once, e.g. from an assembly initialize method.
/// </summary>
public static class AndroidDynamicTestCases
{
    public static void Add()
    {
        DynamicTestCasesPlugin.Add();

        var bddLoggingValidateExtensions = new DynamicTestCasesValidateExtensions();
        bddLoggingValidateExtensions.SubscribeToAll();

        var elementEventHandlers = new List<ComponentEventHandlers>
                                   {
                                       new DynamicTestCasesButtonEventHandlers(),
                                       new DynamicTestCasesRadioButtonEventHandlers(),
                                       new DynamicTestCasesCheckboxEventHandlers(),
                                       new DynamicTestCasesToggleButtonEventHandlers(),
                                       new DynamicTestCasesTextFieldEventHandlers(),
                                       new DynamicTestCasesComboBoxEventHandlers(),
                                       new DynamicTestCasesPasswordEventHandlers(),
                                       new DynamicTestCasesImageButtonEventHandlers(),
                                       new DynamicTestCasesSwitchEventHandlers(),
                                       new DynamicTestCasesNumberEventHandlers(),
                                       new DynamicTestCasesSeekBarEventHandlers(),
                                   };
        foreach (var elementEventHandler in elementEventHandlers)
        {
            elementEventHandler.SubscribeToAll();
        }
    }
}
