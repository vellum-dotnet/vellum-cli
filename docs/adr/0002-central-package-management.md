# 2. Manage NuGet package versions centrally

Date: 2026-12-10
Status: Accepted

## Context

The solution has six projects. Several packages (Spectre.Console, Spectre.Console.Cli, Spectre.IO, Endjin.RecommendedPractices.GitHub, Corvus.Testing.ReqnRoll.NUnit) are referenced from more than one project, each with its own `Version`. Dependabot raises version bumps per project file, and versions can drift. The host and its plugins share `Vellum.Cli.Abstractions` and Spectre.Console.Cli, so a version split between projects is a runtime risk, not only an inconvenience.

Endjin.RecommendedPractices injects `StyleCop.Analyzers` and `Roslynator.Analyzers` as versioned `PackageReference` items from its package build targets. The command-line restore evaluates projects without package imports (`ExcludeRestorePackageImports=true`), so it never sees those references and CLI and CI builds run without the analyzers. Visual Studio's restore evaluates projects with package imports, so it does see them. Under CPM their `Version` makes it fail with NU1008, and it leaves an empty `packages.lock.json` behind.

With Central Package Management (CPM) and more than one package source, NuGet raises NU1507, which is an error in projects that treat warnings as errors. Developer machines commonly have more than one source configured.

## Decision

- Enable NuGet Central Package Management: `Solutions/Directory.Packages.props` sets `ManagePackageVersionsCentrally=true` and holds one `<PackageVersion>` per package. It sits next to the projects and the solution, where Dependabot looks (`directory: /Solutions`).
- Project files keep `<PackageReference Include="..." />` with no `Version`. Asset metadata (`PrivateAssets`, `IncludeAssets`) stays on the reference. Each project still references only the packages it uses; `GlobalPackageReference` is not used.
- `VersionOverride` is not used. A project needing a different version is a design decision and is recorded.
- Transitive pinning (`CentralPackageTransitivePinningEnabled`) stays off. A vulnerable transitive package is fixed by adding a `PackageVersion` plus a direct reference in the affected project, or by turning pinning on in a separate change.
- The two analyzers get central `PackageVersion` entries, at the versions Endjin.RecommendedPractices 2.1.18 uses. `Solutions/Directory.Build.targets` applies them only to projects that reference Endjin.RecommendedPractices.GitHub and haven't set `EndjinDisableCodeAnalysis`:
  - during command-line restore, it declares the two references without a version, so the CLI restores what Visual Studio restores;
  - otherwise, it clears the `Version` that the package targets set, so the central version applies and Visual Studio's restore no longer fails with NU1008.
  
  Visual Studio and the CLI then produce the same `packages.lock.json`, and the analyzers run in CLI and CI builds too. When this was introduced they found six violations, which were fixed in the same change.
- A repo-root `NuGet.config` clears inherited sources, uses nuget.org only, and maps `*` to it.

## Consequences

- One place to read and change a version. Dependabot updates `Directory.Packages.props` once per package.
- All projects use the same version of a package, which keeps the host and plugin builds consistent.
- A project file that adds `Version=` to a `PackageReference` fails restore (NU1008). This is intended.
- Builds no longer pick up packages from machine-level feeds. Adding a feed means editing `NuGet.config`, including its source mapping.
- `Solutions/Vellum.Cli/packages.lock.json` must be regenerated (and committed in the same change) whenever `Directory.Packages.props` changes a package in its graph. Dependabot does this itself.
- StyleCop and Roslynator rules are now enforced in every build, with warnings as errors, not only in Visual Studio.
- The analyzer versions are now ours, not Endjin.RecommendedPractices'. Dependabot can update them in `Directory.Packages.props`. When Endjin.RecommendedPractices is upgraded, check whether it adds or renames analyzer references; any new one needs a `PackageVersion` and an entry in `Directory.Build.targets`, or Visual Studio's restore fails with NU1008 again.
