// <copyright file="IViewSnapshotProvider.cs" company="Automate The Planet Ltd.">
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
namespace Bellatrix.LLM;

public interface IViewSnapshotProvider
{
    /// <summary>
    /// Returns a structured JSON summary of the current view (DOM or UI tree), including all visible, interactable elements.
    /// Should recursively traverse all nested contexts (e.g., shadow DOM, mobile hierarchy, desktop tree).
    /// </summary>
    /// <returns>JSON string summarizing the current view.</returns>
    string GetCurrentViewSnapshot();

    /// <summary>
    /// Returns the observation used to generate and heal locators (FindByPrompt, self-healing).
    /// Defaults to <see cref="GetCurrentViewSnapshot"/>; providers with a compact locator-oriented format override it.
    /// </summary>
    string GetLocatorSnapshot() => GetCurrentViewSnapshot();

    /// <summary>
    /// Returns the locator snapshot together with the element records behind its lines, so the line a locator answer refers to can
    /// be checked on the page. Null (the default) when the provider cannot give them; the callers then use <see cref="GetLocatorSnapshot"/>.
    /// </summary>
    Locators.LocatorSnapshotData GetLocatorSnapshotData() => null;
}