// <copyright file="FileSystemRoamingProfileAppEnvironment.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Spectre.Console;
using Spectre.IO;

using Vellum.Cli.Abstractions.Environment;
using Vellum.Cli.Abstractions.Extensions;

namespace Vellum.Cli.Environment;

public class FileSystemRoamingProfileAppEnvironment : IAppEnvironment
{
    public const string AppName = "vellum-cli";
    public const string AppOrgName = "endjin";
    public const string ConfigurationDirectorName = "configuration";
    public const string PluginsDirectoryName = "plugins";
    public const string PluginPathsEnvironmentVariable = "VELLUM_CLI_PLUGIN_PATHS";
    public const string TemplatesDirectoryName = "templates";
    public const string NuGetFileName = "NuGet.Config";

    public const string DefaultNuGetConfig = """
                                             <?xml version="1.0" encoding="utf-8"?>
                                             <configuration>
                                                 <packageSources>
                                                     <add key="NuGet official package source" value="https://api.nuget.org/v3/index.json" />
                                                 </packageSources>
                                             </configuration>
                                             """;

    private readonly Func<string, string?> getEnvironmentVariable;
    private readonly Func<string> getCurrentDirectory;

    public FileSystemRoamingProfileAppEnvironment()
        : this(System.Environment.GetEnvironmentVariable, Directory.GetCurrentDirectory)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemRoamingProfileAppEnvironment"/> class
    /// that reads environment variables and the current directory through the given functions,
    /// so specs can supply them without changing process-wide state.
    /// </summary>
    /// <param name="getEnvironmentVariable">Returns the value of the named environment variable, or <see langword="null"/>.</param>
    /// <param name="getCurrentDirectory">Returns the directory that relative <see cref="PluginPathsEnvironmentVariable"/> entries are resolved against.</param>
    public FileSystemRoamingProfileAppEnvironment(Func<string, string?> getEnvironmentVariable, Func<string> getCurrentDirectory)
    {
        this.getEnvironmentVariable = getEnvironmentVariable ?? throw new ArgumentNullException(nameof(getEnvironmentVariable));
        this.getCurrentDirectory = getCurrentDirectory ?? throw new ArgumentNullException(nameof(getCurrentDirectory));
    }

