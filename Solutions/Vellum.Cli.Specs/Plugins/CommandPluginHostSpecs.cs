// <copyright file="CommandPluginHostSpecs.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

namespace Vellum.Cli.Specs.Plugins;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Loader;

using McMaster.NETCore.Plugins;
using NUnit.Framework;
using Spectre.IO;

using Vellum.Cli.Abstractions.Commands;
using Vellum.Cli.Plugins;

[TestFixture]
public class CommandPluginHostSpecs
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
    public void DiscoverReportsAnAssemblyThatFailsToLoadWithoutThrowing()
    {
        string bad = System.IO.Path.Combine(this.root, "bad");
        Directory.CreateDirectory(bad);
        File.WriteAllText(System.IO.Path.Combine(bad, "bogus.dll"), "not an assembly");

        CommandPluginHost host = new();
        List<ICommandPlugin> plugins = null!;

        Assert.DoesNotThrow(() => plugins = host.Discover([new DirectoryPath(bad)]));

        Assert.Multiple(() =>
        {
            Assert.That(plugins, Is.Empty);
            Assert.That(host.Failures, Has.Count.EqualTo(1));
            Assert.That(host.Failures[0].AssemblyPath, Does.EndWith("bogus.dll"));
            Assert.That(host.Failures[0].Errors, Is.Not.Empty);
        });
    }

    [Test]
    public void DiscoverDisposesTheLoaderOfAnAssemblyThatFailsToLoad()
    {
        // A unique file name gives the loader's AssemblyLoadContext a unique name, so this test
        // only looks at contexts its own Discover call created, whatever else runs in the process.
        string name = "bogus-" + Guid.NewGuid().ToString("N");
        string bad = System.IO.Path.Combine(this.root, "bad");
        Directory.CreateDirectory(bad);
        string badFile = System.IO.Path.Combine(bad, name + ".dll");
        File.WriteAllText(badFile, "not an assembly");

        CommandPluginHost host = new();
        List<ICommandPlugin> plugins = host.Discover([new DirectoryPath(bad)]);

        Assert.Multiple(() =>
        {
            Assert.That(plugins, Is.Empty);
            Assert.That(host.Failures, Has.Count.EqualTo(1));
            Assert.That(LiveContextsNamed(name), Is.Empty, "the loader for an assembly that failed to load must be disposed");
        });

        AssertContextNameIdentifiesLoader(badFile, name);
    }

    [Test]
    public void DiscoverDisposesTheLoaderOfAnAssemblyThatLoadsButHasNoPlugins()
    {
        string name = "noplugins-" + Guid.NewGuid().ToString("N");
        string dir = System.IO.Path.Combine(this.root, "noplugins");
        Directory.CreateDirectory(dir);

        // Any managed assembly with no ICommandPlugin implementations will do.
        string file = System.IO.Path.Combine(dir, name + ".dll");
        File.Copy(typeof(DirectoryPath).Assembly.Location, file);

        CommandPluginHost host = new();
        List<ICommandPlugin> plugins = host.Discover([new DirectoryPath(dir)]);

        Assert.Multiple(() =>
        {
            Assert.That(plugins, Is.Empty);
            Assert.That(host.Failures, Is.Empty);
            Assert.That(LiveContextsNamed(name), Is.Empty, "the loader for an assembly with no plugins must be disposed");
        });

        AssertContextNameIdentifiesLoader(file, name);
    }

    [Test]
    public void DiscoverSkipsAMissingDirectoryAndCarriesOn()
    {
        string missing = System.IO.Path.Combine(this.root, "missing");
        string bad = System.IO.Path.Combine(this.root, "bad");
        Directory.CreateDirectory(bad);
        File.WriteAllText(System.IO.Path.Combine(bad, "bogus.dll"), "not an assembly");

        CommandPluginHost host = new();

        Assert.DoesNotThrow(() => host.Discover([new DirectoryPath(missing), new DirectoryPath(bad)]));

        Assert.Multiple(() =>
        {
            Assert.That(host.Failures, Has.Count.EqualTo(1), "discovery should continue past the missing directory");
            Assert.That(host.Failures[0].AssemblyPath, Does.EndWith("bogus.dll"));
            Assert.That(host.MissingDirectories, Is.EqualTo(new[] { System.IO.Path.GetFullPath(missing) }));
        });
    }

    private static List<AssemblyLoadContext> LiveContextsNamed(string name) =>
        AssemblyLoadContext.All.Where(c => string.Equals(c.Name, name, StringComparison.Ordinal)).ToList();

    /// <summary>
    /// Guards the observation the disposal tests rely on: a live loader for the file shows up in
    /// <see cref="AssemblyLoadContext.All"/> under the file's name, and goes away when disposed.
    /// Without this, a change in how the loader names its context would let those tests pass vacuously.
    /// </summary>
    private static void AssertContextNameIdentifiesLoader(string file, string name)
    {
        PluginLoader loader = PluginLoader.CreateFromAssemblyFile(
            file,
            isUnloadable: true,
            sharedTypes: [typeof(ICommandPlugin)],
            config => config.EnableHotReload = true);

        try
        {
            Assert.That(LiveContextsNamed(name), Has.Count.EqualTo(1), "a live loader should be visible by its file name");
        }
        finally
        {
            loader.Dispose();
        }

        Assert.That(LiveContextsNamed(name), Is.Empty, "a disposed loader should no longer be visible");
    }
}
