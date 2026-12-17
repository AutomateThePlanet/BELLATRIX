# Integrations in BELLATRIX 6.0

The framework projects (Web, Playwright, Desktop, Mobile, Api, Layout) only contain what every test needs. The optional parts live in
integration projects under `src/integrations` and in their own packages. This page lists **how each one is registered**, because for the
extracted integrations that is now an explicit call, while Allure is still registered automatically.

> It describes `next/6.0` once the BugReporting, DynamicTestCases and CognitiveServices/AWS/KeyVault extraction branches are merged.
> The Allure section describes the code as it is today.

## Allure: registered automatically (unchanged)

- Package: `Bellatrix.Results.Allure` (`src/Bellatrix.Allure`). It stays a project/package reference of the framework projects
  (`Bellatrix.Web`, `Bellatrix.Desktop`, `Bellatrix.Mobile`, `Bellatrix.Api`; `Bellatrix.Playwright` gets it through `Bellatrix.Api`),
  so an `[AllureSuite]`/`[AllureFeature]`... attribute compiles in a consumer project without any extra reference.
- Registration: the test base classes call `AllurePlugin.Add()` themselves, once per process, in `Configure()`:
  `MSTest.WebTest`/`NUnit.WebTest` (Web and Playwright), `APITest`, `DesktopTest`, `AndroidTest`, `IOSTest` (MSTest and NUnit variants).
  Nothing has to be called by the consumer.
- It does something only when `allureReportingSettings.isEnabled` is `true` in `testFrameworkSettings.*.json`: then `AllureWorkflowPlugin` is
  registered as a workflow, screenshot and video plugin and `ALLURE_CONFIG` is pointed at `allureConfig.json` next to the assembly.
- The repository's own test projects also call `AllurePlugin.Add()` from their assembly initialize method; a consumer does not need to.

## Extracted integrations: registered with an explicit call

Reference the package for your platform and call its `Add()` once before the tests run (for example from `[AssemblyInitialize]`).
Without the call the integration does nothing; BugReporting and DynamicTestCases are configured by settings, so a consumer that enables
them in `testFrameworkSettings` but does not add the call gets no bug reports / test cases and no error.

| Integration | Packages (project folder) | Registration call | Also provides |
|---|---|---|---|
| Bug reporting (Jira, Azure DevOps) | `Bellatrix.BugReporting.Web`, `.Playwright`, `.Desktop`, `.Mobile`, `.Api`, `.Layout` (`src/integrations/BugReporting`) | `WebBugReporting.Add()`, `PlaywrightBugReporting.Add()`, `DesktopBugReporting.Add()`, `AndroidBugReporting.Add()` / `IOSBugReporting.Add()`, `ApiBugReporting.Add()`, `LayoutBugReporting.Add()` | |
| Dynamic test cases (Azure DevOps, qTest) | `Bellatrix.DynamicTestCases.Web`, `.Playwright`, `.Desktop`, `.Mobile`, `.Api`, `.Layout` (`src/integrations/DynamicTestCases`) | `WebDynamicTestCases.Add()`, `PlaywrightDynamicTestCases.Add()`, `DesktopDynamicTestCases.Add()`, `AndroidDynamicTestCases.Add()` / `IOSDynamicTestCases.Add()`, `ApiDynamicTestCases.Add()`, `LayoutDynamicTestCases.Add()` | `App.TestCases`, `this.TestCases` in page objects |
| Key Vault secrets | `Bellatrix.KeyVault` (`src/Bellatrix.KeyVault`) | `KeyVaultSecrets.Add()` | `vault_...` values in settings and capabilities; without it a `vault_...` value throws |
| Computer vision / form recognizer | `Bellatrix.CognitiveServices.Web`, `.Desktop`, `.Mobile`, `.Playwright` (`src/integrations/CognitiveServices`) | none (resolved from the container) | `App.ComputerVision`, `App.FormRecognizer`, `component.AIAnalyze()` |
| AWS (S3, Rekognition, Secrets Manager) | `Bellatrix.AWS.Web`, `.Desktop`, `.Mobile`, `.Playwright` (`src/integrations/AWS`) | none (resolved from the container) | `App.AWS` |

Notes:

- Calling `BugReportingPlugin.Add()` / `DynamicTestCasesPlugin.Add()` more than once is safe, so a Web test project that also uses the API
  client can call `WebBugReporting.Add()` and `ApiBugReporting.Add()`.
- `Layout*` registrations are only needed when layout assertions are used.
- The extension members (`App.TestCases`, `App.AWS`, ...) are declared in the namespace of the type they extend, so they work without an extra `using`
  once the package is referenced.
