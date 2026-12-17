// <copyright file="ApiDynamicTestCasesTests.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Api;
using Bellatrix.DynamicTestCases;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RestSharp;

namespace Bellatrix.API.Tests;

[TestClass]
public class ApiDynamicTestCasesTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    [TestCategory(Categories.API)]
    public void AssertStepAddedToTestCase_When_ApiAssertionIsMadeAndDynamicTestCasesHandlerIsSubscribed()
    {
        var dynamicTestCasesService = new DynamicTestCasesService();
        ServicesCollection.Current.RegisterInstance(dynamicTestCasesService);
        var handlers = new DynamicTestCasesAssertExtensions();
        handlers.SubscribeToAll();

        try
        {
            var response = new MeasuredResponse(new RestResponse(new RestRequest()) { Content = "BELLATRIX" }, System.TimeSpan.Zero);

            response.AssertContentContains("BELLATRIX");

            var step = Assert.ContainsSingle(dynamicTestCasesService.Context.Value.TestSteps);
            Assert.AreEqual("Assert response content ", step.Description);
            Assert.AreEqual("contains BELLATRIX.", step.Expected);
        }
        finally
        {
            handlers.UnsubscribeToAll();
        }
    }
}
