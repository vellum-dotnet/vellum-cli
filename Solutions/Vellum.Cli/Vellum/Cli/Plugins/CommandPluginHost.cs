// <copyright file="CommandPluginHost.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using McMaster.NETCore.Plugins;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using Spectre.IO;
using Vellum.Cli.Abstractions.Commands;

namespace Vellum.Cli.Plugins;

public class CommandPluginHost : ICommandPluginHost
{
    public List<ICommandPlugin> Discover(IEnumerable<DirectoryPath> pluginPaths)
    {
        List<FileInfo> files = [];
        Matcher matcher = new();
        matcher.AddInclude("*.dll");

        List<string> missing = [];
        this.MissingDirectories = missing;

        foreach (DirectoryPath directoryPath in pluginPaths)
        {
            // A relative path resolves against the current directory.
            string fullPath = System.IO.Path.GetFullPath(directoryPath.FullPath);

            if (!Directory.Exists(fullPath))
            {
                // Matching would silently find nothing; record it so the user can be told.
                missing.Add(fullPath);
                continue;
            }

            PatternMatchingResult matches = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo(fullPath)));

            foreach (FilePatternMatch file in matches.Files)
            {
                files.Add(new FileInfo(System.IO.Path.Join(fullPath, file.Path)));
            }
        }

        List<ICommandPlugin> plugins = [];
        List<PluginLoadFailure> failures = [];

        // Assigned up front so that failures collected before an unexpected exception are still reported.
        this.Failures = failures;

        foreach (FileInfo file in files.DistinctBy(x => x.Name))
        {
            // Created outside the try: if this throws there is no loader for the finally to dispose.
            PluginLoader loader = PluginLoader.CreateFromAssemblyFile(
                file.FullName,
                isUnloadable: true,
                sharedTypes: [typeof(ICommandPlugin)],
                config => config.EnableHotReload = true);

            bool keepLoader = false;

            try
            {
                Type[] types;

                try
                {
                    types = loader.LoadDefaultAssembly().GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    // Keep whatever types did load, and record why the rest did not,
                    // rather than abandoning every plugin because of one bad assembly.
                    types = exception.Types.Where(t => t != null).ToArray()!;
                    failures.Add(new PluginLoadFailure(file.FullName, exception.LoaderExceptions.Where(e => e != null).Select(e => e!.Message).Distinct().ToList()));
                }
                catch (Exception exception) when (exception is BadImageFormatException or FileLoadException or FileNotFoundException)
                {
                    // The finally block below disposes the loader.
                    failures.Add(new PluginLoadFailure(file.FullName, [exception.Message]));
                    continue;
                }

                int pluginCountBefore = plugins.Count;

                foreach (Type pluginType in types.Where(IsPluginType))
                {
                    // This assumes the implementation of IPlugin has a parameterless constructor
                    if (Activator.CreateInstance(pluginType) is ICommandPlugin plugin)
                    {
                        plugins.Add(plugin);
                    }
                }

                // Disposing a loader unloads its AssemblyLoadContext. A plugin's dependencies
                // (e.g. Newtonsoft.Json for CloudinaryDotNet) are loaded lazily when its
                // commands run, so the loader must stay alive for as long as the plugin is used.
                keepLoader = plugins.Count > pluginCountBefore;
            }
            finally
            {
                // Runs on every path (continue, no plugins, or an exception escaping Discover),
                // so only loaders whose plugins are returned to the caller stay alive.
                if (!keepLoader)
                {
                    loader.Dispose();
                }
            }
        }

        return plugins;
    }

    public IReadOnlyList<PluginLoadFailure> Failures { get; private set; } = [];

    public IReadOnlyList<string> MissingDirectories { get; private set; } = [];

    private static bool IsPluginType(Type t) => typeof(ICommandPlugin).IsAssignableFrom(t) && !t.IsAbstract;
}

public record PluginLoadFailure(string AssemblyPath, IReadOnlyList<string> Errors);