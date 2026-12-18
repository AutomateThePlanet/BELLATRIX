// <copyright file="LocatorSelfHealingService.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.LLM.Cache;
using Bellatrix.LLM.Locators;
using Bellatrix.LLM.Snapshots.Lines;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace Bellatrix.LLM;
/// <summary>
/// Provides self-healing capabilities for UI locators by leveraging AI and a local cache of previously validated locators.
/// This service enables autonomous test agents to recover from locator failures by suggesting new working locators
/// based on historical data and semantic analysis of UI changes.
/// </summary>
public static class LocatorSelfHealingService
{
    /// <summary>What is known about the element a locator found last: its snapshot line, its collector record and its candidates.</summary>
    public sealed class HealingRecord
    {
        /// <summary>The locator-snapshot line of the element (without the reference), as the model reads it.</summary>
        public string ElementLine { get; init; } = string.Empty;

        /// <summary>The collector record of the element; null when none was saved.</summary>
        public RawElementRecord? Element { get; init; }

        /// <summary>The candidates that were validated for the element, best first (empty before the first heal).</summary>
        public IReadOnlyList<LocatorCandidate> Candidates { get; init; } = Array.Empty<LocatorCandidate>();
    }

    /// <summary>
    /// Returns what was saved for a locator (see <see cref="SaveElement"/>), or null when nothing was or the database cannot be used.
    /// </summary>
    public static HealingRecord? TryGetRecord(string locator, string appLocation = "")
    {
        if (!LocatorCacheDb.SchemaIsCurrent)
        {
            return null;
        }

        appLocation = LocatorLocation.Normalize(appLocation);
        var project = LocatorCacheDb.Project;
        try
        {
            using var db = LocatorCacheDb.Create();
            var known = db.SelfHealingLocators.AsNoTracking().FirstOrDefault(x =>
                x.Project == project && x.AppLocation == appLocation && x.ValidLocator == locator);
            if (known == null || string.IsNullOrEmpty(known.ElementRecordJson))
            {
                return null;
            }

            return new HealingRecord
            {
                ElementLine = known.ElementLine,
                Element = RawElementRecord.ParseOne(known.ElementRecordJson),
                Candidates = LocatorCandidate.FromJson(known.CandidatesJson),
            };
        }
        catch (Exception ex)
        {
            Logger.LogWarning("⚠️ WARNING! [LocatorSelfHealingService] Could not read the saved element. Details: {0}", ex.Message);
            return null;
        }
    }

