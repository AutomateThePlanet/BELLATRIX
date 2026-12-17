// <copyright file="SecretsProvider.cs" company="Automate The Planet Ltd.">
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

namespace Bellatrix;

public class SecretResolvingEventArgs : EventArgs
{
    public SecretResolvingEventArgs(string value, bool isName)
    {
        Value = value;
        IsName = isName;
    }

    /// <summary>The configured value (for example "vault_my-secret") or, when <see cref="IsName"/> is true, the name of the secret.</summary>
    public string Value { get; }

    public bool IsName { get; }

    /// <summary>Set to true by the subscriber that resolved the secret.</summary>
    public bool Handled { get; set; }

    public string ResolvedValue { get; set; }
}

/// <summary>
/// Resolves secrets used by the core projects (cloud grid credentials, capabilities, ...). Values starting with "env_" are read from
/// environment variables. Other sources, such as Azure Key Vault ("vault_" prefix), are plugged in by integration projects through
/// <see cref="ResolvingSecret"/>, for example Bellatrix.KeyVault via <c>KeyVaultSecrets.Add()</c>.
/// </summary>
public static class SecretsProvider
{
    public static event EventHandler<SecretResolvingEventArgs> ResolvingSecret;

    public static string GetSecret(Func<string> getConfigValue)
    {
        string value = getConfigValue();

        if (value.StartsWith("env_"))
        {
            return Environment.GetEnvironmentVariable(value.Replace("env_", string.Empty));
        }

        if (value.StartsWith("vault_"))
        {
            var args = new SecretResolvingEventArgs(value, false);
            ResolvingSecret?.Invoke(null, args);
            if (args.Handled)
            {
                return args.ResolvedValue;
            }

            throw new InvalidOperationException($"The value '{value}' refers to a key vault secret, but no secrets provider is registered. Reference the Bellatrix.KeyVault package and call KeyVaultSecrets.Add() once before the tests run.");
        }

        return value;
    }

    public static string GetSecret(string name)
    {
        string environmentalVariable = Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine);
        if (!string.IsNullOrEmpty(environmentalVariable))
        {
            return environmentalVariable;
        }

        var args = new SecretResolvingEventArgs(name, true);
        ResolvingSecret?.Invoke(null, args);
        if (args.Handled)
        {
            return args.ResolvedValue;
        }

        throw new ArgumentException("You need to initialize an environmental variable or key vault secret first.");
    }
}
