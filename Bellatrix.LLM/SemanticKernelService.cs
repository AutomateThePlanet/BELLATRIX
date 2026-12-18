// <copyright file="SemanticKernelService.cs" company="Automate The Planet Ltd.">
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
using Microsoft.KernelMemory;
using Microsoft.SemanticKernel;
using System.Collections.Concurrent;

namespace Bellatrix.LLM;

public class SemanticKernelService
{
    private static readonly ThreadLocal<Kernel> _kernel = new();
    private static readonly ThreadLocal<IKernelMemory> _memory = new();
    private static readonly ThreadLocal<ConcurrentDictionary<string, string>> _locatorCache = new(() => new ConcurrentDictionary<string, string>());

    // Plugins registered by the *PluginsConfiguration classes. Every thread has its own kernel, so each kernel imports them itself.
    private static readonly object _pluginsLock = new();
    private static readonly List<(string Name, Func<object> Factory)> _plugins = new();
    private static readonly ThreadLocal<int> _importedPlugins = new(() => 0);

    // The kernel generation a thread's kernel was built for (see KernelFactory).
    private static int _kernelGeneration;
    private static readonly ThreadLocal<int> _threadKernelGeneration = new(() => 0);
    private static Func<Kernel>? _kernelFactory;

    /// <summary>
    /// Replaces how each thread's kernel is built (custom setup, tests with a stub chat completion service). Null (the default) builds it
    /// from the LargeLanguageModelsSettings. Threads rebuild their kernel after it changes.
    /// </summary>
    public static Func<Kernel>? KernelFactory
    {
        get => _kernelFactory;
        set
        {
            _kernelFactory = value;
            Interlocked.Increment(ref _kernelGeneration);
        }
    }

    /// <summary>
    /// Registers a plugin for the kernel of every thread: each thread imports it the next time it reads <see cref="Kernel"/>.
    /// Registering a name twice keeps the first registration.
    /// </summary>
    public static void RegisterPlugin(string name, Func<object> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(factory);
        lock (_pluginsLock)
        {
            if (_plugins.All(x => x.Name != name))
            {
                _plugins.Add((name, factory));
            }
        }
    }

    public static Kernel Kernel
    {
        get
        {
            EnsureInitialized();
            var kernel = _kernel.Value;
            if (kernel != null)
            {
                ImportRegisteredPlugins(kernel);
            }

            return kernel!;
        }
    }

    private static void ImportRegisteredPlugins(Kernel kernel)
    {
        (string Name, Func<object> Factory)[] pending;
        lock (_pluginsLock)
        {
            if (_importedPlugins.Value >= _plugins.Count)
            {
                return;
            }

            pending = _plugins.Skip(_importedPlugins.Value).ToArray();
            _importedPlugins.Value = _plugins.Count;
        }

        foreach (var (name, factory) in pending)
        {
            if (!kernel.Plugins.TryGetPlugin(name, out _))
            {
                kernel.ImportPluginFromObject(factory(), name);
            }
        }
    }

    public static IKernelMemory Memory
    {
        get
        {
            EnsureInitialized();
            return _memory.Value!;
        }
    }

    public static ConcurrentDictionary<string, string> LocatorCache => _locatorCache.Value!;

    private static void EnsureInitialized()
    {
        var generation = Volatile.Read(ref _kernelGeneration);
        if (_threadKernelGeneration.Value != generation)
        {
            _kernel.Value = null!;
            _importedPlugins.Value = 0;
            _threadKernelGeneration.Value = generation;
        }

        var factory = _kernelFactory;
        if (factory != null)
        {
            _kernel.Value ??= factory();
            return;
        }

        if (_kernel.Value != null && _memory.Value != null)
            return;

        var llmSettings = ConfigurationService.GetSection<LargeLanguageModelsSettings>();
        if (llmSettings == null)
            return;
        
        var genSettings = llmSettings.ModelSettings[0];
        var embedSettings = llmSettings.ModelSettings[1];

        var builder = Kernel.CreateBuilder();
        builder.AddAzureOpenAIChatCompletion(
            deploymentName: genSettings.Deployment,
            endpoint: SecretsResolver.GetSecret(() => genSettings.Endpoint),
            apiKey: SecretsResolver.GetSecret(() => genSettings.Key));

        var memory = new KernelMemoryBuilder()
            .WithQdrantMemoryDb(llmSettings.QdrantMemoryDbEndpoint)
            .WithAzureOpenAITextGeneration(new AzureOpenAIConfig
            {
                APIKey = SecretsResolver.GetSecret(() => genSettings.Key),
                Endpoint = SecretsResolver.GetSecret(() => genSettings.Endpoint),
                Deployment = genSettings.Deployment,
                Auth = AzureOpenAIConfig.AuthTypes.APIKey
            })
            .WithAzureOpenAITextEmbeddingGeneration(new AzureOpenAIConfig
            {
                APIKey = SecretsResolver.GetSecret(() => embedSettings.Key),
                Endpoint = SecretsResolver.GetSecret(() => embedSettings.Endpoint),
                Deployment = embedSettings.EmbeddingDeployment,
                Auth = AzureOpenAIConfig.AuthTypes.APIKey
            })
            .Build(new KernelMemoryBuilderBuildOptions
            {
                AllowMixingVolatileAndPersistentData = true
            });

        _kernel.Value = builder.Build();
        _memory.Value = memory;
    }
}