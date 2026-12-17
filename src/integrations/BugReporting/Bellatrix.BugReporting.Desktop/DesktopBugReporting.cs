// <copyright file="DesktopBugReporting.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Desktop;
using Bellatrix.Desktop.EventHandlers;
using Bellatrix.Desktop.BugReporting;
using Bellatrix.Desktop.BddLogging;

namespace Bellatrix.BugReporting.Desktop;

/// <summary>
/// Registers the bug reporting plugin, the element event handlers and the validate extensions handlers for Bellatrix.Desktop. Call it once, e.g. from an assembly initialize method.
/// </summary>
public static class DesktopBugReporting
{
    public static void Add()
    {
        BugReportingPlugin.Add();

        var bugReportingValidateExtensions = new BugReportingValidateExtensions();
        bugReportingValidateExtensions.SubscribeToAll();

        var elementEventHandlers = new List<ComponentEventHandlers>()
                                   {
                                       new BugReportingCheckboxEventHandlers(),
                                       new BugReportingComboBoxEventHandlers(),
                                       new BugReportingDateEventHandlers(),
                                       new BugReportingComponentEventHandlers(),
                                       new BugReportingPasswordEventHandlers(),
                                       new BugReportingTextAreaEventHandlers(),
                                       new BugReportingTextFieldEventHandlers(),
                                       new BugReportingTimeEventHandlers(),
                                   };
        foreach (var elementEventHandler in elementEventHandlers)
        {
            elementEventHandler.SubscribeToAll();
        }
    }
}
