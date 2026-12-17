// <copyright file="PlaywrightBugReporting.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Playwright.Controls.EventHandlers;
using Bellatrix.Playwright.Extensions.Controls.Controls.EventHandlers;
using Bellatrix.Playwright.EventHandlers.DynamicTestCases;

namespace Bellatrix.BugReporting.Playwright;

/// <summary>
/// Registers the bug reporting plugin, the element event handlers and the validate extensions handlers for Bellatrix.Playwright. Call it once, e.g. from an assembly initialize method.
/// </summary>
public static class PlaywrightBugReporting
{
    public static void Add()
    {
        BugReportingPlugin.Add();

        var bugReportingValidateExtensions = new BugReportingValidateExtensionsEventHandlers();
        bugReportingValidateExtensions.SubscribeToAll();

        var elementEventHandlers = new List<ComponentEventHandlers>()
                                   {
                                       new BugReportingTextFieldEventHandlers(),
                                       new BugReportingDateEventHandlers(),
                                       new BugReportingColorEventHandlers(),
                                       new BugReportingCheckboxEventHandlers(),
                                       new BugReportingDateTimeLocalEventHandlers(),
                                       new BugReportingElementEventHandlers(),
                                       new BugReportingEmailEventHandlers(),
                                       new BugReportingInputFileEventHandlers(),
                                       new BugReportingNumberEventHandlers(),
                                       new BugReportingMultipleSelectEventHandlers(),
                                       new BugReportingPasswordEventHandlers(),
                                       new BugReportingPhoneEventHandlers(),
                                       new BugReportingRangeEventHandlers(),
                                       new BugReportingSearchEventHandlers(),
                                       new BugReportingSelectEventHandlers(),
                                       new BugReportingTextAreaEventHandlers(),
                                       new BugReportingTimeEventHandlers(),
                                       new BugReportingUrlEventHandlers(),
                                       new BugReportingWeekEventHandlers(),
                                   };
        foreach (var elementEventHandler in elementEventHandlers)
        {
            elementEventHandler.SubscribeToAll();
        }
    }
}
