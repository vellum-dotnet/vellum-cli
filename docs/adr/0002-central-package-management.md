# 2. Manage NuGet package versions centrally

Date: 2026-12-10
Status: Accepted

## Context

The solution has six projects. Several packages (Spectre.Console, Spectre.Console.Cli, Spectre.IO, Endjin.RecommendedPractices.GitHub, Corvus.Testing.ReqnRoll.NUnit) are referenced from more than one project, each with its own `Version`. Dependabot raises version bumps per project file, and versions can drift. The host and its plugins share `Vellum.Cli.Abstractions` and Spectre.Console.Cli, so a version split between projects is a runtime risk, not only an inconvenience.

Endjin.RecommendedPractices injects `StyleCop.Analyzers` and `Roslynator.Analyzers` as versioned `PackageReference` items from its package build targets. NuGet restore doesn't import package build targets, so those references are never restored in CLI builds.

With Central Package Management (CPM) and more than one package source, NuGet raises NU1507, which is an error in projects that treat warnings as errors. Developer machines commonly have more than one source configured.

## Decision

- Enable NuGet Central Package Management: `Solutions/Directory.Packages.props` sets `ManagePackageVersionsCentrally=true` and holds one `<PackageVersion>` per package. It sits next to the projects and the solution, where Dependabot looks (`directory: /Solutions`).
- Project files keep `<PackageReference Include="..." />` with no `Version`. Asset metadata (`PrivateAssets`, `IncludeAssets`) stays on the reference. Each project still references only the packages it uses; `GlobalPackageReference` is not used.
- `VersionOverride` is not used. A project needing a different version is a design decision and is recorded.
- Transitive pinning (`CentralPackageTransitivePinningEnabled`) stays off. A vulnerable transitive package is fixed by adding a `PackageVersion` plus a direct reference in the affected project, or by turning pinning on in a separate change.
- The analyzer references injected by Endjin.RecommendedPractices are not listed centrally and are left as they are. Making the analyzers run in CLI builds (restore-only references with central versions) is a separate decision, because it turns on new build-breaking rules.
- A repo-root `NuGet.config` clears inherited sources, uses nuget.org only, and maps `*` to it.

## Consequences

- One place to read and change a version. Dependabot updates `Directory.Packages.props` once per package.
- All projects use the same version of a package, which keeps the host and plugin builds consistent.
- A project file that adds `Version=` to a `PackageReference` fails restore (NU1008). This is intended.
- Builds no longer pick up packages from machine-level feeds. Adding a feed means editing `NuGet.config`, including its source mapping.
- `Solutions/Vellum.Cli/packages.lock.json` must be regenerated (and committed in the same change) whenever `Directory.Packages.props` changes a package in its graph. Dependabot does this itself.
- If Endjin.RecommendedPractices' build-time analyzer references ever become visible to restore (for example in a tool that evaluates package targets), they will raise NU1008, and the analyzer decision above has to be revisited.
