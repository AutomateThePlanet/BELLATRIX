// <copyright file="LocatorCacheDb.cs" company="Automate The Planet Ltd.">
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

using Bellatrix.KeyVault;
using Bellatrix.LLM.Settings;
using Microsoft.EntityFrameworkCore;

namespace Bellatrix.LLM.Cache;

/// <summary>
/// Creates the short-lived <see cref="LocatorCacheDbContext"/> used by the LLM services. A DbContext is not thread safe, so
/// every cache, self-healing and failure-analysis operation takes its own context from here and disposes it. The schema is
/// created once per process.
/// </summary>
public static class LocatorCacheDb
{
    private static readonly object Sync = new();
    private static Func<LocatorCacheDbContext>? _factory;
    private static string? _project;
    private static int _generation;

    /// <summary>Changes whenever the storage is swapped with <see cref="Configure"/>; the services reload their in-memory state.</summary>
    internal static int Generation => Volatile.Read(ref _generation);

    /// <summary>The project name that scopes the cache entries (localCacheProjectName).</summary>
    public static string Project
    {
        get
        {
            var project = _project;
            if (project != null)
            {
                return project;
            }

            lock (Sync)
            {
                return _project ??= ConfigurationService.GetSection<LargeLanguageModelsSettings>()?.LocalCacheProjectName ?? string.Empty;
            }
        }
    }

    /// <summary>Creates a new context. The caller disposes it.</summary>
    public static LocatorCacheDbContext Create()
    {
        var factory = _factory;
        if (factory == null)
        {
            lock (Sync)
            {
                factory = _factory ??= CreateDefaultFactory();
            }
        }

        return factory();
    }

    /// <summary>
    /// Replaces the storage (custom provider, tests) and the project name. The factory must return a new context on every call.
    /// The schema is created once on the new storage.
    /// </summary>
    public static void Configure(Func<LocatorCacheDbContext> factory, string project)
    {
        ArgumentNullException.ThrowIfNull(factory);
        lock (Sync)
        {
            using (var context = factory())
            {
                context.Database.EnsureCreated();
            }

            _factory = factory;
            _project = project ?? string.Empty;
            Interlocked.Increment(ref _generation);
        }
    }

    private static Func<LocatorCacheDbContext> CreateDefaultFactory()
    {
        var settings = ConfigurationService.GetSection<LargeLanguageModelsSettings>()
            ?? throw new InvalidOperationException("The LargeLanguageModelsSettings section is missing, so the local locator cache cannot be opened.");
        var connectionString = SecretsResolver.GetSecret(() => settings.LocalCacheConnectionString);
        var options = new DbContextOptionsBuilder<LocatorCacheDbContext>().UseNpgsql(connectionString).Options;
        _project ??= settings.LocalCacheProjectName ?? string.Empty;

        try
        {
            using var context = new LocatorCacheDbContext(options);
            context.Database.EnsureCreated(); // code-first init, once per process
        }
        catch (Exception ex)
        {
            Logger.LogError("❌ Failed to initialize LocatorCacheDbContext: {0}", ex.Message);
        }

        return () => new LocatorCacheDbContext(options);
    }
}
