// <copyright file="LlmThreadSafetyTests.cs" company="Automate The Planet Ltd.">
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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bellatrix.LLM;
using Bellatrix.LLM.Cache;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class LlmThreadSafetyTests
{
    private const string HealedXpath = "//button[@id='healed']";
    private string _databaseFile;

    [TestInitialize]
    public void Setup()
    {
        _databaseFile = Path.Combine(Path.GetTempPath(), $"bellatrix-llm-cache-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<LocatorCacheDbContext>().UseSqlite($"Data Source={_databaseFile}").Options;
        LocatorCacheDb.Configure(() => new LocatorCacheDbContext(options), "LlmThreadSafetyTests");
        SemanticKernelService.KernelFactory = () => CreateKernel(HealedXpath);
        SemanticKernelService.RegisterPlugin("LocatorSkill", () => new StubLocatorSkill());
    }

    [TestCleanup]
    public void Cleanup()
    {
        SemanticKernelService.KernelFactory = null;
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

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void CacheAndHealingOperations_RunInParallel_WithoutExceptions()
    {
        const int Workers = 16;
        const int Rounds = 20;
        var errors = new ConcurrentBag<Exception>();

        Parallel.For(0, Workers, new ParallelOptions { MaxDegreeOfParallelism = Workers }, worker =>
        {
            try
            {
                for (var i = 0; i < Rounds; i++)
                {
                    // Few distinct keys, so the workers collide on the same rows.
                    var location = $"https://app.test/page{i % 4}";
                    var instruction = $"click button {i % 5}";
                    var locator = $"CSS = #b{i % 3}";

                    LocatorCacheService.Update(location, instruction, $"//button[{worker + 1}]");
                    LocatorCacheService.TryGetCached(location, instruction);
                    if (i % 7 == 0)
                    {
                        LocatorCacheService.Remove(location, instruction);
                    }

                    LocatorSelfHealingService.SaveWorkingLocator(locator, "n1 button", location);
                    Assert.AreEqual(HealedXpath, LocatorSelfHealingService.TryHeal(locator, "n2 button", location));
                }
            }
            catch (Exception ex)
            {
                errors.Add(ex);
            }
        });

        Assert.AreEqual(0, errors.Count, string.Join(Environment.NewLine, errors.Select(e => e.ToString())));

        using var db = LocatorCacheDb.Create();
        var cached = db.LocatorCache.AsEnumerable().GroupBy(e => e.AppLocation + "|" + e.Instruction).ToList();
        Assert.IsTrue(cached.Count > 0, "The cache entries were not persisted.");
        Assert.IsTrue(cached.All(g => g.Count() == 1), "A cache key was stored twice.");

        // 4 locations x 3 locators, never removed.
        Assert.AreEqual(12, db.SelfHealingLocators.Count());
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void RegisteredPlugins_AreImportedIntoTheKernelOfEveryThread()
    {
        var first = "ThreadSafetyPluginA" + Guid.NewGuid().ToString("N");
        var second = "ThreadSafetyPluginB" + Guid.NewGuid().ToString("N");
        SemanticKernelService.KernelFactory = () => Kernel.CreateBuilder().Build();
        SemanticKernelService.RegisterPlugin(first, () => new StubLocatorSkill());

        var seen = new ConcurrentBag<bool>();
        RunOnNewThread(() => seen.Add(SemanticKernelService.Kernel.Plugins.TryGetPlugin(first, out _)));
        RunOnNewThread(() => seen.Add(SemanticKernelService.Kernel.Plugins.TryGetPlugin(first, out _)));

        // A plugin registered after the kernels exist reaches them the next time they are used.
        SemanticKernelService.RegisterPlugin(second, () => new StubLocatorSkill());
        RunOnNewThread(() => seen.Add(SemanticKernelService.Kernel.Plugins.TryGetPlugin(first, out _) && SemanticKernelService.Kernel.Plugins.TryGetPlugin(second, out _)));

        Assert.AreEqual(3, seen.Count);
        Assert.IsTrue(seen.All(x => x), "A thread's kernel did not get the registered plugins.");
        Assert.IsTrue(SemanticKernelService.Kernel.Plugins.TryGetPlugin(first, out _) && SemanticKernelService.Kernel.Plugins.TryGetPlugin(second, out _));
    }

    private static void RunOnNewThread(Action action)
    {
        Exception failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.Start();
        thread.Join();
        Assert.IsNull(failure, failure?.ToString());
    }

    private static Kernel CreateKernel(string reply)
    {
        var builder = Kernel.CreateBuilder();
        builder.Services.AddSingleton<IChatCompletionService>(new StubChatCompletion(reply));
        return builder.Build();
    }

    private sealed class StubLocatorSkill
    {
        [KernelFunction]
        public string HealBrokenLocator(string failedLocator, string oldSnapshot, string newSnapshot) => "suggest a locator";
    }

    // A chat completion service that answers every prompt with the same text; no model is called.
    private sealed class StubChatCompletion : IChatCompletionService
    {
        private readonly string _reply;

        public StubChatCompletion(string reply) => _reply = reply;

        public IReadOnlyDictionary<string, object> Attributes { get; } = new Dictionary<string, object>();

        public Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
            ChatHistory chatHistory, PromptExecutionSettings executionSettings = null, Kernel kernel = null, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ChatMessageContent>>(new List<ChatMessageContent> { new ChatMessageContent(AuthorRole.Assistant, _reply) });

        public IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(
            ChatHistory chatHistory, PromptExecutionSettings executionSettings = null, Kernel kernel = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
