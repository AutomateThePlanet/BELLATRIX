// <copyright file="AppiumServerCheck.cs" company="Automate The Planet Ltd.">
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
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.Json;

namespace Bellatrix.Desktop;

internal enum AppiumServerState
{
    PortFree,
    AppiumServer,
    PortInUse,
}

/// <summary>Tells whether the port of the configured Appium server is free, taken by an Appium server, or taken by something else.</summary>
internal static class AppiumServerCheck
{
    public static AppiumServerState Check(Uri serverUrl, int timeoutMilliseconds = 5000)
    {
        if (!IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(listener => listener.Port == serverUrl.Port))
        {
            return AppiumServerState.PortFree;
        }

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMilliseconds(timeoutMilliseconds) };
            using var response = client.Send(new HttpRequestMessage(HttpMethod.Get, new Uri(serverUrl.AbsoluteUri.TrimEnd('/') + "/status")));
            if (!response.IsSuccessStatusCode)
            {
                return AppiumServerState.PortInUse;
            }

            // Appium answers {"value":{"ready":true,"message":"...","build":{"version":"3.x"}}}.
            using var json = JsonDocument.Parse(response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            var isAppium = json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty("value", out var value)
                && value.ValueKind == JsonValueKind.Object
                && (value.TryGetProperty("build", out _) || value.TryGetProperty("ready", out _));
            return isAppium ? AppiumServerState.AppiumServer : AppiumServerState.PortInUse;
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException)
        {
            return AppiumServerState.PortInUse;
        }
    }
}
