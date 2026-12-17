// <copyright file="StaticEventSnapshotTests.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Playwright.Events;
using Bellatrix.Playwright.Tests.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Playwright.Tests;

// No browser: the static event is only subscribed to and read back, never raised.
[TestClass]
public class StaticEventSnapshotTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void RestoreRemovesOnlyTheHandlersSubscribedAfterTheCapture()
    {
        EventHandler<ComponentActionEventArgs> before = (_, _) => { };
        EventHandler<ComponentActionEventArgs> after = (_, _) => { };
        Component.Focusing += before;
        try
        {
            var snapshot = StaticEventSnapshot.Capture();
            Component.Focusing += after;

            snapshot.Restore();

            var field = typeof(Component).GetField("Focusing", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            var remaining = ((Delegate)field.GetValue(null)!).GetInvocationList();
            Assert.Contains(before, remaining);
            Assert.DoesNotContain(after, remaining);
        }
        finally
        {
            Component.Focusing -= before;
            Component.Focusing -= after;
        }
    }
}