    /// <summary>
    /// Saves the element a working locator found (its snapshot line and collector record) and, when given, the candidates known for it.
    /// With <paramref name="candidates"/> null the candidates already saved are kept. Failures are logged, never thrown.
    /// </summary>
    public static void SaveElement(string locator, string appLocation, string elementLine, string elementRecordJson, IReadOnlyList<LocatorCandidate>? candidates = null)
    {
        if (!LocatorCacheDb.SchemaIsCurrent)
        {
            return;
        }

        appLocation = LocatorLocation.Normalize(appLocation);
        try
        {
            try
            {
                UpsertElement(locator, appLocation, elementLine, elementRecordJson, candidates);
            }
            catch (DbUpdateException)
            {
                // Another thread inserted the same locator between the lookup and the insert (unique index): update it instead.
                UpsertElement(locator, appLocation, elementLine, elementRecordJson, candidates);
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning("⚠️ WARNING! [LocatorSelfHealingService] Could not save the element. Details: {0}", ex.Message);
        }
    }

    private static void UpsertElement(string locator, string appLocation, string elementLine, string elementRecordJson, IReadOnlyList<LocatorCandidate>? candidates)
    {
        var project = LocatorCacheDb.Project;
        using var db = LocatorCacheDb.Create();
        var existing = db.SelfHealingLocators.FirstOrDefault(x =>
            x.Project == project && x.AppLocation == appLocation && x.ValidLocator == locator);

        if (existing == null)
        {
            existing = new SelfHealingLocatorEntry { Project = project, AppLocation = appLocation, ValidLocator = locator };
            db.SelfHealingLocators.Add(existing);
        }

        existing.ElementLine = elementLine;
        existing.ElementRecordJson = elementRecordJson;
        if (candidates != null)
        {
            existing.CandidatesJson = LocatorCandidate.ToJson(candidates);
        }

        existing.LastUpdated = DateTime.UtcNow;
        db.SaveChanges();
    }

    /// <summary>
    /// Attempts to heal a failing locator by leveraging AI and previously cached locator data.
    /// The method queries the local cache for a known valid locator matching the failing one and, if found,
    /// uses Semantic Kernel to generate a suggestion for a new working locator based on the differences between
    /// the old and new view summaries. The returned string is an XPath expression representing the healed locator,
    /// or null if no suggestion could be generated.
    /// </summary>
    /// <param name="failingLocator">The locator that is currently failing.</param>
    /// <param name="newestVersionViewSummary">The latest view summary of the application.</param>
    /// <param name="appLocation">Optional application location context.</param>
    /// <returns>
    /// The suggested healed XPath locator as a string, or null if healing is not possible.
    /// </returns>
    public static string TryHeal(string failingLocator, string newestVersionViewSummary, string appLocation = "")
    {
        if (!LocatorCacheDb.SchemaIsCurrent)
        {
            return null;
        }

        appLocation = LocatorLocation.Normalize(appLocation);
        var project = LocatorCacheDb.Project;
        SelfHealingLocatorEntry known;
        using (var db = LocatorCacheDb.Create())
        {
            known = db.SelfHealingLocators.FirstOrDefault(x =>
                x.Project == project && x.AppLocation == appLocation &&
                x.ValidLocator == failingLocator);
        }

        if (known == null)
        {
            Logger.LogError("❌ No known locator found for: {0}", failingLocator);
            return null;
        }

        var prompt = SemanticKernelService.Kernel.InvokeAsync("LocatorSkill", "HealBrokenLocator", new()
        {
            ["failedLocator"] = failingLocator,
            ["oldSnapshot"] = known.ViewSummary,
            ["newSnapshot"] = newestVersionViewSummary
        }).Result.GetValue<string>();

        var suggestion = SemanticKernelService.Kernel.InvokePromptAsync(prompt).Result.GetValue<string>()?.Trim();

        Logger.LogWarning("🧠 AI Healing Suggestion:");
        Logger.LogError("❌ Failed: {0}", failingLocator);
        Logger.LogWarning("✅ Suggest: {0}", suggestion);

        if (!string.IsNullOrWhiteSpace(suggestion))
        {
            return suggestion;
        }

        return null;
    }

    /// <summary>
    /// Saves or updates a working locator and its associated view summary in the local cache.
    /// If the locator already exists for the given project and application location, its data is updated;
    /// otherwise, a new entry is created.
    /// </summary>
    /// <param name="locator">The working locator to save.</param>
    /// <param name="viewSummary">The view summary associated with the locator.</param>
    /// <param name="appLocation">Optional application location context.</param>
    public static void SaveWorkingLocator(string locator, string viewSummary, string appLocation = "")
    {
        if (!LocatorCacheDb.SchemaIsCurrent)
        {
            return;
        }

        appLocation = LocatorLocation.Normalize(appLocation);
        try
        {
            Upsert(locator, viewSummary, appLocation);
        }
        catch (DbUpdateException)
        {
            // Another thread inserted the same locator between the lookup and the insert (unique index): update it instead.
            Upsert(locator, viewSummary, appLocation);
        }
    }

    private static void Upsert(string locator, string currentSummary, string appLocation)
    {
        var project = LocatorCacheDb.Project;
        using var db = LocatorCacheDb.Create();
        var existing = db.SelfHealingLocators.FirstOrDefault(x =>
            x.Project == project && x.AppLocation == appLocation && x.ValidLocator == locator);

        if (existing != null)
        {
            existing.ValidLocator = locator;
            existing.ViewSummary = currentSummary;
            existing.LastUpdated = DateTime.UtcNow;

            db.SelfHealingLocators.Update(existing);
        }
        else
        {
            db.SelfHealingLocators.Add(new SelfHealingLocatorEntry
            {
                Project = project,
                AppLocation = appLocation,
                ValidLocator = locator,
                ViewSummary = currentSummary,
                LastUpdated = DateTime.UtcNow
            });
        }

        db.SaveChanges();
    }

    /// <summary>
    /// Removes all self-healing locator entries for the current project from the local cache.
    /// This is useful for cleanup or resetting the cache for a specific project.
    /// </summary>
    public static void ClearProjectEntries()
    {
        var project = LocatorCacheDb.Project;
        using var db = LocatorCacheDb.Create();
        var entriesToDelete = db.SelfHealingLocators
            .Where(x => x.Project == project)
            .ToList();

        if (entriesToDelete.Any())
        {
            db.SelfHealingLocators.RemoveRange(entriesToDelete);
            db.SaveChanges();
            Logger.LogInformation("🗑️ Deleted {0} self-healing locator entries for project: {1}", entriesToDelete.Count, project);
        }
        else
        {
            Logger.LogInformation("ℹ️ No entries found for project: {0}", project);
        }
    }

    /// <summary>
    /// Kept for compatibility. Every operation disposes its own DB context, so there is nothing to release.
    /// </summary>
    public static void Dispose()
    {
    }
}
