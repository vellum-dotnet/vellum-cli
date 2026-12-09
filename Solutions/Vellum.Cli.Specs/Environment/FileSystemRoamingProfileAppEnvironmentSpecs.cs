// <copyright file="FileSystemRoamingProfileAppEnvironmentSpecs.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

namespace Vellum.Cli.Specs.Environment;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Spectre.IO;

using Vellum.Cli.Abstractions.Environment;
using Vellum.Cli.Environment;
using Vellum.Cli.Infrastructure;
using Vellum.Cli.Plugins;

[TestFixture]
public class FileSystemRoamingProfileAppEnvironmentSpecs
{
    private string root = null!;

    [SetUp]
    public void SetUp()
    {
        this.root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vellum-cli-specs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.root);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(this.root))
        {
            Directory.Delete(this.root, recursive: true);
        }
    }

    [Test]
    public void ResolveOverridePathsResolvesRelativeEntriesAgainstTheBaseDirectory()
    {
        string work = System.IO.Path.Combine(this.root, "work");
        string value = "local-plugins" + System.IO.Path.PathSeparator + "  sub/other  ";

        List<DirectoryPath> paths = FileSystemRoamingProfileAppEnvironment.ResolveOverridePaths(value, work).ToList();

        Assert.That(
            paths.Select(p => p.FullPath),
            Is.EqualTo(new[]
            {
                new DirectoryPath(System.IO.Path.Combine(work, "local-plugins")).FullPath,
                new DirectoryPath(System.IO.Path.Combine(work, "sub", "other")).FullPath,
            }));
    }

    [Test]
    public void ResolveOverridePathsLeavesAbsoluteEntriesUnchanged()
    {
        string work = System.IO.Path.Combine(this.root, "work");
        string absoluteA = System.IO.Path.Combine(this.root, "a");
        string absoluteB = System.IO.Path.Combine(this.root, "b");
        string value = absoluteA + System.IO.Path.DirectorySeparatorChar
            + System.IO.Path.PathSeparator + System.IO.Path.PathSeparator
            + absoluteB;

        List<DirectoryPath> paths = FileSystemRoamingProfileAppEnvironment.ResolveOverridePaths(value, work).ToList();

        Assert.That(
            paths.Select(p => p.FullPath),
            Is.EqualTo(new[]
            {
                new DirectoryPath(absoluteA).FullPath,
                new DirectoryPath(absoluteB).FullPath,
            }));
    }

    [Test]
    public void ResolveOverridePathsStripsSurroundingQuotesFromAnAbsoluteEntry()
    {
        string work = System.IO.Path.Combine(this.root, "work");
        string withSpace = System.IO.Path.Combine(this.root, "My Plugins");

        List<DirectoryPath> paths = FileSystemRoamingProfileAppEnvironment.ResolveOverridePaths("\"" + withSpace + "\"", work).ToList();

        Assert.That(
            paths.Select(p => p.FullPath),
            Is.EqualTo(new[] { new DirectoryPath(withSpace).FullPath }));
    }

    [Test]
    public void ResolveOverridePathsStripsQuotesAfterTrimmingAndResolvesTheInnerTextAgainstTheBaseDirectory()
    {
        string work = System.IO.Path.Combine(this.root, "work");

        List<DirectoryPath> paths = FileSystemRoamingProfileAppEnvironment.ResolveOverridePaths("  \"rel\"  ", work).ToList();

        Assert.That(
            paths.Select(p => p.FullPath),
            Is.EqualTo(new[] { new DirectoryPath(System.IO.Path.Combine(work, "rel")).FullPath }));
    }

    [Test]
    public void ResolveOverridePathsSkipsAnEntryThatIsEmptyOnceItsQuotesAreRemoved()
    {
        string work = System.IO.Path.Combine(this.root, "work");
        string absolute = System.IO.Path.Combine(this.root, "a");
        string value = "\"\"" + System.IO.Path.PathSeparator + "\"  \"" + System.IO.Path.PathSeparator + absolute;

        List<DirectoryPath> paths = FileSystemRoamingProfileAppEnvironment.ResolveOverridePaths(value, work).ToList();

        Assert.That(
            paths.Select(p => p.FullPath),
            Is.EqualTo(new[] { new DirectoryPath(absolute).FullPath }));
    }

    [Test]
    public void ResolveOverridePathsLeavesALoneQuoteInPlace()
    {
        string work = System.IO.Path.Combine(this.root, "work");

        List<DirectoryPath> paths = FileSystemRoamingProfileAppEnvironment.ResolveOverridePaths("\"abc", work).ToList();

        Assert.That(paths, Has.Count.EqualTo(1));
        Assert.That(paths[0].FullPath, Does.Contain("\"abc"));
    }

    [Test]
    public void PluginPathsResolvesARelativeOverrideAgainstTheInjectedCurrentDirectory()
    {
        string work = System.IO.Path.Combine(this.root, "work");
        FileSystemRoamingProfileAppEnvironment environment = new(
            name => name == FileSystemRoamingProfileAppEnvironment.PluginPathsEnvironmentVariable ? "local-plugins" : null,
            () => work);

        List<DirectoryPath> paths = environment.PluginPaths.ToList();

        Assert.That(
            paths.Select(p => p.FullPath),
            Is.EqualTo(new[] { new DirectoryPath(System.IO.Path.Combine(work, "local-plugins")).FullPath }));
    }

    [Test]
    public void PluginPathsYieldsOnlyTheOverrideEntriesWhenTheOverrideIsSet()
    {
        string absolute = System.IO.Path.Combine(this.root, "My Plugins");
        List<string> requestedVariables = new();
        FileSystemRoamingProfileAppEnvironment environment = new(
            name =>
            {
                requestedVariables.Add(name);
                return "\"" + absolute + "\"";
            },
            () => System.IO.Path.Combine(this.root, "work"));

        List<DirectoryPath> paths = environment.PluginPaths.ToList();

        Assert.That(requestedVariables, Is.EqualTo(new[] { FileSystemRoamingProfileAppEnvironment.PluginPathsEnvironmentVariable }));
        Assert.That(
            paths.Select(p => p.FullPath),
            Is.EqualTo(new[] { new DirectoryPath(absolute).FullPath }),
            "neither installed nor debugger plugin directories should be added to the override");
    }

    [Test]
    public void ConfigureDependenciesResolvesTheAppEnvironmentThroughItsParameterlessConstructor()
    {
        ServiceCollection services = new();
        services.ConfigureDependencies();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<IAppEnvironment>(), Is.InstanceOf<FileSystemRoamingProfileAppEnvironment>());
        Assert.That(provider.GetRequiredService<IAppEnvironmentConfiguration>(), Is.InstanceOf<FileSystemRoamingProfileAppEnvironment>());
    }

    [Test]
    public void ConfigurePluginDependenciesResolvesTheAppEnvironmentThroughItsParameterlessConstructor()
    {
        ServiceCollection services = new();
        services.ConfigurePluginDependencies();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<IAppEnvironment>(), Is.InstanceOf<FileSystemRoamingProfileAppEnvironment>());
    }

    [Test]
    public void DiscoverSearchesARelativeOverrideResolvedFromTheBaseDirectory()
    {
        string work = System.IO.Path.Combine(this.root, "work");
        string localPlugins = System.IO.Path.Combine(work, "local-plugins");
        Directory.CreateDirectory(localPlugins);
        File.WriteAllText(System.IO.Path.Combine(localPlugins, "bogus-" + Guid.NewGuid().ToString("N") + ".dll"), "not an assembly");

        CommandPluginHost host = new();
        host.Discover(FileSystemRoamingProfileAppEnvironment.ResolveOverridePaths("local-plugins", work));

        Assert.That(host.Failures, Has.Count.EqualTo(1), "the bogus assembly in the resolved directory should have been found");
        Assert.That(
            System.IO.Path.GetDirectoryName(host.Failures[0].AssemblyPath),
            Is.EqualTo(System.IO.Path.GetFullPath(localPlugins)));
    }
}
