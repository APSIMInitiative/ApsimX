using CommandLine;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using System.Threading.Tasks;
using System.Formats.Tar;
using System.IO;
using ZstdSharp;

namespace APSIM.Workflow;

/// <summary>
/// Main program class for the APSIM.Workflow application.
/// </summary>
public class Program
{
    /// <summary>Exit code for the application.</summary>
    private static int exitCode = 0;

    /// <summary>List of APSIM file paths to be processed.</summary>
    public static List<string> apsimFilePaths = new();

    private static ILogger<Program> logger;

    /// <summary> Main entry point for APSIM.WorkFlow</summary>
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
        RunWorkflow(options).GetAwaiter().GetResult();
    }

    private static async Task RunWorkflow(Options options)
    {
        // Tell Ava to start pool
        string id = await AvaUtilities.Open(options.PullRequestNumber, options.CommitSHA, options.GitHubAuthorID);

        // Package file
        string packagePath = PackageFiles();

        // Send package to Azure
        AzureUtilities.UploadPackage("connectiongstring", packagePath);

        // Get list of files to run
        List<string> jobs = new List<string>();

        ValidationLocationUtility.GetValidationFilePaths();

        // Tell POStats a job is starting
        int count = jobs.Count;
        string url= $"https://postats2.apsim.info/api/open?pullrequestnumber=${options.PullRequestNumber}&commitid=${options.CommitSHA}&count=${count}&author=${options.GitHubAuthorID}&pool=pool";
        await WebUtilities.GetAsync(url);
        
        // Send list of jobs to run to Ava
        await AvaUtilities.Start(id, jobs);
    }

    private static string PackageFiles()
    {
        string applications="APSIM.Workflow/applications/";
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
