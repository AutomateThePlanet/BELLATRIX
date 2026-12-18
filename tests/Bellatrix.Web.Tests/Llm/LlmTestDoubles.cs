// <copyright file="LlmTestDoubles.cs" company="Automate The Planet Ltd.">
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
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bellatrix.LLM.Locators;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace Bellatrix.Web.Tests.Llm;

// A browser that is a function: the test says what a lookup finds, and the calls are recorded.
internal sealed class FakeProbe : ILocatorProbe
{
    private readonly Func<IReadOnlyList<string>, string, string, ProbeResult> _handler;

    public FakeProbe(Func<IReadOnlyList<string>, string, string, ProbeResult> handler) => _handler = handler;

    public List<string> Calls { get; } = new List<string>();

    public ProbeResult Probe(IReadOnlyList<string> hostPath, string kind, string value)
    {
        Calls.Add($"{string.Join(">", hostPath)}|{kind}|{value}");
        return _handler(hostPath, kind, value);
    }
}

// A chat completion service that answers from a function of the prompt, records the prompts and counts the calls; no model is called.
internal sealed class ScriptedChatCompletion : IChatCompletionService
{
    private readonly Func<string, string> _reply;
    private int _calls;

    public ScriptedChatCompletion(Func<string, string> reply) => _reply = reply;

    public int Calls => _calls;

    public List<string> Prompts { get; } = new List<string>();

    public IReadOnlyDictionary<string, object> Attributes { get; } = new Dictionary<string, object>();

    public Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
        ChatHistory chatHistory, PromptExecutionSettings executionSettings = null, Kernel kernel = null, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _calls);
        var prompt = chatHistory[chatHistory.Count - 1].Content ?? string.Empty;
        lock (Prompts)
        {
            Prompts.Add(prompt);
        }

        return Task.FromResult<IReadOnlyList<ChatMessageContent>>(new List<ChatMessageContent> { new ChatMessageContent(AuthorRole.Assistant, _reply(prompt)) });
    }

    public IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(
        ChatHistory chatHistory, PromptExecutionSettings executionSettings = null, Kernel kernel = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}
