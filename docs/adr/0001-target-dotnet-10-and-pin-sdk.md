# 1. Target .NET 10 and pin the SDK major with global.json

Date: 2026-12-10
Status: Accepted

## Context

All six projects targeted `net8.0`, and .NET 8 reached end of support on 2026-11-10. .NET 10 is the current LTS; .NET 11 (STS) is also released and is often the newest SDK on developer machines.

There was no `global.json`, so local builds used whatever SDK was newest on the machine, while CI installed the SDK named in `.github/workflows/build.yml` (`netSdkVersion`). `actions/setup-dotnet` (used by the endjin `run-build-process` action) does not read `global.json`.

The packable projects build with `TreatWarningsAsErrors=true` and `LangVersion=latest` (from Endjin.RecommendedPractices). Analyzer, C# language, NuGet audit and package-pruning behaviour all depend on the SDK, so local builds and CI must use the same SDK major. `Vellum.Cli.Abstractions` is a public package that third-party plugins compile against, and the CLI loads plugins into its own runtime.

## Decision

- All projects target one TFM, the current .NET LTS: `net10.0`. No multi-targeting.
- A repo-root `global.json` pins the SDK major: `"sdk": { "version": "10.0.100", "rollForward": "latestFeature", "allowPrerelease": false }`. It does not select a test runner; the NUnit/ReqnRoll tests run on VSTest.
- CI installs the same major: `netSdkVersion: '10.0.x'` in `.github/workflows/build.yml`. Because setup-dotnet ignores `global.json`, both files change together.
- The `vellum-cli` tool keeps the default roll-forward policy and needs the .NET 10 runtime.

## Consequences

- Local builds and CI use the same SDK major, so warnings-as-errors behave the same in both, and `packages.lock.json` is generated consistently.
- Developers need a 10.0.x SDK. A machine with only a newer major (for example SDK 11) fails fast with a clear message.
- Plugin authors must build against `net10.0` or lower. Plugins and the tool are released together; a plugin built for net10 does not load in an older net8 host.
- Dropping `net8.0` from `Vellum.Cli.Abstractions` is a breaking change for net8 consumers. The release is 0.3.0: `next-version` in `GitVersion.yml` is raised from "0.2" to "0.3".
- The next LTS move (.NET 12) changes `global.json`, `build.yml` and every csproj TFM in one change, following this ADR.
