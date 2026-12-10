// <copyright file="PluginLoadFailure.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

using System.Collections.Generic;

namespace Vellum.Cli.Plugins;

public record PluginLoadFailure(string AssemblyPath, IReadOnlyList<string> Errors);