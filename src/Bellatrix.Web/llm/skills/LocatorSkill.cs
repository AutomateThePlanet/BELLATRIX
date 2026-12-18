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

        const string answerExample = """{"ref":"n12","candidates":[{"kind":"css","value":"[data-testid='add-to-cart']"},{"kind":"xpath","value":"//button[@data-testid='add-to-cart']"}]}""";
        const string shadowExample = """{"ref":"n20","candidates":[{"kind":"css","value":"button[aria-label='Save']","shadowPath":["app-shell","settings-panel"]}]}""";

        return $"""
You are an AI assistant helping with UI test automation.

Find the ONE element the user describes and give up to 3 locators for it, best first.

🔹 **User Instruction:**
{instruction}

🔹 **Previously Tried and Failed Locators:**
{failedInfo}

🔹 **Page Elements** (one element per line; `n12` is a reference, never a locator; `[S:a>b]` means inside the shadow roots of hosts a > b; `{'{'}...{'}'}` is visible text; generated tokens are already removed):
{htmlSummary}

---

**Rules for the locators:**

✅ Always:
- Order the candidates: CSS on `data-testid` / `data-test` / `data-qa` first, then CSS on role or aria-label and other stable attributes (static id, name, placeholder, type), then other CSS, and XPath last
- Make every candidate match exactly this one element on the page, not a list and not one of several similar elements
- XPath: lowercase tag names, single quotes around attribute values, prefer `@data-testid` / `@data-test` / `@data-qa`, then static `@id`, `@name`, `@aria-label`, `@placeholder`, `@type`, then `normalize-space()` text for interactive elements
- Inside a shadow root (the line shows `[S:...]`) use CSS only, never XPath: list the CSS selectors of the shadow hosts in `shadowPath`, outermost first, and make `value` relative to the innermost shadow root

🚫 Never:
- Use generated or hashed class or id tokens (CSS-module hashes such as Name_x__a1b2c3 or name--a1b2c3, css-xxxx, sc-xxxx, _ngcontent-*, _nghost-*, data-v-*, React ids like :r0:, ids ending in long numbers or hex). They change on every build. Use a class only if it is a readable, hand-written name.
- Use positions (:nth-child, [1], position(), last()) unless nothing else identifies the element
- Use state (value, checked, disabled, selected, aria-expanded, is-active classes)
- Use `concat()`, `translate()` or XPath axes like `following::` and `ancestor::` unless nothing else works
- Use `label` unless it is listed in the page elements

---

**Answer Format:**
Answer with JSON only, no explanations and no Markdown. `ref` is the reference of the line of the element you chose, `kind` is "css" or "xpath", `shadowPath` is only for an element inside shadow DOM.

Example:
{answerExample}

Example inside shadow DOM:
{shadowExample}

If the element is not in the list, answer Unknown.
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
