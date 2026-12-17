// <copyright file="SecretsProviderTests.cs" company="Automate The Planet Ltd.">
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
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Playwright.Tests;

[TestClass]
public class SecretsProviderTests
{
    [TestMethod]
    [TestCategory(Categories.CI)]
    public void GetSecretReadsEnvironmentVariable_When_ValueStartsWithEnv()
    {
        Environment.SetEnvironmentVariable("BELLATRIX_SECRETS_PROVIDER_TEST", "from-environment");

        try
        {
            Assert.AreEqual("from-environment", SecretsProvider.GetSecret(() => "env_BELLATRIX_SECRETS_PROVIDER_TEST"));
            Assert.AreEqual("plain", SecretsProvider.GetSecret(() => "plain"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("BELLATRIX_SECRETS_PROVIDER_TEST", null);
        }
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void GetSecretUsesRegisteredProviderOrFailsLoudly_When_ValueStartsWithVault()
    {
        Assert.Throws<InvalidOperationException>(() => SecretsProvider.GetSecret(() => "vault_my-secret"));

        void ResolveSecret(object? sender, SecretResolvingEventArgs args)
        {
            args.ResolvedValue = "resolved-" + args.Value;
            args.Handled = true;
        }

        SecretsProvider.ResolvingSecret += ResolveSecret;

        try
        {
            Assert.AreEqual("resolved-vault_my-secret", SecretsProvider.GetSecret(() => "vault_my-secret"));
        }
        finally
        {
            SecretsProvider.ResolvingSecret -= ResolveSecret;
        }
    }
}
