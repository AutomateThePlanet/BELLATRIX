// <copyright file="LocatorCacheTests.cs" company="Automate The Planet Ltd.">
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
using System.IO;
using System.Linq;
using Bellatrix.LLM;
using Bellatrix.LLM.Cache;
using Bellatrix.LLM.Locators;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class LocatorCacheTests
{
    private string _databaseFile;

    [TestInitialize]
    public void Setup() => _databaseFile = Path.Combine(Path.GetTempPath(), $"bellatrix-llm-cache-{Guid.NewGuid():N}.db");

    [TestCleanup]
    public void Cleanup()
    {
        SqliteConnection.ClearAllPools();
        try
        {
            File.Delete(_databaseFile);
        }
        catch (IOException)
        {
            // A leftover temp file is harmless.
        }
    }

    private void UseDatabase()
    {
        var options = new DbContextOptionsBuilder<LocatorCacheDbContext>().UseSqlite($"Data Source={_databaseFile}").Options;
        LocatorCacheDb.Configure(() => new LocatorCacheDbContext(options), "LocatorCacheTests");
    }

    private long Count(string table)
    {
        using var connection = new SqliteConnection($"Data Source={_databaseFile}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
        return (long)command.ExecuteScalar();
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void LocationKey_IgnoresQueryAndFragment_AndTheSameInstructionCoexistsOnTwoPages()
    {
        Assert.AreEqual("https://app.test/orders", LocatorLocation.Normalize("HTTPS://App.Test/orders/?page=2#top"));
        Assert.AreEqual("http://app.test:8080/a/b", LocatorLocation.Normalize("http://app.test:8080/a/b?x=1"));
        Assert.AreEqual("data:text/html,<p>x</p>", LocatorLocation.Normalize("data:text/html,<p>x</p>"), "a location that is not a web page is used as it is");
        Assert.AreEqual("0x1A2B", LocatorLocation.Normalize("0x1A2B"));

        UseDatabase();
        var save = new LocatorCandidate { Kind = "css", Value = "[data-testid='save']" };
        var other = new LocatorCandidate { Kind = "css", Value = "[data-testid='other']" };

        LocatorCacheService.UpdateCandidates("https://app.test/orders?page=2#top", "click save", new[] { save });
        LocatorCacheService.UpdateCandidates("https://app.test/invoices", "click save", new[] { other });
        LocatorCacheService.UpdateCandidates("https://app.test/orders?page=3", "click save", new[] { save, other });

        Assert.AreEqual(2, LocatorCacheService.TryGetCandidates("https://app.test/orders", "click save").Count, "the same page under another query is the same key");
        Assert.AreEqual("[data-testid='other']", LocatorCacheService.TryGetCandidates("https://app.test/invoices", "click save").Single().Value);
        Assert.AreEqual(2, Count("LocatorCache"), "one row per (project, page, instruction)");
        Assert.IsNull(LocatorCacheService.TryGetCached("https://app.test/orders", "click save"), "no XPath candidate was saved");
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void DatabaseInAnEarlierFormat_IsDetected_AndNothingIsWrittenToIt()
    {
        using (var connection = new SqliteConnection($"Data Source={_databaseFile}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
CREATE TABLE LocatorCache (Id INTEGER PRIMARY KEY AUTOINCREMENT, Project TEXT NOT NULL, AppLocation TEXT NOT NULL, Instruction TEXT NOT NULL, XPath TEXT NOT NULL, LastValidated TEXT NOT NULL);
CREATE UNIQUE INDEX IX_LocatorCache_Project_Instruction ON LocatorCache (Project, Instruction);
CREATE TABLE SelfHealingLocators (Id INTEGER PRIMARY KEY AUTOINCREMENT, Project TEXT NOT NULL, AppLocation TEXT NOT NULL, ValidLocator TEXT NOT NULL, ViewSummary TEXT NOT NULL, LastUpdated TEXT NOT NULL);";
            command.ExecuteNonQuery();
        }

        UseDatabase();

        Assert.IsFalse(LocatorCacheDb.SchemaIsCurrent);

        // The run goes on without the database: the in-memory cache works, nothing is written, nothing is dropped.
        LocatorCacheService.UpdateCandidates("https://app.test/orders", "click save", new[] { new LocatorCandidate { Kind = "css", Value = "#save" } });
        LocatorSelfHealingService.SaveElement("CSS = #save", "https://app.test/orders", "button", "{\"tag\":\"button\"}");
        LocatorSelfHealingService.SaveWorkingLocator("CSS = #save", "n1 button", "https://app.test/orders");

        Assert.AreEqual("#save", LocatorCacheService.TryGetCandidates("https://app.test/orders", "click save").Single().Value);
        Assert.AreEqual(0, Count("LocatorCache"));
        Assert.AreEqual(0, Count("SelfHealingLocators"));
        Assert.IsNull(LocatorSelfHealingService.TryGetRecord("CSS = #save", "https://app.test/orders"));
    }
}