    public DirectoryPath AppPath
    {
        get
        {
            return System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), AppOrgName, AppName);
        }
    }

    public DirectoryPath TemplatesPath
    {
        get
        {
            return System.IO.Path.Combine(this.AppPath.ToString()!, TemplatesDirectoryName);
        }
    }

    public DirectoryPath PluginPath
    {
        get
        {
            return System.IO.Path.Combine(this.AppPath.ToString()!, PluginsDirectoryName);
        }
    }

    public IEnumerable<DirectoryPath> PluginPaths
    {
        get
        {
            // Lets a locally built plugin be loaded without a debugger attached, e.g.
            // VELLUM_CLI_PLUGIN_PATHS=D:\vellum-cli\Solutions\Vellum.Cli.Cloudinary\bin\Debug\net10.0
            // Separate several paths with the platform path separator (';' on Windows).
            // Relative entries are resolved against the current directory, and surrounding
            // double quotes are removed from each entry.
            string? overridePaths = this.getEnvironmentVariable(PluginPathsEnvironmentVariable);

            if (!string.IsNullOrWhiteSpace(overridePaths))
            {
                foreach (DirectoryPath dir in ResolveOverridePaths(overridePaths, this.getCurrentDirectory()))
                {
                    yield return dir;
                }

                yield break;
            }

            if (Debugger.IsAttached)
            {
                string? directory = AppContext.BaseDirectory;

                while (!Directory.Exists(System.IO.Path.Combine(directory!, ".git")))
                {
                    directory = Directory.GetParent(directory!)?.FullName;
                }

                IEnumerable<string> dirs = Directory.EnumerateDirectories(directory!, "*.*", SearchOption.AllDirectories);

                dirs = dirs.Where(f => !Directory.EnumerateDirectories(f, "*.*", SearchOption.TopDirectoryOnly).Any() && f.EndsWith(@"bin\Debug\net10.0"));

                foreach (string dir in dirs)
                {
                    yield return dir;
                }
            }
            else
            {
                foreach (DirectoryPath path in this.PluginPath.ChildrenDirectoriesPath())
                {
                    IEnumerable<DirectoryPath> leafPaths = Directory
                        .EnumerateDirectories(path.ToString(), "*.*", SearchOption.AllDirectories)
                        .Where(f => !Directory.EnumerateDirectories(f, "*.*", SearchOption.TopDirectoryOnly).Any())
                        .Select(x => new DirectoryPath(x));

                    foreach (DirectoryPath leafPath in leafPaths)
                    {
                        yield return leafPath;
                    }
                }
            }
        }
    }

    public DirectoryPath ConfigurationPath
    {
        get { return System.IO.Path.Combine(this.AppPath.ToString()!, ConfigurationDirectorName); }
    }

    public FilePath NuGetConfigFilePath
    {
        get { return System.IO.Path.Combine(this.ConfigurationPath.ToString()!, NuGetFileName); }
    }

    /// <summary>
    /// Splits a <see cref="PluginPathsEnvironmentVariable"/> value into directories, resolving
    /// relative entries against <paramref name="baseDirectory"/>.
    /// </summary>
    /// <remarks>
    /// Each entry is trimmed. If it then starts and ends with a double quote, as Windows <c>cmd</c>
    /// keeps them in <c>set VELLUM_CLI_PLUGIN_PATHS="C:\My Plugins"</c>, the quotes are removed and the
    /// text between them is used unchanged. Entries that are empty after this are skipped. A lone or
    /// unmatched quote is left in place. The value is split before quotes are removed, so a quoted
    /// entry can't contain the separator.
    /// </remarks>
    /// <param name="value">The entries, separated by <see cref="System.IO.Path.PathSeparator"/>.</param>
    /// <param name="baseDirectory">A fully qualified directory that relative entries are resolved against.</param>
    /// <returns>The absolute directory for each non-empty entry.</returns>
    public static IEnumerable<DirectoryPath> ResolveOverridePaths(string value, string baseDirectory)
    {
        return value
            .Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(StripSurroundingQuotes)
            .Where(entry => !string.IsNullOrWhiteSpace(entry))
            .Select(entry => new DirectoryPath(System.IO.Path.GetFullPath(entry, baseDirectory)))
            .ToList();
    }

    public void Clean()
    {
        Directory.Delete(this.AppPath.ToString()!, recursive: true);
    }

    public async Task InitializeAsync()
    {
        if (!Directory.Exists(this.AppPath.ToString()))
        {
            AnsiConsole.MarkupLine($"Creating {this.AppPath}");
            Directory.CreateDirectory(this.AppPath.ToString()!);
        }

        if (!Directory.Exists(this.ConfigurationPath.ToString()))
        {
            AnsiConsole.MarkupLine($"Creating {this.ConfigurationPath}");
            Directory.CreateDirectory(this.ConfigurationPath.ToString()!);
        }

        await using (StreamWriter writer = File.CreateText(this.NuGetConfigFilePath.ToString()!))
        {
            AnsiConsole.MarkupLine($"Creating {this.NuGetConfigFilePath}");
            await writer.WriteAsync(DefaultNuGetConfig).ConfigureAwait(false);
        }

        if (!Directory.Exists(this.PluginPath.ToString()))
        {
            AnsiConsole.MarkupLine($"Creating {this.PluginPath}");
            Directory.CreateDirectory(this.PluginPath.ToString()!);
        }

        if (!Directory.Exists(this.TemplatesPath.ToString()))
        {
            AnsiConsole.MarkupLine($"Creating {this.TemplatesPath}");
            Directory.CreateDirectory(this.TemplatesPath.ToString()!);
        }
    }

    public bool IsInitialized()
    {
        return Directory.Exists(this.AppPath.ToString()) &&
               Directory.Exists(this.TemplatesPath.ToString()) &&
               Directory.Exists(this.ConfigurationPath.ToString()) &&
               Directory.Exists(this.TemplatesPath.ToString()) &&
               Directory.Exists(this.PluginPath.ToString());
    }

    private static string StripSurroundingQuotes(string entry)
    {
        return entry.Length >= 2 && entry[0] == '"' && entry[^1] == '"'
            ? entry[1..^1]
            : entry;
    }
}