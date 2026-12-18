// <copyright file="LocatorLocation.cs" company="Automate The Planet Ltd.">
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
// <note>This file is part of an academic research project exploring autonomous test agents using LLMs and Semantic Kernel.
// The architecture and agent logic are original contributions by Anton Angelov, forming the foundation for a PhD dissertation.
// Please cite or credit appropriately if reusing in academic or commercial work.</note>

namespace Bellatrix.LLM.Locators;

/// <summary>
/// The page key of the locator caches. A web page is the same page whatever its query string or fragment, so those are dropped,
/// and the host is lower case and a trailing slash does not matter. A location that is not an http(s) URL (a window handle, an
/// activity, a data URL) is used as it is.
/// </summary>
public static class LocatorLocation
{
    /// <summary>Returns the key for a page URL or another location.</summary>
    public static string Normalize(string? location)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            return location ?? string.Empty;
        }

        if (!Uri.TryCreate(location.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return location;
        }

        var path = uri.AbsolutePath.Length > 1 ? uri.AbsolutePath.TrimEnd('/') : uri.AbsolutePath;
        var port = uri.IsDefaultPort ? string.Empty : ":" + uri.Port;
        return $"{uri.Scheme}://{uri.Host.ToLowerInvariant()}{port}{path}";
    }
}
