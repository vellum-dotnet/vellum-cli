// <copyright file="PluginClearCommand.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

using System.IO;

using Spectre.Console;
using Spectre.Console.Cli;

using Vellum.Cli.Abstractions;
using Vellum.Cli.Abstractions.Environment;
using Vellum.Cli.Environment;

namespace Vellum.Cli.Commands.Plugins;

public class PluginClearCommand(IAppEnvironment appEnvironment) : Command
{
    public override int Execute(CommandContext context)
    {
        // Only clear the managed plugin store (where install writes). PluginPaths is for
        // discovery and can point anywhere (VELLUM_CLI_PLUGIN_PATHS, or repo build output
        // when a debugger is attached), so it must never drive a recursive delete.
        DirectoryInfo pluginRoot = new(appEnvironment.PluginPath.FullPath);

        if (pluginRoot.Exists)
        {
            // GetDirectories returns an array, so nothing is deleted while enumerating.
            foreach (DirectoryInfo plugin in pluginRoot.GetDirectories())
            {
                AnsiConsole.MarkupLineInterpolated($"❌ DELETED: [red]{plugin.FullName}[/]");
                plugin.Delete(recursive: true);
            }
        }

        if (!string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable(FileSystemRoamingProfileAppEnvironment.PluginPathsEnvironmentVariable)))
        {
            AnsiConsole.MarkupLineInterpolated($"[grey]{FileSystemRoamingProfileAppEnvironment.PluginPathsEnvironmentVariable} is set: those directories were not touched and are still loaded.[/]");
        }

        return ReturnCodes.Ok;
    }
}
