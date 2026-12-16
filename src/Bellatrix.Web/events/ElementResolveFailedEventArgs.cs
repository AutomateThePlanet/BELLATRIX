// <copyright file="ElementResolveFailedEventArgs.cs" company="Automate The Planet Ltd.">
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
using System;
using OpenQA.Selenium;

namespace Bellatrix.Web.Events;

/// <summary>
/// Raised when a component's native element could not be found. A subscriber may set <see cref="ResolvedElement"/>
/// to supply the element; the component then uses it instead of failing.
/// </summary>
public class ElementResolveFailedEventArgs : EventArgs
{
    public ElementResolveFailedEventArgs(Component component, Exception exception)
    {
        Component = component;
        Exception = exception;
    }

    public Component Component { get; }
    public Exception Exception { get; }
    public IWebElement ResolvedElement { get; set; }
    public string ComponentName => Component.ComponentName;
    public Type ComponentType => Component.ComponentType;
    public Type LocatorType => Component.LocatorType;
    public string LocatorValue => Component.LocatorValue;
}
