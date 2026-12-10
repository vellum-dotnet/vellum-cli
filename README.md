# vellum-cli

[![Build Status](https://dev.azure.com/endjin-labs/vellum.cli/_apis/build/status/vellum-dotnet.vellum.cli?branchName=main)](https://dev.azure.com/endjin-labs/vellum.cli/_build/latest?definitionId=4&branchName=main)
[![GitHub license](https://img.shields.io/badge/License-Apache%202-blue.svg)](https://raw.githubusercontent.com/vellum-dotnet/vellum-cli/main/LICENSE)
[![IMM](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum.cli/total?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/total?cache=false)

`Vellum` is a Static Content Management System, available as a .NET Global Tool, and is built using Microsoft's `System.CommandLine` [libraries](https://github.com/dotnet/command-line-api). These packages, while still marked as experimental, are seeing lots of real-world usage, including tools such as [BenchmarkDotNet](https://github.com/dotnet/BenchmarkDotNet) and [.NET Interactive](https://github.com/dotnet/interactive). A useful blog post for understanding `System.CommandLine` is [Radu Matei's](https://twitter.com/matei_radu) blog post "[Building self-contained, single executable .NET Core 3 CLI tools](https://radu-matei.com/blog/self-contained-dotnet-cli/)".

## Requirements

`vellum-cli` 0.3.0 and later needs the [.NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) runtime or SDK. To check which runtimes you have, run:

`dotnet --list-runtimes`

The list must include a line that starts with `Microsoft.NETCore.App 10.`.

If you only have .NET 8 or .NET 9, `dotnet tool install` fails, or an installed tool does not start. Install .NET 10, or stay on version 0.2.15:

`dotnet tool install -g vellum-cli --version 0.2.15`

Update the tool and its plugins together. A plugin built for an older version of `vellum-cli` can still load, but this combination is not the recommended one.

## dotnet global tools

`vellum-cli` is a [.NET global tool](https://docs.microsoft.com/en-us/dotnet/core/tools/global-tools), which means once installed, it's available on the PATH of your machine. 

To list all the global tools installed on your machine, open a command prompt and type:

`dotnet tool list -g`

To install the `vellum-cli` global tool use the following command:

`dotnet tool install -g vellum-cli`

To install a specific version, use:

`dotnet tool install -g vellum-cli --version <version-number>`

To update to the latest version of the tool, use:

`dotnet tool update -g vellum-cli`

To uninstall the tool, use:

`dotnet tool uninstall -g vellum-cli`

## dotnet-suggest

`vellum-cli` supports [dotnet suggest](https://github.com/dotnet/command-line-api/wiki/dotnet-suggest), for tab based auto completion.

To install dotnet suggest:

`dotnet tool install -g dotnet-suggest`

Next check if you have a PowerShell profile configured, by opening a PowerShell prompt and typing the following:

`echo $profile`

You should see something like:

`$ENV:USERPROFILE\Documents\PowerShell\Microsoft.PowerShell_profile.ps1`

If you don't see such a file run the following command:

`Invoke-WebRequest -Uri https://raw.githubusercontent.com/dotnet/command-line-api/main/src/System.CommandLine.Suggest/dotnet-suggest-shim.ps1 -OutFile $profile`

Otherwise, copy the contents of the file above and paste it into your pre-existing profile.

## Commands

Once you have `dotnet-suggest` installed, you can use `vellum-cli` then TAB to explore the available commands. Here is a detailed list of the available commands:

`vellum-cli environment` - Manipulate the vellum-cli environment & settings. Will list available sub-commands.

`vellum-cli environment init` - Initialize the environment & settings.

`vellum-cli environment set --username <USER.NAME>` - Sets the current User's username.

`vellum-cli environment set --workspace-path <PATH>` - Sets the path to your vellum workspace.

`vellum-cli environment set --publish-path <PATH>` - Sets the path to where your artefacts are generated.

`vellum-cli environment set --key <KEY> --value <VALUE>` - Store key value pairs in configuration.

`vellum-cli plugins install --package-id <PACKAGE ID>` - Install a vellum-cli plugin.

`vellum-cli plugins uninstall --package-id <PACKAGE ID>` - Uninstall a vellum-cli plugin.

NOT IMPLEMENTED YET `vellum-cli plugins list available` - Lists available vellum-cli plugins from the default package repository (nuget.org).

`vellum-cli plugins list` - Lists installed vellum-cli plugins.

`vellum-cli plugins clear` - Deletes everything installed in the vellum-cli plugin folder (`endjin/vellum-cli/plugins` under the .NET `ApplicationData` folder: `%APPDATA%` on Windows, `$XDG_CONFIG_HOME` or `~/.config` on Linux, and `~/Library/Application Support` on macOS). It never deletes directories listed in `VELLUM_CLI_PLUGIN_PATHS`.

`vellum-cli new --template-name <TEMPLATE NAME> [--path <PATH>]` - Will create a new file based on the template name selected. The location is derived by convention based on the template content-type, but can be overriden by the `--path` option. 

## Plugins

`vellum-cli` supports external plugins.

### Loading a locally built plugin

To load a plugin you have built yourself, set `VELLUM_CLI_PLUGIN_PATHS` to the directory that contains the plugin's build output. Separate several directories with the platform path separator (`;` on Windows, `:` on Linux and macOS). When the variable is set, `vellum-cli` loads plugins only from those directories, not from the installed plugin folder.

A relative entry is resolved against the current directory, so it depends on where you run `vellum-cli`. If a directory does not exist, `vellum-cli` skips it and prints a warning. If you set the variable permanently (for example in a shell profile), use absolute paths.

A pair of double quotes around an entry is removed, so `set VELLUM_CLI_PLUGIN_PATHS="C:\My Plugins"` in Windows `cmd`, which keeps the quotes in the value, works. A lone quote is left as it is. An entry can't contain the path separator, even inside quotes.

If the variable is empty or contains only whitespace, it counts as unset and `vellum-cli` loads the installed plugins. If it is set but holds no usable entry, for example `""` or only separators (`;`), `vellum-cli` loads no plugins at all, including installed ones, and prints no warning.

The examples below use the output path `bin\Debug\net10.0` (`bin/Debug/net10.0` on Linux and macOS). That is the path `dotnet build Solutions/Vellum.Cli.sln` produces, so run that command from the repository root first. Building a single project writes to `bin\net10.0` instead, and an old `bin\Debug` folder from an earlier solution build could then be loaded by mistake.

From the repository root, on Windows:

`$env:VELLUM_CLI_PLUGIN_PATHS = "Solutions\Vellum.Cli.Cloudinary\bin\Debug\net10.0"`

On Linux and macOS:

`export VELLUM_CLI_PLUGIN_PATHS="Solutions/Vellum.Cli.Cloudinary/bin/Debug/net10.0"`

Then start the `vellum-cli` you built from the same source tree:

`dotnet Solutions/Vellum.Cli/bin/Debug/net10.0/vellum-cli.dll --help`

The command list must include `cloudinary`. If a plugin cannot load, `vellum-cli` prints a warning that names the assembly.

Use a `vellum-cli` that you built yourself for this. A plugin that you build locally does not load into a `vellum-cli` that you installed with `dotnet tool install`. The two builds have different versions of the `Vellum.Cli.Abstractions` assembly, and the load fails with "Could not load file or assembly 'Vellum.Cli.Abstractions, Version=1.0.0.0'". To test a plugin with an installed tool, install the plugin from its package: `vellum-cli plugins install --package-id <PACKAGE ID>`.

### Cloudinary

[Cloudinary](https://cloudinary.com/) is a Content Delivery Network that also offers sophiticated APIs for manipulating media. 

`vellum-cli cloudinary settings list` - lists the current settings.

`vellum-cli cloudinary settings update --cloud <CLOUD> --key <KEY> --secret <SECRET>` - update the settings for Cloudinary authentication.

`vellum-cli cloudinary upload --file-path <FILE PATH>` - uploads the file to `assets/images/blog/<YYYY>/<MM>/<lowercase_file_name>` and will return you the full public path.

### Tinify

[Tinify](https://tinypng.com/) is an API for optimising PNG and JPG image formats.

To use, first you need to register for an [API Key](https://tinypng.com/developers), this will allow you to process 500 images per month.

`vellum-cli tinify settings update --key <KEY>` - updates tinify setting with your API Key.

`vellum-cli tinify settings list` - lists your tinify settings.

## Building from source

You need the .NET 10 SDK. The file `global.json` in the repository root pins the SDK to version 10.0.100 or a later 10.0 feature band. If you only have an SDK from another major version, the `dotnet` command fails with a message that it cannot find a compatible SDK. Run `dotnet --version` from the repository root. It must print `10.0.` followed by a patch number.

From the repository root:

```powershell
dotnet restore Solutions/Vellum.Cli.sln
dotnet build Solutions/Vellum.Cli.sln
dotnet test Solutions/Vellum.Cli.sln
```

To run the complete build (build, test, package) as the CI build does, run `./build.ps1`. The packages go to `_local-nuget-feed`.

### Package versions

The solution uses [NuGet Central Package Management](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management). Every package version is in one file: `Solutions/Directory.Packages.props`.

- To change a version, edit that file. Do not put a `Version` attribute on a `PackageReference` in a `.csproj` file. The restore fails with NU1008 if you do.
- After you change a version, run `dotnet restore Solutions/Vellum.Cli.sln --force-evaluate`. This rewrites `Solutions/Vellum.Cli/packages.lock.json`. Commit both files together. The CI build restores in locked mode, so it fails if the two files do not match.
- The `NuGet.config` file in the repository root allows only nuget.org as a package source. Packages from other sources are not restored.

### Installing a locally built tool

`NuGet.config` has package source mapping. Because of this, `dotnet tool install --add-source` fails when you run it from inside the repository ("The --add-source option cannot be combined with package source mapping"). Run the command from a folder outside the repository. Replace `<repo>` with the path to your clone and `<local version>` with the version in the package file name in `_local-nuget-feed`:

```powershell
Push-Location $env:TEMP
dotnet tool install vellum-cli --tool-path ./vellum-tool --add-source <repo>/_local-nuget-feed --version <local version>
./vellum-tool/vellum-cli --help
Pop-Location
```

## Licenses

[![GitHub license](https://img.shields.io/badge/License-Apache%202-blue.svg)](https://raw.githubusercontent.com/corvus-dotnet/vellum.cli/main/LICENSE)

vellum.cli is available under the Apache 2.0 open source license.

For any licensing questions, please email [&#108;&#105;&#99;&#101;&#110;&#115;&#105;&#110;&#103;&#64;&#101;&#110;&#100;&#106;&#105;&#110;&#46;&#99;&#111;&#109;](&#109;&#97;&#105;&#108;&#116;&#111;&#58;&#108;&#105;&#99;&#101;&#110;&#115;&#105;&#110;&#103;&#64;&#101;&#110;&#100;&#106;&#105;&#110;&#46;&#99;&#111;&#109;)

## Project Sponsor

This project is sponsored by [endjin](https://endjin.com), a UK based Microsoft Gold Partner for Cloud Platform, Data Platform, Data Analytics, DevOps, and a Power BI Partner. Endjin helps small teams achieve big things.

For more information about our products and services, or for commercial support of this project, please [contact us](https://endjin.com/contact-us). 

We produce two free weekly newsletters; [Azure Weekly](https://azureweekly.info) for all things about the Microsoft Azure Platform, and [Power BI Weekly](https://powerbiweekly.info).

Keep up with everything that's going on at endjin via our [blog](https://blogs.endjin.com/), follow us on [Twitter](https://twitter.com/endjin), or [LinkedIn](https://www.linkedin.com/company/1671851/).

Our other Open Source projects can be found on GitHub on our [endjin](https://github.com/endjin), [Corvus](https://github.com/corvus-dotnet), [Menes](https://github.com/menes-dotnet), [Marain](https://github.com/marain-dotnet), and [AIS.NET](https://github.com/ais-net) Orgs.

## Code of conduct

This project has adopted a code of conduct adapted from the [Contributor Covenant](http://contributor-covenant.org/) to clarify expected behavior in our community. This code of conduct has been [adopted by many other projects](http://contributor-covenant.org/adopters/). For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or contact [&#104;&#101;&#108;&#108;&#111;&#064;&#101;&#110;&#100;&#106;&#105;&#110;&#046;&#099;&#111;&#109;](&#109;&#097;&#105;&#108;&#116;&#111;:&#104;&#101;&#108;&#108;&#111;&#064;&#101;&#110;&#100;&#106;&#105;&#110;&#046;&#099;&#111;&#109;) with any additional questions or comments.

## IP Maturity Model (IMM)

The IMM is endjin's IP quality framework.

[![Shared Engineering Standards](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/74e29f9b-6dca-4161-8fdd-b468a1eb185d?nocache=true)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/74e29f9b-6dca-4161-8fdd-b468a1eb185d?cache=false)

[![Coding Standards](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/f6f6490f-9493-4dc3-a674-15584fa951d8?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/f6f6490f-9493-4dc3-a674-15584fa951d8?cache=false)

[![Executable Specifications](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/bb49fb94-6ab5-40c3-a6da-dfd2e9bc4b00?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/bb49fb94-6ab5-40c3-a6da-dfd2e9bc4b00?cache=false)

[![Code Coverage](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/0449cadc-0078-4094-b019-520d75cc6cbb?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/0449cadc-0078-4094-b019-520d75cc6cbb?cache=false)

[![Benchmarks](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/64ed80dc-d354-45a9-9a56-c32437306afa?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/64ed80dc-d354-45a9-9a56-c32437306afa?cache=false)

[![Reference Documentation](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/2a7fc206-d578-41b0-85f6-a28b6b0fec5f?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/2a7fc206-d578-41b0-85f6-a28b6b0fec5f?cache=false)

[![Design & Implementation Documentation](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/f026d5a2-ce1a-4e04-af15-5a35792b164b?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/f026d5a2-ce1a-4e04-af15-5a35792b164b?cache=false)

[![How-to Documentation](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/145f2e3d-bb05-4ced-989b-7fb218fc6705?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/145f2e3d-bb05-4ced-989b-7fb218fc6705?cache=false)

[![Date of Last IP Review](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/da4ed776-0365-4d8a-a297-c4e91a14d646?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/da4ed776-0365-4d8a-a297-c4e91a14d646?cache=false)

[![Framework Version](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/6c0402b3-f0e3-4bd7-83fe-04bb6dca7924?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/6c0402b3-f0e3-4bd7-83fe-04bb6dca7924?cache=false)

[![Associated Work Items](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/79b8ff50-7378-4f29-b07c-bcd80746bfd4?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/79b8ff50-7378-4f29-b07c-bcd80746bfd4?cache=false)

[![Source Code Availability](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/30e1b40b-b27d-4631-b38d-3172426593ca?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/30e1b40b-b27d-4631-b38d-3172426593ca?cache=false)

[![License](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/d96b5bdc-62c7-47b6-bcc4-de31127c08b7?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/d96b5bdc-62c7-47b6-bcc4-de31127c08b7?cache=false)

[![Production Use](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/87ee2c3e-b17a-4939-b969-2c9c034d05d7?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/87ee2c3e-b17a-4939-b969-2c9c034d05d7?cache=false)

[![Insights](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/71a02488-2dc9-4d25-94fa-8c2346169f8b?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/71a02488-2dc9-4d25-94fa-8c2346169f8b?cache=false)

[![Packaging](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/547fd9f5-9caf-449f-82d9-4fba9e7ce13a?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/547fd9f5-9caf-449f-82d9-4fba9e7ce13a?cache=false)

[![Deployment](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/edea4593-d2dd-485b-bc1b-aaaf18f098f9?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/edea4593-d2dd-485b-bc1b-aaaf18f098f9?cache=false)

[![OpenChain](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/66efac1a-662c-40cf-b4ec-8b34c29e9fd7?cache=false)](https://imm.endjin.com/api/imm/github/vellum-dotnet/vellum-cli/rule/66efac1a-662c-40cf-b4ec-8b34c29e9fd7?cache=false)

