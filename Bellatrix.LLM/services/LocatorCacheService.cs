// <copyright file="LocatorCacheService.cs" company="Automate The Planet Ltd.">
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
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace Bellatrix.LLM;
public static class LocatorCacheService
{
    // In-memory cache for the locator candidates. Key is a composite: {normalised location}|{instruction}
    private static readonly ConcurrentDictionary<string, IReadOnlyList<LocatorCandidate>> _cache = new();

    private static readonly object _loadLock = new();

    // The storage generation the in-memory cache was loaded for (see LocatorCacheDb.Configure).
    private static int _loadedGeneration = -1;

    // Flag that disables DB calls if connection fails, so tests never fail due to DB outage
    private static volatile bool _dbAvailable = true;

    // Loads the entries of the project from the DB once (per storage), thread safe. Every DB operation uses its own short-lived context.
    // If the DB is down, only warn; continue using in-memory cache (never fail test).
    private static void EnsureLoaded()
    {
        if (_loadedGeneration == LocatorCacheDb.Generation)
        {
            return;
        }

        lock (_loadLock)
        {
            if (_loadedGeneration == LocatorCacheDb.Generation)
            {
                return;
            }

            _cache.Clear();
            _dbAvailable = LocatorCacheDb.SchemaIsCurrent;
            if (!_dbAvailable)
            {
                _loadedGeneration = LocatorCacheDb.Generation;
                return; // the tables are of an earlier version; LocatorCacheDb has logged what to do
            }

            try
            {
                var project = LocatorCacheDb.Project;
                using var db = LocatorCacheDb.Create();

                // Read all entries from DB for this project and preload in-memory cache
                var entries = db.LocatorCache
                    .Where(x => x.Project == project)
                    .ToList();

                foreach (var entry in entries)
                {
                    var candidates = LocatorCandidate.FromJson(entry.CandidatesJson);
                    if (candidates.Count > 0)
                    {
                        _cache.TryAdd($"{entry.AppLocation}|{entry.Instruction}", candidates);
                    }
                }
            }
            catch (Exception ex)
            {
                _dbAvailable = false;
                Logger.LogWarning("⚠️ WARNING! [LocatorCacheService] Cache DB unavailable. Running in in-memory mode. Details: {0}", ex.Message);
            }

            _loadedGeneration = LocatorCacheDb.Generation;
        }
    }

    /// <summary>
    /// Retrieves the first cached XPath selector (from in-memory cache only), for callers that work with a single XPath.
    /// DB is not queried at runtime for reads; only when the cache is first used.
    /// </summary>
    public static string TryGetCached(string location, string instruction)
    {
        return TryGetCandidates(location, instruction).FirstOrDefault(c => c.IsXPath && c.ShadowPath.Count == 0)?.Value;
    }

    /// <summary>
    /// Retrieves the cached locator candidates of an instruction, best first (from in-memory cache only); empty when there are none.
    /// The location is the page URL; its query and fragment are not part of the key.
    /// </summary>
    public static IReadOnlyList<LocatorCandidate> TryGetCandidates(string location, string instruction)
    {
        EnsureLoaded();
        var key = $"{LocatorLocation.Normalize(location)}|{instruction}";
        return _cache.TryGetValue(key, out var candidates) ? candidates : Array.Empty<LocatorCandidate>();
    }

    /// <summary>
    /// Removes an entry from both in-memory cache and DB (if available).
    /// If DB is down, only affects in-memory cache and logs warning.
    /// </summary>
    public static void Remove(string location, string instruction)
    {
        EnsureLoaded();
        location = LocatorLocation.Normalize(location);
        var key = $"{location}|{instruction}";
        _cache.TryRemove(key, out _);

        if (_dbAvailable)
        {
            try
            {
                var project = LocatorCacheDb.Project;
                using var db = LocatorCacheDb.Create();
                var dbEntry = db.LocatorCache.FirstOrDefault(x =>
                    x.Project == project && x.AppLocation == location && x.Instruction == instruction);

                if (dbEntry != null)
                {
                    db.LocatorCache.Remove(dbEntry);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                _dbAvailable = false;
                // Logs only, does NOT throw, keeps test running
                Logger.LogWarning("⚠️ WARNING! [LocatorCacheService] Failed to remove from DB. Details: {0}", ex.Message);
            }
        }
    }

    /// <summary>
    /// Updates or inserts a selector in the cache for a given instruction and location.
    /// Always updates in-memory cache, and tries to persist in DB if available.
    /// If DB fails, disables DB and logs warning; does NOT throw.
    /// </summary>
    public static void Update(string location, string instruction, string xpath)
    {
        UpdateCandidates(location, instruction, new[] { new LocatorCandidate { Kind = LocatorKinds.XPath, Value = xpath } });
    }

    /// <summary>
    /// Updates or inserts the ordered locator candidates for a given instruction and location (same rules as <see cref="Update"/>).
    /// </summary>
    public static void UpdateCandidates(string location, string instruction, IReadOnlyList<LocatorCandidate> candidates)
    {
        EnsureLoaded();
        location = LocatorLocation.Normalize(location);
        var key = $"{location}|{instruction}";
        var json = LocatorCandidate.ToJson(candidates);
        _cache[key] = candidates;

        if (_dbAvailable)
        {
            try
            {
                try
                {
                    Upsert(location, instruction, json);
                }
                catch (DbUpdateException)
                {
                    // Another thread inserted the same key between the lookup and the insert (unique index): update it instead.
                    Upsert(location, instruction, json);
                }
            }
            catch (Exception ex)
            {
                _dbAvailable = false;
                Logger.LogWarning("⚠️ WARNING! [LocatorCacheService] Failed to update DB. Details: {0}", ex.Message);
            }
        }
    }

    private static void Upsert(string location, string instruction, string candidatesJson)
    {
        var project = LocatorCacheDb.Project;
        using var db = LocatorCacheDb.Create();
        var existing = db.LocatorCache.FirstOrDefault(x =>
            x.Project == project && x.AppLocation == location && x.Instruction == instruction);

        if (existing != null)
        {
            existing.CandidatesJson = candidatesJson;
            existing.LastValidated = DateTime.UtcNow;
            db.LocatorCache.Update(existing);
        }
        else
        {
            var entry = new LocatorCacheEntry
            {
                Project = project,
                AppLocation = location,
                Instruction = instruction,
                CandidatesJson = candidatesJson
            };
            db.LocatorCache.Add(entry);
        }

        db.SaveChanges();
    }

    /// <summary>
    /// Removes all selectors for the current project from both memory and persistent storage.
    /// If DB is down, only clears in-memory cache.
    /// </summary>
    public static void RemoveAllLocators()
    {
        EnsureLoaded();
        _cache.Clear();

        if (_dbAvailable)
        {
            try
            {
                var project = LocatorCacheDb.Project;
                using var db = LocatorCacheDb.Create();
                var allEntries = db.LocatorCache
                    .Where(x => x.Project == project)
                    .ToList();

                if (allEntries.Count > 0)
                {
                    db.LocatorCache.RemoveRange(allEntries);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                _dbAvailable = false;
                Logger.LogWarning("⚠️ WARNING! [LocatorCacheService] Failed to clear DB. Details: {0}", ex.Message);
            }
        }
    }

    /// <summary>
    /// Kept for compatibility. Every operation disposes its own DB context, so there is nothing to release.
    /// </summary>
    public static void Dispose()
    {
    }
}
