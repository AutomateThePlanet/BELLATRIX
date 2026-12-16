// <copyright file="LargeLanguageModelsSettings.cs" company="Automate The Planet Ltd.">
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
using SemanticKernelWebDriverPoC;

namespace Bellatrix.LLM.Settings;
public class LargeLanguageModelsSettings
{
    public List<ModelSettings> ModelSettings { get; set; }
    public bool EnableSelfHealing { get; set; } = false;
    public bool EnableSmartFailureAnalysis { get; set; } = false;
    public string LocalCacheConnectionString { get; set; }   // Postgres connection string
    public string LocalCacheProjectName { get; set; }
    public string QdrantMemoryDbEndpoint { get; set; } = "http://localhost:6333";
    public bool ShouldIndexPageObjects { get; set; }
    public string PageObjectFilesPath { get; set; }
    public string MemoryIndex { get; set; }
    public bool ResetIndexEverytime { get; set; }
    public int LocatorRetryAttempts { get; set; }
    public int ValidationsTimeout { get; set; } = 5;
    public int SleepInterval { get; set; } = 1;
    public int LocatorSnapshotMaxLines { get; set; } = 1500;
}
