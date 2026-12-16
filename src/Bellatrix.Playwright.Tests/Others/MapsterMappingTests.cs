// <copyright file="MapsterMappingTests.cs" company="Automate The Planet Ltd.">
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
// <site>https://bellatrix.solutions/</site>
using System.Reflection;
using Mapster;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Playwright.Tests;

// Pure mapping tests: they need no browser.
[TestClass]
public class MapsterMappingTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void SystemNetCookieIsMappedToPlaywrightCookie()
    {
        var config = (TypeAdapterConfig)typeof(CookiesService).GetField("NetCookieConfig", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var netCookie = new System.Net.Cookie("session", "abc", "/shop", "example.com") { HttpOnly = true, Secure = true, Expires = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        var sessionCookie = new System.Net.Cookie("temp", "x", "/", "example.com");

        var cookie = netCookie.Adapt<Microsoft.Playwright.Cookie>(config);

        Assert.AreEqual("session", cookie.Name);
        Assert.AreEqual("abc", cookie.Value);
        Assert.AreEqual("/shop", cookie.Path);
        Assert.AreEqual("example.com", cookie.Domain);
        Assert.IsTrue(cookie.HttpOnly);
        Assert.IsTrue(cookie.Secure);
        Assert.AreEqual(1893456000f, cookie.Expires);
        Assert.AreEqual(-1f, sessionCookie.Adapt<Microsoft.Playwright.Cookie>(config).Expires);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void GetByOptionsAreMappedToLocatorOptions()
    {
        var mapperService = typeof(Bellatrix.Playwright.App).Assembly.GetType("Bellatrix.Playwright.SyncPlaywright.MapperService");
        Assert.IsNotNull(mapperService);
        var convert = mapperService!.GetMethod("ConvertTo", BindingFlags.Public | BindingFlags.Static)!.MakeGenericMethod(typeof(Microsoft.Playwright.LocatorGetByTextOptions));
        var options = new Bellatrix.Playwright.SyncPlaywright.GetByTextOptions { Exact = true };

        var result = (Microsoft.Playwright.LocatorGetByTextOptions)convert.Invoke(null, new object[] { options })!;

        Assert.IsTrue(result.Exact);
    }
}
