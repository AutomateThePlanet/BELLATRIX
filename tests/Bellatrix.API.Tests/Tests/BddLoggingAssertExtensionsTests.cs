// <copyright file="BddLoggingAssertExtensionsTests.cs" company="Automate The Planet Ltd.">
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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RestSharp;

namespace Bellatrix.API.Tests;

// Pure test: no request is sent, the response is built by hand.
[TestClass]
public class BddLoggingAssertExtensionsTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    [TestCategory(Categories.API)]
    public void AssertDoesNotThrow_When_ValueContainsBraces_And_BddLoggingIsSubscribed()
    {
        var handlers = new BDDLoggingAssertExtensions();
        handlers.SubscribeToAll();

        try
        {
            var response = new MeasuredResponse(new RestResponse(new RestRequest()) { Content = "{\"id\": {0}}" }, System.TimeSpan.Zero);

            response.AssertContentContains("{\"id\": {0}}");
            response.AssertContentNotContains("{1}");
            response.AssertContentEquals("{\"id\": {0}}");
            response.AssertContentNotEquals("{2}");
        }
        finally
        {
            handlers.UnsubscribeToAll();
        }
    }
}
