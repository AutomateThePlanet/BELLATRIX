// <copyright file="ComponentEventHandlersExtensions.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.BugReporting;


namespace Bellatrix.Mobile;

/// <summary>
/// The component event handlers in Bellatrix.Mobile no longer know about bug reporting. This extension member gives the
/// BugReporting handlers in this project the same BugReportingContextService property they had as a protected member before.
/// </summary>
public static class ComponentEventHandlersExtensions
{
    extension(Bellatrix.Mobile.EventHandlers.Android.ComponentEventHandlers _)
    {
        public BugReportingContextService BugReportingContextService => ServicesCollection.Current.Resolve<BugReportingContextService>();
    }

    extension(Bellatrix.Mobile.EventHandlers.IOS.ComponentEventHandlers _)
    {
        public BugReportingContextService BugReportingContextService => ServicesCollection.Current.Resolve<BugReportingContextService>();
    }
}
