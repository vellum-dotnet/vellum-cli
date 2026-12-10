// <copyright file="PluginClearCommandSpecs.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

namespace Vellum.Cli.Specs.Plugins;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using NUnit.Framework;
using Spectre.IO;

using Vellum.Cli.Abstractions;
using Vellum.Cli.Abstractions.Environment;
using Vellum.Cli.Commands.Plugins;

[TestFixture]
public class PluginClearCommandSpecs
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
    public void ClearDeletesOnlyManagedPluginsAndNeverTouchesOverrideDirectories()
    {
        string managed = System.IO.Path.Combine(this.root, "managed", "plugins");
        string work = System.IO.Path.Combine(this.root, "work");
        string localPlugins = System.IO.Path.Combine(work, "local-plugins");

        WriteFile(System.IO.Path.Combine(managed, "PkgA", "1.0.0", "a.dll"));
        WriteFile(System.IO.Path.Combine(managed, "PkgB", "2.0.0", "b.dll"));
        WriteFile(System.IO.Path.Combine(localPlugins, "x.dll"));
        WriteFile(System.IO.Path.Combine(work, "unrelated.txt"));

        FakeAppEnvironment environment = new(managed);

        int result = new PluginClearCommand(environment).Execute(null!);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ReturnCodes.Ok));
            Assert.That(Directory.Exists(System.IO.Path.Combine(managed, "PkgA")), Is.False, "PkgA should be deleted");
            Assert.That(Directory.Exists(System.IO.Path.Combine(managed, "PkgB")), Is.False, "PkgB should be deleted");
            Assert.That(Directory.Exists(managed), Is.True, "the managed plugin root itself must remain");
            Assert.That(Directory.Exists(work), Is.True, "the override's parent must not be deleted");
            Assert.That(File.Exists(System.IO.Path.Combine(localPlugins, "x.dll")), Is.True, "the override directory must not be touched");
            Assert.That(File.Exists(System.IO.Path.Combine(work, "unrelated.txt")), Is.True, "siblings of the override must not be touched");
        });
    }

    [Test]
    public void ClearReturnsOkWhenManagedPluginRootDoesNotExist()
    {
        string missing = System.IO.Path.Combine(this.root, "does-not-exist");
        FakeAppEnvironment environment = new(missing);

        int result = 0;
        Assert.DoesNotThrow(() => result = new PluginClearCommand(environment).Execute(null!));
        Assert.That(result, Is.EqualTo(ReturnCodes.Ok));
    }

    private static void WriteFile(string path)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "content");
    }

    private sealed class FakeAppEnvironment(string pluginPath) : IAppEnvironment
    {
        public FilePath NuGetConfigFilePath => throw new NotSupportedException();

        public DirectoryPath TemplatesPath => throw new NotSupportedException();

        public DirectoryPath PluginPath => new(pluginPath);

        // Clear must never read the discovery paths (which can include override directories),
        // so any read fails the test.
        public IEnumerable<DirectoryPath> PluginPaths => throw new NotSupportedException("plugins clear must not read PluginPaths");

        public DirectoryPath AppPath => throw new NotSupportedException();

        public DirectoryPath ConfigurationPath => throw new NotSupportedException();

        public void Clean() => throw new NotSupportedException();

        public Task InitializeAsync() => throw new NotSupportedException();

        public bool IsInitialized() => throw new NotSupportedException();
    }
}
