namespace APSIM.Validation;

using CommandLine;

/// <summary>
/// Settings shared by the payload, input and WorkFlo file utilities.
/// This is not parsed from the command line; each verb has its own options class.
/// </summary>
public class Options
{
    /// <summary>A one use token from ava to use for Open API call</summary>
    [Option("token", Required = true, HelpText = "One-time token from Ava used for the open API call.")]
    public string Token { get; set; } = "";

    /// <summary>Gets or sets the pull request number for the workflow.</summary>
    [Option("pullRequest", Required = true, HelpText = "Pull request number for the workflow.")]
    public string PullRequest { get; set; } = "";

    /// <summary>Gets or sets the commit SHA to use for the workflow.</summary>
    [Option("commit", Required = true, HelpText = "Commit SHA to use for the workflow.")]
    public string Commit { get; set; } = "";

    /// <summary>Gets or sets the GitHub username of the pull request author.</summary>
    [Option("author", Required = true, HelpText = "GitHub username of the pull request author.")]
    public string Author { get; set; } = "";
}
