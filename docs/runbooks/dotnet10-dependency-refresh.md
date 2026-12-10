# Runbook: .NET 10 release of vellum-cli and its plugins

Owner: vellum-cli maintainers · Last reviewed: 2026-12-10

## What it does

The 0.3.0 release moves `vellum-cli` (global tool), `Vellum.Cli.Abstractions`, `Vellum.Cli.Cloudinary`, `Vellum.Cli.Tinify` and `Vellum.Templates.Blog` from .NET 8 to .NET 10, applies the Dependabot dependency bumps, and manages package versions centrally (`Solutions/Directory.Packages.props`). Users need the .NET 10 runtime. If it goes wrong, the tool does not install or start, or a plugin is not loaded (the CLI prints a yellow plugin-load warning). There is no service to monitor.

## Dashboards and key signals

- No dashboards. Signals are the GitHub Actions `build` workflow, the nuget.org package pages, and the CLI's own output.
- Build logs: `dotnet-build.log`, `dotnet-test.log`, `dotnet-package.log`, `dotnet-publish.log` from the ZeroFailed build. Normal: 0 warnings, all tests passing, one `.nupkg` per package.
- CLI: `vellum-cli --help` lists `cloudinary` and `tinify` with no `WARNING: one or more plugin assemblies could not be fully loaded` line.

## Alerts

None configured. Treat these as the equivalent triggers.

### Build is red on a PR or on main
- **Means:** restore, build, test or package failed.
- **Impact:** blocks merge, or on `main` blocks the release tag.
- **Check first:** (1) Restore error: NU1507/NU1008/NU1010 means a `Version=` on a `PackageReference` or a missing `NuGet.config` source mapping; "lock file out of date" means `Directory.Packages.props` changed without regenerating `Solutions/Vellum.Cli/packages.lock.json`. (2) SDK: `global.json` and `netSdkVersion` in `.github/workflows/build.yml` disagree, or a build tool (GitVersion 5.8, ReportGenerator, SBOM) won't start on a 10.0-only runner. (3) The unpinned `endjin/...@main` actions changed.
- **Mitigate:** regenerate the lock file with `dotnet restore Solutions/Vellum.Cli.sln --force-evaluate` from the repo root under SDK 10.0.x, then check with `--locked-mode`. For the build-tool case set `DOTNET_ROLL_FORWARD: Major` in `environmentVariablesYaml`. Re-run if the failure is NU1301 (nuget.org unreachable).
- **Escalate to:** repo maintainers.

### User reports tool won't install or start after 0.3.0
- **Means:** the machine has no .NET 10 runtime.
- **Impact:** that user only. Nothing is corrupted.
- **Check first:** `dotnet --list-runtimes` shows `Microsoft.NETCore.App 10.`.
- **Mitigate:** install .NET 10, or pin the previous tool: `dotnet tool install -g vellum-cli --version 0.2.15` (use `update` or uninstall first if already installed).
- **Escalate to:** none unless the report is not a runtime problem.

### User reports a missing plugin command or a plugin-load warning
- **Means:** tool and plugin versions don't match. The likely case is a 0.3.0 (net10) plugin in a 0.2.x (net8) host, for example after rolling the tool back. The reverse was tested before release: published 0.2.15 Cloudinary and Tinify plugins load in the 0.3.0 host with no warning (recommend updating together anyway).
- **Impact:** that plugin's commands are unavailable.
- **Check first:** the assembly path and loader errors in the warning; `vellum-cli plugins list`; tool version `dotnet tool list -g`.
- **Mitigate:** `vellum-cli plugins clear`, then reinstall at the tool's version: `vellum-cli plugins install --package-id Vellum.Cli.Cloudinary --version <tool version>` (same for Tinify). Plain `plugins install` takes the latest, which is wrong for a pinned old host.
- **Escalate to:** repo maintainers if a matching-version plugin fails to load (likely a packaging gap: a DLL missing from the plugin `.nuspec`).

## Common operations

