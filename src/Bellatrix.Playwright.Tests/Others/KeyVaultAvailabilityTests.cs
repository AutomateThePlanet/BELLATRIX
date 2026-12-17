// <copyright file="KeyVaultAvailabilityTests.cs" company="Automate The Planet Ltd.">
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
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Playwright.Tests;

// Needs no real vault: an offline SecretClient is injected, nothing is sent to Azure.
[TestClass]
public class KeyVaultAvailabilityTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void IsAvailableFollowsTheConfiguredClient()
    {
        var clientField = typeof(Bellatrix.KeyVault.KeyVault).GetField("_secretClient", BindingFlags.NonPublic | BindingFlags.Static)!;
        var original = clientField.GetValue(null);
        try
        {
            clientField.SetValue(null, null);
            Assert.IsFalse(Bellatrix.KeyVault.KeyVault.IsAvailable);

            clientField.SetValue(null, new SecretClient(new Uri("https://bellatrix-test.vault.azure.net/"), new AzureCliCredential()));
            Assert.IsTrue(Bellatrix.KeyVault.KeyVault.IsAvailable);
        }
        finally
        {
            clientField.SetValue(null, original);
        }
    }
}
