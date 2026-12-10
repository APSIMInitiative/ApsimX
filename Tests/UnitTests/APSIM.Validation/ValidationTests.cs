using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using NUnit.Framework;

namespace UnitTests.APSIM.Validation;

[TestFixture]
[Explicit("Requires a locally running AVA API and APSIM.AcceptanceTests repository.")]
public class ValidationTests
{
    private readonly HttpClient client = new()
    {
        BaseAddress = new Uri("http://localhost:5276/")
    };

    [OneTimeTearDown]
    public void DisposeClient()
    {
        client.Dispose();
    }

    /// <summary>
    /// Checks that a PR can be opened on AVA API.
    /// Only intended for local development and requires the APSIM.AcceptanceTests repository on your local machine.
    /// Set UPLOAD_SAS_API_KEY to the API's configured upload SAS key before running.
    /// </summary>
    [Test]
    public async Task TestCanOpenPR()
    {
        // This is not an actual key - just a pretend one for testing.
        string devAPIKey = "thisisadevelopmentuploadsaskeyandwontworkelsewhere"; // set this to what ever you have in your api env.

        int pullRequest = RandomNumberGenerator.GetInt32(1, int.MaxValue);
        string commit = Guid.NewGuid().ToString("N");

        using HttpRequestMessage request = new(HttpMethod.Get,
            $"api/pr/open?pullRequest={pullRequest}&author=ric394&commit={commit}&dateTime=2026-12-10T01:46:55");
        request.Headers.Add("X-Upload-Sas-Key", devAPIKey);
        using HttpResponseMessage response = await client.SendAsync(request);
        TestContext.WriteLine(await response.Content.ReadAsStringAsync());

        Assert.That(response.IsSuccessStatusCode, 
                    Is.True,
                    message: $"Opening the PR failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase})."
        );
    }

    /// <summary>
    /// Check that we can upload a file using a upload SAS.
    /// Only intended for local development and requires the APSIM.AcceptanceTests repository on your local machine.
    /// </summary>
    [Test]
    public async Task TestUploadingFileToAzureContainerUsingUploadSaS()
    {
        string developmentUploadSAS = "put-your-sas-here";

        BlobContainerClient container = new(new Uri(developmentUploadSAS));
        string blobName = $"validation-test-{Guid.NewGuid():N}.txt";
        BlobClient blob = container.GetBlobClient(blobName);
        using MemoryStream content = new(Encoding.UTF8.GetBytes("APSIM validation upload test."));

        var result = await blob.UploadAsync(content);

        Assert.That(result.GetRawResponse().Status, Is.EqualTo(201));
        TestContext.WriteLine($"Uploaded {blobName}.");
    }
    
}