- Turn the feature off: no flag. The TFM is a build property.
- Before merge, open items (not yet done when this was reviewed): the PR's GitHub Actions run is green on `10.0.x`; open `Solutions/Vellum.Cli.sln` once in Visual Studio and check for NU1008; `GitVersion.yml` has `next-version: "0.3"` (raised from "0.2" in this PR).
- Before the tag is trusted: the build of the merge commit must report version 0.3.0. The version comes from `next-version` in `GitVersion.yml`. If the build says 0.2.x, check that file (an endjin pr-autoflow refresh can reset it), and stop before the tag build publishes.
- Pre-release check: run the `build` workflow manually with `forcePublish: true` to publish a prerelease to GitHub Packages (no release created), then smoke test the install from that feed.
- Local pre-merge install check (PowerShell 7, Windows needs .NET 10 installed): build with `./build.ps1`, then run the install from outside the repo, because the repo's `NuGet.config` source mapping makes `--add-source` fail inside it:

  ```powershell
  Push-Location $env:TEMP
  dotnet tool install vellum-cli --tool-path ./vellum-tool --add-source <repo>/_local-nuget-feed --version <local version>
  ./vellum-tool/vellum-cli --help
  Pop-Location
  ```

  `VELLUM_CLI_PLUGIN_PATHS` only works with a plugin built against the same Abstractions version as the host, so a locally built plugin (assembly version 1.0.0.0) does not load into an installed packaged tool. Test plugins from their built `.nupkg` `content/` folders, or run the locally built host (`dotnet run`, or `Solutions/Vellum.Cli/bin/Debug/net10.0/vellum-cli`).
- Release smoke test (clean machine with only .NET 10): `dotnet tool install -g vellum-cli --version <new>`; `vellum-cli plugins install --package-id Vellum.Cli.Cloudinary`; `vellum-cli plugins install --package-id Vellum.Cli.Tinify`; `vellum-cli --help` must list both with no warning. Confirm all five packages exist on nuget.org at the same version. Don't run `vellum-cli cloudinary settings list` and paste the output anywhere: it prints the stored API secret in clear.
- Roll back:
  - Before merge: close the PR.
  - Merged, no tag yet: revert the merge commit on `main`.
  - Released: unlist the bad version of all five packages on nuget.org (versions can't be deleted or reused), tell users to pin `--version 0.2.15`, fix forward with the next version. Users who installed 0.3.0 plugins need `plugins clear` and a pinned reinstall. Optionally delete the GitHub release for the tag.
  - Keep the superseded Dependabot PRs open until the merge is confirmed good.
- Re-run or replay: re-running the build for the same tag fails to push versions that already exist; push only the missing packages with `dotnet nuget push --skip-duplicate` from a maintainer machine, or release the next version.

## Dependencies

| Dependency | If it's down | If it's slow |
| --- | --- | --- |
| nuget.org (only restore source, and publish target) | Restore and publish fail (NU1301); re-run later. No fallback feed. | Slow restore, possible build timeout; re-run. |
| GitHub Actions / `actions/setup-dotnet` | No build. | Slow build. |
| endjin shared actions (`@main`) and ZeroFailed extensions | Build can't start, or behaves differently without a repo change. | Same. |
| NuGet Trusted Publishing (GitHub OIDC) | Tagged build can't publish; fix the policy or re-run. | Re-run. |

## Known issues

- Users on .NET 8 or 9 must stay on 0.2.x. .NET 8 reached end of support on 2026-11-10.
- `vellum-cli plugins install` doesn't check the plugin's target framework against the host (it uses "any"), and the plugin `.nuspec` files carry no dependency or framework metadata. A net10 plugin in a net8 host is not blocked at install time; it fails at load. This direction was not tested before release.
- With the repo `NuGet.config` (`<clear/>`, source mapping), `dotnet tool install --add-source` and similar commands fail when run from inside the repo. Run them from outside, or add the source to a mapping.
- `FileSystemRoamingProfileAppEnvironment` finds debugger-attached plugins by matching a path ending `bin\Debug\net10.0` (Windows separator). When the TFM changes again, update that string and the comment above it (`git grep -nI net10` outside the csproj files).
- StyleCop and Roslynator analyzers are enforced in CLI, CI and Visual Studio builds, at the versions in `Solutions/Directory.Packages.props` (see ADR 0002). If Visual Studio reports NU1008 after an Endjin.RecommendedPractices upgrade, the package has added an analyzer reference that `Solutions/Directory.Build.targets` does not handle yet.
- PR #299 (`feature/dotnet-10`) overlaps this change and will need to adopt `Solutions/Directory.Packages.props` when it merges `main`.
