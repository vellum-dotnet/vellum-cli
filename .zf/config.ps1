<#
This build process uses the 'ZeroFailed.Build.DotNet' extension to build, package and publish
the Vellum CLI and its plugins.
#>

$zerofailedExtensions = @(
    # References the extension from its GitHub repository. The commit that is used is recorded in
    # '.zf/extensions.lock.json'. To move to a newer commit, delete '.zf/extensions/' and run the build locally.
    @{
        Name = "ZeroFailed.Build.DotNet"
        GitRepository = "https://github.com/zerofailed/ZeroFailed.Build.DotNet"
        MinimumVersion = "2.5.1"
    }
    @{
        Name = "ZeroFailed.Build.GitHub"
        GitRepository = "https://github.com/zerofailed/ZeroFailed.Build.GitHub"
        MinimumVersion = "1.0.3"
    }
)

# Load the tasks and process
. ZeroFailed.tasks -ZfPath $here/.zf

#
# Build process control options
#
$SkipInit = $false
$SkipVersion = $false
$SkipBuild = $false
$CleanBuild = $Clean
$SkipTest = $false
$SkipTestReport = $false
$SkipAnalysis = $false
$SkipPackage = $false

#
# Build process configuration
#
$SolutionToBuild = (Resolve-Path (Join-Path $here "./Solutions/Vellum.Cli.sln")).Path
# The plugins are published, then packaged with their .nuspec files, which pick up the published files
# from '_packages/<project name>/'
$ProjectsToPublish = @(
    "Solutions/Vellum.Cli.Cloudinary/Vellum.Cli.Cloudinary.csproj"
    "Solutions/Vellum.Cli.Tinify/Vellum.Cli.Tinify.csproj"
)
$NuSpecFilesToPackage = @(
    "Solutions/Vellum.Cli.Cloudinary/Vellum.Cli.Cloudinary.nuspec"
    "Solutions/Vellum.Cli.Tinify/Vellum.Cli.Tinify.nuspec"
)
# Coverlet also instruments referenced packages that ship PDBs (e.g. Spectre.Console, GitHubActionsTestLogger),
# whose source paths do not exist locally and cause ReportGenerator warnings, so only report on our own assemblies.
$IncludeAssembliesInCodeCoverage = @(
    "vellum-cli"
    "Vellum.Cli*"
)

#
# GitHub release configuration ('ZeroFailed.Build.GitHub')
#
# The release is created in the Publish stage, which only runs for 'FullBuildAndPublish'. '$CreateGitHubRelease'
# is not set here, so that CI can turn the release off with the 'ZF_GITHUB_SKIP_CREATE_RELEASE' environment variable.
$PublishNuGetPackagesAsGitHubReleaseArtefacts = $true

# Synopsis: Build, Test and Package
task . FullBuild

#
# Build Process Extensibility Points - uncomment and implement as required
#

# task RunFirst {}
# task PreInit {}
# task PostInit {}
# task PreVersion {}
# task PostVersion {}
# task PreBuild {}
# task PostBuild {}
# task PreTest {}
# task PostTest {}
# task PreTestReport {}
# task PostTestReport {}
# task PreAnalysis {}
# task PostAnalysis {}
# task PrePackage {}
# task PostPackage {}
# task PrePublish {}
# task PostPublish {}
# task RunLast {}
