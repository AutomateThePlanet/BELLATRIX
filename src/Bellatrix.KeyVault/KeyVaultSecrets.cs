// <copyright file="KeyVaultSecrets.cs" company="Automate The Planet Ltd.">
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
namespace Bellatrix.KeyVault;

public static class KeyVaultSecrets
{
    /// <summary>
    /// Lets the core projects resolve "vault_" values (and secret names, when the key vault is available) from Azure Key Vault.
    /// Safe to call more than once.
    /// </summary>
    public static void Add()
    {
        SecretsProvider.ResolvingSecret -= ResolveSecret;
        SecretsProvider.ResolvingSecret += ResolveSecret;
    }

    private static void ResolveSecret(object sender, SecretResolvingEventArgs e)
    {
        if (e.IsName)
        {
            if (KeyVault.IsAvailable)
            {
                e.ResolvedValue = KeyVault.GetSecret(e.Value);
                e.Handled = true;
            }
        }
        else if (e.Value.StartsWith("vault_"))
        {
            e.ResolvedValue = KeyVault.GetSecret(e.Value.Replace("vault_", string.Empty));
            e.Handled = true;
        }
    }
}
