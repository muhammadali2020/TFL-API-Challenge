using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace TfL.Api.Tests;

internal static class ApiClient
{
    private static readonly HttpClient Client = new()
    {
        BaseAddress = new Uri((Environment.GetEnvironmentVariable("DUMMYJSON_BASE_URL")
                               ?? "https://dummyjson.com").TrimEnd('/') + "/"),
        Timeout = TimeSpan.FromSeconds(25)
    };

    public static async Task<ApiResponse> SendAsync(HttpMethod method, string path,
        object? body = null, string? bearer = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (body is not null) request.Content = JsonContent.Create(body);
        if (bearer is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        using var response = await Client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        JsonNode? json;
        try { json = JsonNode.Parse(text); }
        catch (System.Text.Json.JsonException) { json = null; }
        return new ApiResponse((int)response.StatusCode, json, $"{method} {path}");
    }
}

internal sealed record ApiResponse(int Status, JsonNode? Json, string Request)
{
    public JsonNode Data => Json ?? throw new InvalidOperationException(
        $"{Request} returned HTTP {Status} without a valid JSON payload.");
}
