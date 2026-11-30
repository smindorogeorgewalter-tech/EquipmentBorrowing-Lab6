using System.Net;
using System.Text;
using System.Text.Json;
using EquipmentBorrowing.Contracts;

namespace EquipmentBorrowing.Tests.Infrastructure;

public sealed record ApiResponse(HttpStatusCode Status, string Body, Uri? Location)
{
    public T Json<T>() => JsonSerializer.Deserialize<T>(Body, TestApi.JsonOptions)!;

    public string? ErrorCode
    {
        get
        {
            try { return JsonDocument.Parse(Body).RootElement.GetProperty("code").GetString(); }
            catch { return null; }
        }
    }
}

public sealed class TestApi
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;

    public TestApi(HttpClient http) => _http = http;

    public Task<ApiResponse> GetAsync(string path) => SendAsync(HttpMethod.Get, path, null);
    public Task<ApiResponse> PostAsync(string path, object body) => SendAsync(HttpMethod.Post, path, JsonSerializer.Serialize(body, JsonOptions));
    public Task<ApiResponse> PutAsync(string path, object body) => SendAsync(HttpMethod.Put, path, JsonSerializer.Serialize(body, JsonOptions));
    public Task<ApiResponse> PatchAsync(string path, object body) => SendAsync(HttpMethod.Patch, path, JsonSerializer.Serialize(body, JsonOptions));
    public Task<ApiResponse> PostRawAsync(string path, string json) => SendAsync(HttpMethod.Post, path, json);

    public async Task<ApiResponse> SendAsync(HttpMethod method, string path, string? json)
    {
        using var request = new HttpRequestMessage(method, path);
        if (json is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(request);
        return new ApiResponse(response.StatusCode, await response.Content.ReadAsStringAsync(), response.Headers.Location);
    }
}

/// <summary>API IDs resolved through the API itself, never hard-coded.</summary>
public sealed class FixtureIds
{
    private readonly Dictionary<string, int> _students;
    private readonly Dictionary<string, int> _equipment;

    private FixtureIds(Dictionary<string, int> students, Dictionary<string, int> equipment)
    {
        _students = students;
        _equipment = equipment;
    }

    public int S1 => _students["ST-100"];
    public int S2 => _students["ST-200"];
    public int S3 => _students["ST-300"];
    public int S4 => _students["ST-400"];
    public int E1 => _equipment["EQ-001"];
    public int E2 => _equipment["EQ-002"];
    public int E3 => _equipment["EQ-003"];
    public int E4 => _equipment["EQ-004"];
    public int E5 => _equipment["EQ-005"];
    public int E6 => _equipment["EQ-006"];
    public int E7 => _equipment["EQ-007"];

    public static async Task<FixtureIds> LoadAsync(TestApi api)
    {
        var students = (await api.GetAsync("/api/v1/students")).Json<StudentDto[]>();
        var equipment = (await api.GetAsync("/api/v1/equipment")).Json<EquipmentDto[]>();
        return new FixtureIds(
            students.ToDictionary(s => s.StudentNumber, s => s.Id),
            equipment.ToDictionary(e => e.EquipmentCode, e => e.Id));
    }
}
