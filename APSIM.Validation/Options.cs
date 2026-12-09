namespace APSIM.Validation;

/// <summary>
/// Settings shared by the payload, input and WorkFlo file utilities.
/// This is not parsed from the command line; each verb has its own options class.
/// </summary>
public class Options
{
    /// <summary>Gets or sets the pull request number for the workflow.</summary>
    public string PullRequest { get; set; } = "";

    /// <summary>Gets or sets the commit SHA to use for the workflow.</summary>
    public string Commit { get; set; } = "";

    /// <summary>Gets or sets the GitHub username of the pull request author.</summary>
    public string Author { get; set; } = "";
}
