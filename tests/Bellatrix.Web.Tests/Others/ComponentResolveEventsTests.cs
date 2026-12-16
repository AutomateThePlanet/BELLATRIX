// <copyright file="ComponentResolveEventsTests.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Web.Events;
using Bellatrix.Web.Locators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests;

[TestClass]
[Browser(BrowserType.Edge, Lifecycle.ReuseIfStarted)]
[AllureSuite("Component Events")]
public class ComponentResolveEventsTests : MSTest.WebTest
{
    public override void TestInit() => App.Navigation.NavigateToLocalPage(ConfigurationService.GetSection<TestPagesSettings>().AnchorPage);

    [TestMethod]
    [TestCategory(Categories.CI)]
    [TestCategory(Categories.Edge), TestCategory(Categories.Windows)]
    public void ResolveEventsCarryComponentNameLocatorAndType()
    {
        ElementResolvedEventArgs resolvedArgs = null;
        ElementResolveFailedEventArgs failedArgs = null;
        void OnResolved(object sender, ElementResolvedEventArgs args) => resolvedArgs = args;
        void OnResolveFailed(object sender, ElementResolveFailedEventArgs args) => failedArgs = args;
        Component.ElementResolved += OnResolved;
        Component.ElementResolveFailed += OnResolveFailed;

        try
        {
            var anchor = App.Components.CreateById<Anchor>("myAnchor");

            _ = anchor.WrappedElement;

            Assert.IsNotNull(resolvedArgs);
            Assert.AreSame(anchor, resolvedArgs.Component);
            Assert.IsNotNull(resolvedArgs.Element);
            Assert.AreEqual(anchor.ComponentName, resolvedArgs.ComponentName);
            Assert.AreEqual(typeof(Anchor), resolvedArgs.ComponentType);
            Assert.AreEqual(typeof(FindIdStrategy), resolvedArgs.LocatorType);
            Assert.AreEqual("myAnchor", resolvedArgs.LocatorValue);
            Assert.IsNull(failedArgs);

            resolvedArgs = null;
            var missing = App.Components.CreateById<Anchor>("doesNotExist").ToExists(timeoutInterval: 1);

            Assert.ThrowsExactly<TimeoutException>(() => _ = missing.WrappedElement);

            Assert.IsNotNull(failedArgs);
            Assert.AreSame(missing, failedArgs.Component);
            Assert.IsNotNull(failedArgs.Exception);
            Assert.IsNull(failedArgs.ResolvedElement);
            Assert.AreEqual(missing.ComponentName, failedArgs.ComponentName);
            Assert.AreEqual(typeof(Anchor), failedArgs.ComponentType);
            Assert.AreEqual(typeof(FindIdStrategy), failedArgs.LocatorType);
            Assert.AreEqual("doesNotExist", failedArgs.LocatorValue);
            Assert.IsNull(resolvedArgs);
        }
        finally
        {
            Component.ElementResolved -= OnResolved;
            Component.ElementResolveFailed -= OnResolveFailed;
        }
    }
}
