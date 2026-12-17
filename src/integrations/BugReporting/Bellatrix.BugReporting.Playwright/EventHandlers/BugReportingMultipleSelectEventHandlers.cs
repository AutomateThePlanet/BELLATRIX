// <copyright file="BugReportingMultipleSelectEventHandlers.cs" company="Automate The Planet Ltd.">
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
// <author>Miriam Kyoseva</author>
// <site>https://bellatrix.solutions/</site>

using Bellatrix.Playwright.Controls.EventHandlers;
using Bellatrix.Playwright.Events;

namespace Bellatrix.Playwright.Extensions.Controls.Controls.EventHandlers;

public class BugReportingMultipleSelectEventHandlers : MultipleSelectEventHandlers
{
    protected override void SelectingEventHandler(object sender, ComponentActionEventArgs arg) => this.BugReportingContextService.AddStep($"Select '{arg.ActionValue}' from {arg.Element.ComponentName}".AddDynamicTestCasesUsingLocatorsMessage(arg));

    protected override void FailedSelectionEventHandler(object sender, ComponentActionEventArgs arg) => this.BugReportingContextService.AddStep($"Selecting '{arg.ActionValue}' from {arg.Element.ComponentName} failed.".AddDynamicTestCasesUsingLocatorsMessage(arg));
    
    protected override void SelectedNotFoundEventHandler(object sender, ComponentActionEventArgs arg) => this.BugReportingContextService.AddStep($"No selected value found in {arg.Element.ComponentName}".AddDynamicTestCasesUsingLocatorsMessage(arg));
}
