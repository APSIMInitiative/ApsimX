using CommandLine;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using System.Threading.Tasks;
using System.Formats.Tar;
using System.IO;
using ZstdSharp;
using System.Linq;
using System;

namespace APSIM.Validation;

/// <summary>
/// Main program class for the APSIM.Validation application.
/// </summary>
public class Program
{
    /// <summary>Exit code for the application.</summary>
    private static int exitCode = 0;

    /// <summary>List of APSIM file paths to be processed.</summary>
    public static List<string> apsimFilePaths = new();

    private static ILogger<Program> logger;

    /// <summary> Main entry point for APSIM.Validation</summary>
    /// <param name="args">command line arguments</param>
    public static int Main(string[] args)
    {
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole(options =>
            {
                options.FormatterName = MinimalConsoleFormatter.FormatterName;
            });
            builder.AddConsoleFormatter<MinimalConsoleFormatter, ConsoleFormatterOptions>();
        });
        logger = loggerFactory.CreateLogger<Program>();

        Parser.Default.ParseArguments<Options>(args)
                              .WithParsed(RunWorkflowWrapper)
                              .WithNotParsed(HandleParseError);

        return exitCode;
    }

    /// <summary>
    /// Synchronous adapter for CommandLineParser's parsed callback.
    /// </summary>
    /// <param name="options">Parsed command line options.</param>
    private static void RunWorkflowWrapper(Options options)
    {
        try
        {
            RunWorkflow(options).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            logger.LogInformation(exception.Message);
        }
    }

    private static async Task RunWorkflow(Options options)
    {
        // Tell Ava to start pool
        Utilities.Ava.OpenResponse openResponse = await Utilities.Ava.Open(options.Token, options.PullRequest, options.Commit, options.Author);

        // Package file
        string packagePath = PackageFiles();

        // Send package to Azure
        Utilities.Azure.UploadPackage(openResponse.connection, packagePath);

        // Get list of files to run
        IEnumerable<string> tasks = GetListOfTasks();

        // Tell POStats a job is starting
        int count = tasks.Count();
        string url= $"https://postats2.apsim.info/api/open?pullrequestnumber=${options.PullRequest}&commitid=${options.Commit}&count=${count}&author=${options.Author}&pool=pool";
        await Utilities.Web.GetAsync(url);
        
        // Send list of jobs to run to Ava
        await Utilities.Ava.Start(openResponse.oneUseToken, openResponse.id, tasks);
    }

    private static string PackageFiles()
    {
        string applications="APSIM.Validation/Applications/";
        string examples="ApsimX/Examples/";
        string prototypes="ApsimX/Prototypes/";
        string tests="ApsimX/Tests/";
        string bin="ApsimX/bin/Release/net10.0/";

        string outputPath = "upload.tar.zst";
        string[] directoriesToArchive = { applications, examples, prototypes, tests, bin };

        using FileStream fileStream = File.Create(outputPath);
        using CompressionStream zstdStream = new(fileStream);
        using TarWriter tarWriter = new(zstdStream);

        foreach (string dir in directoriesToArchive)
        {
            string rootFolderName = Path.GetFileName(Path.TrimEndingDirectorySeparator(dir));

            foreach (string filePath in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(dir, filePath);
                string entryName = Path.Combine(rootFolderName, relativePath).Replace('\\', '/');
                tarWriter.WriteEntry(filePath, entryName);
            }
        }

        return outputPath;
    }

    private static IEnumerable<string> GetListOfTasks()
    {
        List<string> jobs = Utilities.FileLocations.GetValidationFilePaths().ToList();

        //Insert code here later to break list of paths into smaller jobs

        return jobs;
    }

    /// <summary>
    /// Handles parser errors to ensure that a non-zero exit code
    /// is returned when parse errors are encountered.
    /// </summary>
    /// <param name="errors">Parse errors</param>
    private static void HandleParseError(IEnumerable<Error> errors)
    {
        foreach (var error in errors)
        {
            if (error is not VersionRequestedError && error is not HelpRequestedError && error is not HelpVerbRequestedError)
            {
                logger.LogError("Console error output: " + error.ToString());
                logger.LogError("Trace error output: " + error.ToString());
            }
        }

        // A missing required option must fail the job rather than silently succeed.
        if (!(errors.IsHelp() || errors.IsVersion()))
            exitCode = 1;
    }
}
