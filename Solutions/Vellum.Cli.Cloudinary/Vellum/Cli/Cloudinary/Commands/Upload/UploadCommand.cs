// <copyright file="UploadCommand.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;

using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

using Spectre.Console;
using Spectre.Console.Cli;

using Vellum.Cli.Abstractions;
using Vellum.Cli.Cloudinary.Environment;
using Vellum.Cli.Cloudinary.Settings;

namespace Vellum.Cli.Cloudinary.Commands.Upload;

public class UploadCommand : AsyncCommand<UploadCommand.UploadCommandSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, UploadCommandSettings settings)
    {
        if (settings.File == null)
        {
            AnsiConsole.MarkupLine("[red]Error:[/] no file given. Use --file-path to name the file to upload.");
            return ReturnCodes.Error;
        }

        if (!settings.File.Exists)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] file not found: {Markup.Escape(settings.File.FullName)}");
            return ReturnCodes.Error;
        }

        FileSystemRoamingProfileAppEnvironment appEnvironment = new();
        CloudinarySettingsManager settingsManager = new(appEnvironment);
        string settingsPath = Path.Combine(appEnvironment.ConfigurationPath.ToString(), $"{nameof(CloudinarySettings)}.json");

        Verbose(settings, $"Settings file: {settingsPath}");

        CloudinarySettings? cloudinarySettings;

        try
        {
            cloudinarySettings = settingsManager.LoadSettings(nameof(CloudinarySettings));
        }
        catch (Exception exception)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] could not read Cloudinary settings from {Markup.Escape(settingsPath)}: {Markup.Escape(exception.Message)}");
            return ReturnCodes.Error;
        }

        if (cloudinarySettings == null)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] no Cloudinary settings found at {Markup.Escape(settingsPath)}. Run 'vellum-cli cloudinary settings update' first.");
            return ReturnCodes.Error;
        }

        if (string.IsNullOrWhiteSpace(cloudinarySettings.Cloud) ||
            string.IsNullOrWhiteSpace(cloudinarySettings.Key) ||
            string.IsNullOrWhiteSpace(cloudinarySettings.Secret))
        {
            AnsiConsole.MarkupLine(
                $"[red]Error:[/] Cloudinary settings are incomplete " +
                $"(Cloud: {Describe(cloudinarySettings.Cloud)}, Key: {Describe(cloudinarySettings.Key)}, Secret: {Describe(cloudinarySettings.Secret)}). " +
                "Run 'vellum-cli cloudinary settings update' to fix them.");
            return ReturnCodes.Error;
        }

        Verbose(settings, $"Cloud name: {cloudinarySettings.Cloud}");
        Verbose(settings, $"API key: {Mask(cloudinarySettings.Key)}");
        Verbose(settings, $"API secret: {Mask(cloudinarySettings.Secret)}");

        CloudinaryDotNet.Cloudinary cloudinary = new(new Account(cloudinarySettings.Cloud, cloudinarySettings.Key, cloudinarySettings.Secret));

        string cdnPath = settings.CdnPath ?? $"assets/images/blog/{DateTime.Now.Year}/{DateTime.Now.Month:00}/{Path.GetFileNameWithoutExtension(settings.File.Name.ToLowerInvariant())}";

        Verbose(settings, $"Source file: {settings.File.FullName} ({settings.File.Length:N0} bytes)");
        Verbose(settings, $"Public ID: {cdnPath}");
        Verbose(settings, $"CloudinaryDotNet version: {typeof(CloudinaryDotNet.Cloudinary).Assembly.GetName().Version}");

        ImageUploadParams fileToUpload = new()
        {
            File = new FileDescription(settings.File.FullName),
            PublicId = cdnPath,
            UniqueFilename = false,
            UseFilename = false,
        };

        ImageUploadResult uploadResult;

        try
        {
            uploadResult = await cloudinary.UploadAsync(fileToUpload).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            AnsiConsole.MarkupLine("[red]Error:[/] the upload request failed.");

            if (settings.Verbose)
            {
                AnsiConsole.WriteException(exception);
            }
            else
            {
                AnsiConsole.WriteLine(exception.Message);
            }

            return ReturnCodes.Error;
        }

        Verbose(settings, $"HTTP status: {(int)uploadResult.StatusCode} {uploadResult.StatusCode}");

        if (settings.Verbose && uploadResult.JsonObj != null)
        {
            AnsiConsole.MarkupLine("[grey]Raw response:[/]");
            AnsiConsole.WriteLine(uploadResult.JsonObj.ToString());
        }

        // CloudinaryDotNet does not throw when the API rejects a request: it returns a
        // result with Error set and no PublicId. Check for that explicitly.
        if (uploadResult.Error != null || string.IsNullOrEmpty(uploadResult.PublicId))
        {
            string message = uploadResult.Error?.Message ?? "the response did not contain a public ID.";
            AnsiConsole.MarkupLine($"[red]Error:[/] Cloudinary rejected the upload (HTTP {(int)uploadResult.StatusCode} {uploadResult.StatusCode}): {Markup.Escape(message)}");

            if (!settings.Verbose)
            {
                AnsiConsole.WriteLine("Run again with --verbose to see the full response.");
            }

            return ReturnCodes.Error;
        }

        AnsiConsole.WriteLine("Image uploaded.");
        Verbose(settings, $"Secure URL: {uploadResult.SecureUrl}");
        AnsiConsole.WriteLine($"Here's the path of the asset you uploaded: /{uploadResult.PublicId}{Path.GetExtension(settings.File.Name)}");

        return ReturnCodes.Ok;
    }

    private static void Verbose(UploadCommandSettings settings, string message)
    {
        if (settings.Verbose)
        {
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(message)}[/]");
        }
    }

    private static string Describe(string? value) => string.IsNullOrWhiteSpace(value) ? "missing" : "set";

    private static string Mask(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "<missing>";
        }

        return value.Length <= 4
            ? new string('*', value.Length)
            : $"{value[..2]}{new string('*', value.Length - 4)}{value[^2..]} (length {value.Length})";
    }

    public class UploadCommandSettings : CommandSettings
    {
        [CommandOption("--file-path|-f")]
        [Description("Which file should be uploaded to Cloudinary?")]
        public FileInfo? File { get; set; }

        [CommandOption("--cdn-path|-c")]
        [Description("Destination path on the CDN, i.e. assets/images/blog/ or /assets/images/news")]
        public string? CdnPath { get; set; }

        [CommandOption("--verbose|-v")]
        [Description("Show diagnostic detail: settings used (secrets masked), request details and the raw Cloudinary response.")]
        public bool Verbose { get; set; }
    }
}
