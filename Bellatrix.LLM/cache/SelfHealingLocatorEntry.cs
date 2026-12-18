// <copyright file="SelfHealingLocatorEntry.cs" company="Automate The Planet Ltd.">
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
namespace Bellatrix.LLM.Cache;
public class SelfHealingLocatorEntry
{
    public int Id { get; set; }
    public string Project { get; set; } = string.Empty;
    public string AppLocation { get; set; } = string.Empty;
    public string ValidLocator { get; set; } = string.Empty;
    public string ViewSummary { get; set; } = string.Empty;
    // The locator-snapshot line and the collector record of the element the locator found last, and the candidates known for it.
    public string ElementLine { get; set; } = string.Empty;
    public string ElementRecordJson { get; set; } = string.Empty;
    public string CandidatesJson { get; set; } = string.Empty;
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}