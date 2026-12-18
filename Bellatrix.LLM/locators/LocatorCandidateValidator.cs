// <copyright file="LocatorCandidateValidator.cs" company="Automate The Planet Ltd.">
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

using Bellatrix.LLM.Snapshots.Lines;

namespace Bellatrix.LLM.Locators;

/// <summary>A candidate that failed a check, and which one.</summary>
public sealed record CandidateRejection(LocatorCandidate Candidate, string Reason);

/// <summary>The candidates that passed every check (best first) and the ones that did not.</summary>
public sealed class ValidationResult
{
    /// <summary>At most <see cref="LocatorCandidateValidator.MaxCandidates"/> candidates, in the order they were proposed.</summary>
    public IReadOnlyList<LocatorCandidate> Accepted { get; init; } = Array.Empty<LocatorCandidate>();

    /// <summary>The rejected candidates with the reason.</summary>
    public IReadOnlyList<CandidateRejection> Rejected { get; init; } = Array.Empty<CandidateRejection>();

    /// <summary>False when there was no target element to compare with (no ref), so onTarget was not checked.</summary>
    public bool OnTargetChecked { get; init; }
}

/// <summary>
/// Decides which proposed locators are usable, with the checks of BELLATRIX-Agent's <c>locator --ref</c>: the static checks
/// (<see cref="CandidateChecks"/>: noState, nonPositional, nonVolatile), exactly one match on the live page in the candidate's own
/// search context (a shadowPath is followed host by host, each host unique in its own root), and, when the target element is known,
/// that the match is that element (<see cref="ElementIdentity"/>). XPath is never accepted inside a shadow root. The browser side is
/// an <see cref="ILocatorProbe"/>.
/// </summary>
public static class LocatorCandidateValidator
{
    /// <summary>At most this many candidates are accepted.</summary>
    public const int MaxCandidates = 3;

    /// <summary>Checks the candidates in order and keeps the first three that pass.</summary>
    /// <param name="candidates">The proposed candidates, best first.</param>
    /// <param name="target">The record of the element the candidates are for; null when it is not known (onTarget is then not checked).</param>
    /// <param name="probe">The live page.</param>
    public static ValidationResult Validate(IReadOnlyList<LocatorCandidate> candidates, RawElementRecord? target, ILocatorProbe probe)
    {
        var accepted = new List<LocatorCandidate>();
        var rejected = new List<CandidateRejection>();
        var hostCache = new Dictionary<string, string?>(StringComparer.Ordinal);
        var targetInShadowRoot = target is { HostChain.Count: > 0 };

        foreach (var candidate in candidates)
        {
            if (accepted.Count == MaxCandidates)
            {
                break;
            }

            var reason = Check(candidate, target, targetInShadowRoot, probe, hostCache);
            if (reason == null)
            {
                accepted.Add(candidate);
            }
            else
            {
                rejected.Add(new CandidateRejection(candidate, reason));
                Logger.LogInformation("Locator candidate {0} rejected: {1}", candidate.ToString(), reason);
            }
        }

        if (target == null && accepted.Count > 0)
        {
            Logger.LogInformation("onTarget not checked: the model gave no element reference for {0} locator candidate(s).", accepted.Count);
        }

        return new ValidationResult { Accepted = accepted, Rejected = rejected, OnTargetChecked = target != null };
    }

    private static string? Check(LocatorCandidate candidate, RawElementRecord? target, bool targetInShadowRoot, ILocatorProbe probe, Dictionary<string, string?> hostCache)
    {
        if (string.IsNullOrWhiteSpace(candidate.Value))
        {
            return "empty locator";
        }

        if (candidate.IsXPath && (candidate.ShadowPath.Count > 0 || targetInShadowRoot))
        {
            return "XPath is not supported inside a shadow root";
        }

        var failedStatic = StaticReason(candidate.Kind, candidate.Value);
        if (failedStatic != null)
        {
            return failedStatic;
        }

        var hostPath = new List<string>();
        for (var i = 0; i < candidate.ShadowPath.Count; i++)
        {
            var host = candidate.ShadowPath[i];
            var hostStatic = StaticReason(LocatorKinds.Css, host);
            if (hostStatic != null)
            {
                return $"shadow host '{host}': {hostStatic}";
            }

            var key = string.Join("\u0001", hostPath) + "\u0002" + host;
            if (!hostCache.TryGetValue(key, out var hostProblem))
            {
                hostProblem = CheckHost(probe, hostPath, host, target is not null && i < target.HostChain.Count ? target.HostChain[i] : null);
                hostCache[key] = hostProblem;
            }

            if (hostProblem != null)
            {
                return hostProblem;
            }

            hostPath.Add(host);
        }

        var found = probe.Probe(hostPath, candidate.Kind, candidate.Value);
        if (found.Error != null)
        {
            return "could not run: " + found.Error;
        }

        if (found.Matches != 1)
        {
            return found.Matches == 0 ? "matched no element" : $"matched {found.Matches} elements, not one";
        }

        if (target != null && (found.Only == null || !ElementIdentity.Matches(found.Only, target)))
        {
            return "matched another element than the one picked";
        }

        return null;
    }

    private static string? StaticReason(string kind, string value)
    {
        var checks = CandidateChecks.Evaluate(kind, value);
        if (!checks.NoState)
        {
            return "built on state (value, checked, disabled, is-active, ...)";
        }

        if (!checks.NonPositional)
        {
            return "positional (nth-child, [2], last())";
        }

        if (!checks.NonVolatile)
        {
            return "built on a generated id, class or text";
        }

        return null;
    }

    private static string? CheckHost(ILocatorProbe probe, IReadOnlyList<string> prefix, string host, string? expectedTag)
    {
        var found = probe.Probe(prefix, LocatorKinds.Css, host);
        if (found.Error != null)
        {
            return $"shadow host '{host}' cannot be used: {found.Error}";
        }

        if (found.Matches != 1)
        {
            return $"shadow host '{host}' matched {found.Matches} elements, not one";
        }

        if (expectedTag != null && found.Only != null && !string.Equals(found.Only.Tag, expectedTag, StringComparison.Ordinal))
        {
            return $"shadow host '{host}' is not a <{expectedTag}>";
        }

        return null;
    }
}
