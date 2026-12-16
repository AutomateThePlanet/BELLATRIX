// <copyright file="LocatorSkill.cs" company="Automate The Planet Ltd.">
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
using Microsoft.SemanticKernel;
using System.Collections.Generic;
using System.Linq;

namespace Bellatrix.Web.LLM.Plugins;
public class LocatorSkill
{
    [KernelFunction]
    public string BuildLocatorPrompt(string htmlSummary, string instruction, List<string> failedSelectors)
    {
        var failedInfo = failedSelectors.Any()
            ? string.Join("\n", failedSelectors.Select(x => $"- {x}"))
            : "(none)";

        return $"""
You are an AI assistant helping with UI test automation.

Your task is to generate a valid, simple, and reliable **XPath selector** for locating a specific UI element, based on:
- A user instruction
- A structured summary of all visible interactive elements
- A list of previously failed selectors

---

🔹 **User Instruction:**  
{instruction}

🔹 **Previously Tried and Failed Selectors:**  
{failedInfo}

🔹 **Page Elements** (one element per line; `n12` is a reference, never a locator; `[S:a>b]` means inside the shadow roots of hosts a > b; `{'{'}...{'}'}` is visible text; generated tokens are already removed):  
{htmlSummary}

---

**Guidelines for Generating XPath:**

✅ Always:
- Use **lowercase tag names**
- Prefer stable attributes in this order: `@data-testid` / `@data-test` / `@data-qa`, then static `@id`, `@name`, `@aria-label` (or role + accessible name), `@placeholder`, `@type`, then `normalize-space()` text for interactive elements, structural paths last
- Use `contains(...)` and `normalize-space(...)` for partial or trimmed text matches
- Wrap all attribute values in **single quotes**: `@name='value'`

🚫 Avoid:
- Omitting quotes around attribute values (`@name=value` → ❌ invalid)
- Using XPath axes like `following::`, `ancestor::`, `preceding-sibling::` unless necessary
- Using `concat()` or `translate()` (these often produce broken XPath)
- Overly deep or complex paths that are fragile to layout changes
- Using `label` unless explicitly listed in the visible elements
- Ignoring elements just because they're inside a shadow root.
- Never use generated or hashed class or id tokens (CSS-module hashes such as Name_x__a1b2c3 or name--a1b2c3, css-xxxx, sc-xxxx, _ngcontent-*, _nghost-*, data-v-*, React ids like :r0:, ids ending in long numbers or hex). They change on every build. Use a class only if it is a readable, hand-written name.
- Do not use positional predicates ([1], position(), last()) unless nothing else identifies the element. Do not key on state (value, checked, disabled, selected).

If multiple correct selectors are possible, choose the **simplest, most direct, and reliable one**.

---

**Return Format:**
Only return a single, valid XPath string.

Examples:
- //input[@placeholder='Search']
- //button[@data-testid='add-to-cart']

Do not include:
- Explanations
- Comments
- Code blocks
- Markdown formatting
- Multiple selectors

Return ONLY a single line of clean, valid XPath with quoted values.
""";
    }

    [KernelFunction]
    public string HealBrokenLocator(string failedLocator, string oldSnapshot, string newSnapshot)
    {
        return $"""
You are an AI assistant helping with UI test automation.

The original locator no longer works:
❌ Failed Locator: {failedLocator}

Your goal is to suggest a valid, simple, and reliable **XPath** locator that finds the **same element** described by the failed locator, using the structural differences between the old and new view summaries.

--- 

Both summaries list elements the same way: one element per line; `n12` is a reference, never a locator; `[S:a>b]` means inside the shadow roots of hosts a > b; `{'{'}...{'}'}` is visible text; generated tokens are already removed. The previous summary may be an older JSON dump.

🔹 **Previously Working View Summary:**
{oldSnapshot}

🔹 **New View Summary After Failure:**
{newSnapshot}

--- 

**Guidelines for Generating XPath:**

✅ Always:
- Use lowercase tag names
- Prefer stable attributes in this order: `@data-testid` / `@data-test` / `@data-qa`, then static `@id`, `@name`, `@aria-label` (or role + accessible name), `@placeholder`, `@type`, then `normalize-space()` text for interactive elements, structural paths last
- Use `contains(...)` or `normalize-space(...)` for partial matches
- Wrap attribute values in **single quotes**: `@name='value'`

🚫 Avoid:
- XPath axes like `following::`, `ancestor::`, etc. unless required
- `concat()`, `translate()`, or very deep/nested XPaths
- Never use generated or hashed class or id tokens (CSS-module hashes such as Name_x__a1b2c3 or name--a1b2c3, css-xxxx, sc-xxxx, _ngcontent-*, _nghost-*, data-v-*, React ids like :r0:, ids ending in long numbers or hex). They change on every build. Use a class only if it is a readable, hand-written name.
- Do not use positional predicates ([1], position(), last()) unless nothing else identifies the element. Do not key on state (value, checked, disabled, selected).

--- 

**Output Format:**
Return ONLY a single, valid XPath selector.

Examples:
- //input[@name='email']
- //button[@type='submit' and normalize-space()='Send']

❌ Do not include:
- Explanations
- Multiple selectors
- Markdown or formatting

Return ONLY the clean XPath selector.
""";
    }
}
