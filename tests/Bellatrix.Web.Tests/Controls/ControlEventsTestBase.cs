// <copyright file="ControlEventsTestBase.cs" company="Automate The Planet Ltd.">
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
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Controls;

/// <summary>
/// Base class of the tests that subscribe to the static component events (Anchor.Clicking, Button.Clicked, ...). Those events are static,
/// so a handler that is still subscribed after its test (for example because an assert inside the handler threw before the unsubscribe line)
/// fires in every later test. The handlers that are subscribed after the test started are removed when the test ends.
/// </summary>
public abstract class ControlEventsTestBase : MSTest.WebTest
{
    private StaticEventSnapshot _eventsBeforeTest;

    [TestInitialize]
    public void CaptureStaticEvents() => _eventsBeforeTest = StaticEventSnapshot.Capture();

    [TestCleanup]
    public void RestoreStaticEvents() => _eventsBeforeTest?.Restore();
}

/// <summary>The handlers of all static events of the Bellatrix.Web assembly at one point in time.</summary>
internal sealed class StaticEventSnapshot
{
    private static readonly List<FieldInfo> EventFields = typeof(Component).Assembly.GetTypes()
        .Where(type => !type.IsGenericTypeDefinition)
        .SelectMany(type => type.GetEvents(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(staticEvent => type.GetField(staticEvent.Name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)))
        .Where(field => field != null)
        .ToList();

    private readonly Dictionary<FieldInfo, Delegate> _handlers = new();

    public static StaticEventSnapshot Capture()
    {
        var snapshot = new StaticEventSnapshot();
        foreach (var field in EventFields)
        {
            snapshot._handlers[field] = (Delegate)field.GetValue(null);
        }

        return snapshot;
    }

    public void Restore()
    {
        foreach (var (field, handlers) in _handlers)
        {
            if (!ReferenceEquals(field.GetValue(null), handlers))
            {
                field.SetValue(null, handlers);
            }
        }
    }
}
