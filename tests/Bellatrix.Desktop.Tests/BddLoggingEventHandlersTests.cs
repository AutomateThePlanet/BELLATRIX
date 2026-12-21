// <copyright file="BddLoggingEventHandlersTests.cs" company="Automate The Planet Ltd.">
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
using System.Reflection;
using Bellatrix.Desktop.BddLogging;
using Bellatrix.Desktop.Contracts;
using Bellatrix.Desktop.Events;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using ComponentNotFulfillingValidateConditionEventArgs = Bellatrix.Desktop.Validates.ComponentNotFulfillingValidateConditionEventArgs;

namespace Bellatrix.Desktop.Tests;

// No application: the component is a mock and the handlers are called directly.
[TestClass]
[TestCategory(Categories.Unit)]
public class BddLoggingEventHandlersTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void BddLoggingDoesNotThrow_When_ValuesContainBraces()
    {
        var component = new Mock<IComponent>();
        component.SetupGet(c => c.ComponentName).Returns("TextField {0}");
        component.SetupGet(c => c.PageName).Returns("Page {1}");
        var args = new ComponentActionEventArgs(component.Object, "{\"id\": {2}}");

        Invoke(new BDDLoggingTextFieldEventHandlers(), "SettingTextEventHandler", args);
        Invoke(new BDDLoggingValidateExtensionsService(), "ValidatedTextIsEventHandler", args);
        Invoke(new BDDLoggingValidateExtensionsService(), "ValidatedExceptionThrowedEventHandler", new ComponentNotFulfillingValidateConditionEventArgs(new Exception("{\"id\": {3}}")));
    }

    private static void Invoke(object handlers, string method, object args)
    {
        var handler = handlers.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        handler.Invoke(handlers, new[] { null, args });
    }
}
