// <copyright file="IOSBugReporting.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Mobile.EventHandlers.IOS;
using Bellatrix.Mobile.IOS;
using Bellatrix.Mobile.BugReporting.IOS;

namespace Bellatrix.BugReporting.Mobile;

/// <summary>
/// Registers the bug reporting plugin, the element event handlers and the validate extensions handlers for Bellatrix.Mobile (iOS). Call it once, e.g. from an assembly initialize method.
/// </summary>
public static class IOSBugReporting
{
    public static void Add()
    {
        BugReportingPlugin.Add();

        var bugReprtingValidateExtensions = new BugReportingValidateExtensions();
        bugReprtingValidateExtensions.SubscribeToAll();

        var elementEventHandlers = new List<ComponentEventHandlers>
                                   {
                                       new BugReportingButtonEventHandlers(),
                                       new BugReportingRadioButtonEventHandlers(),
                                       new BugReportingCheckboxEventHandlers(),
                                       new BugReportingToggleButtonEventHandlers(),
                                       new BugReportingTextFieldEventHandlers(),
                                       new BugReportingComboBoxEventHandlers(),
                                       new BugReportingPasswordEventHandlers(),
                                       new BugReportingImageButtonEventHandlers(),
                                       new BugReportingNumberEventHandlers(),
                                       new BugReportingSeekBarEventHandlers(),
                                   };
        foreach (var elementEventHandler in elementEventHandlers)
        {
            elementEventHandler.SubscribeToAll();
        }
    }
}
