using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace APSIM.Validation.Utilities;

/// <summary>
/// APSIM Validation Apparatus (A.V.A) Utility.
/// </summary>
public static class Ava
{
    /// <summary>
    /// Object that holds the details for the response from AVA after Open requests
    /// </summary>
    public class OpenResponse
    {
        /// <summary>ID of job running for future requests to ava</summary>
        public string id { get; set; } = "";

        /// <summary>Connection string for sending files to Azure</summary>
        public string connection { get; set; } = "";
    }

    /// <summary>Base URL of the A.V.A API. Routes are appended to this.</summary>
    public const string ApiBaseUrl = "https://ava.apsim.info/api/";

    /// <summary>
    /// Opens an A.V.A run for a pull request.
    /// </summary>
    /// <param name="pullRequest">Pull request number.</param>
    /// <param name="commit">Commit hash.</param>
    /// <param name="author">Pull request author.</param>
    /// <returns></returns>
    public static async Task<OpenResponse> Open(string pullRequest, string commit, string author)
    {
        if (string.IsNullOrEmpty(pullRequest))
            throw new Exception("Pull Request number cannot be null or empty");
        if (string.IsNullOrEmpty(commit))
            throw new Exception("Commit hash cannot be null or empty");
        if (string.IsNullOrEmpty(author))
            throw new Exception("Author cannot be null or empty");

        Dictionary<string, object> payload = new()
        {
            ["pullRequest"] = pullRequest,
            ["commit"] = commit,
            ["author"] = author
        };
        string json = JsonSerializer.Serialize(payload);

        string response = await Web.PostAsync(ApiBaseUrl + "open/", json);

        Dictionary<string, string> dict = JsonSerializer.Deserialize<Dictionary<string, string>>(response);
        OpenResponse result = new OpenResponse();
        result.id = dict["id"];
        result.connection = dict["connection"];

        return result; //id of job and create key for uploading
    }

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    public static async Task<bool> Start(string id, IEnumerable<string> jobs)
    {
        if (string.IsNullOrEmpty(id))
            throw new Exception("Job id cannot be null or empty");

        Dictionary<string, object> payload = new()
        {
            ["pullRequest"] = id,
            ["commit"] = jobs,
        };
        string json = JsonSerializer.Serialize(payload);

        string response = await Web.PostAsync(ApiBaseUrl + "Start/", json);

        return true;
    }
}
