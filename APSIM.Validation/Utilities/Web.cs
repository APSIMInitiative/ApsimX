using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace APSIM.Validation.Utilities;

/// <summary>
/// 
/// </summary>
public static class Web
{
    // Reuse a single HttpClient instance across app to prevent socket exhaustion
    private static readonly HttpClient _httpClient = new HttpClient();

    /// <summary>
    /// 
    /// </summary>
    /// <param name="url"></param>
    public static async Task<string> GetAsync(string url)
    {
        //Send GET request
        using HttpResponseMessage response = await _httpClient.GetAsync(url);

        // Throws an HttpRequestException if the status code isn't 200-299
        response.EnsureSuccessStatusCode();

        // Returns the raw JSON response body as a string
        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="url"></param>
    /// <param name="json"></param>
    public static async Task<string> PostAsync(string url, string token, string json)
    {
        //create json object
        using StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = content
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Serializes your object to JSON, sets Content-Type to application/json, and sends the POST
        using HttpResponseMessage response = await _httpClient.SendAsync(request);

        // Throws an HttpRequestException if the status code isn't 200-299
        response.EnsureSuccessStatusCode();

        // Returns the raw JSON response body as a string
        return await response.Content.ReadAsStringAsync();
    }
}
