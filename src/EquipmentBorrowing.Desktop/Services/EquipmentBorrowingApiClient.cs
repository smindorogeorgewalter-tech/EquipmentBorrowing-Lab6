using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentBorrowing.Contracts;

namespace EquipmentBorrowing.Desktop.Services;

public sealed class EquipmentBorrowingApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;

    public EquipmentBorrowingApiClient(HttpClient http) => _http = http;

    public static Uri GetBaseAddress()
    {
        var configured = Environment.GetEnvironmentVariable("EQUIPMENTBORROWING_API_BASE_URL");
        var value = string.IsNullOrWhiteSpace(configured) ? "http://localhost:5080/" : configured;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("EQUIPMENTBORROWING_API_BASE_URL must be an absolute HTTP or HTTPS URL.");
        return uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
    }

    public Task<IReadOnlyList<EquipmentDto>> GetEquipmentAsync(CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<EquipmentDto>>(HttpMethod.Get, "api/v1/equipment", null, false, cancellationToken);

    public Task<IReadOnlyList<StudentDto>> GetStudentsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<StudentDto>>(HttpMethod.Get, "api/v1/students", null, false, cancellationToken);

    public Task<IReadOnlyList<BorrowingDto>> GetBorrowingsAsync(
        string? search, string status, string sort, string direction, CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        query.Add($"status={Uri.EscapeDataString(status)}");
        query.Add($"sort={Uri.EscapeDataString(sort)}");
        query.Add($"direction={Uri.EscapeDataString(direction)}");
        return SendAsync<IReadOnlyList<BorrowingDto>>(HttpMethod.Get, "api/v1/borrowings?" + string.Join('&', query), null, false, cancellationToken);
    }

    public Task<StudentDto> CreateStudentAsync(StudentWriteRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<StudentDto>(HttpMethod.Post, "api/v1/students", request, true, cancellationToken);

    public Task<StudentDto> UpdateStudentAsync(int id, StudentWriteRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<StudentDto>(HttpMethod.Put, $"api/v1/students/{id}", request, true, cancellationToken);

    public Task<StudentDto> SetEligibilityAsync(int id, bool isEligible, CancellationToken cancellationToken = default) =>
        SendAsync<StudentDto>(HttpMethod.Patch, $"api/v1/students/{id}/eligibility", new StudentEligibilityRequest(isEligible), true, cancellationToken);

    public Task<EquipmentDto> CreateEquipmentAsync(EquipmentWriteRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<EquipmentDto>(HttpMethod.Post, "api/v1/equipment", request, true, cancellationToken);

    public Task<EquipmentDto> UpdateEquipmentAsync(int id, EquipmentWriteRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<EquipmentDto>(HttpMethod.Put, $"api/v1/equipment/{id}", request, true, cancellationToken);

    public Task<BorrowingDto> BorrowAsync(CreateBorrowingRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<BorrowingDto>(HttpMethod.Post, "api/v1/borrowings", request, true, cancellationToken);

    public Task<BorrowingDto> ReturnAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync<BorrowingDto>(HttpMethod.Post, $"api/v1/borrowings/{id}/return", new ReturnBorrowingRequest(), true, cancellationToken);

    private async Task<T> SendAsync<T>(
        HttpMethod method, string path, object? body, bool mutation, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body, options: JsonOptions);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiClientException(
                mutation
                    ? "The API request timed out. Its outcome may be unknown; refresh before retrying."
                    : "The API request timed out before a response arrived.",
                null, isConnectionFailure: true, outcomeMayBeUnknown: mutation);
        }
        catch (HttpRequestException)
        {
            throw new ApiClientException(
                mutation
                    ? "The API could not be reached. No HTTP response arrived; if the connection failed during a change, refresh before retrying."
                    : "The API could not be reached. No HTTP response arrived.",
                null, isConnectionFailure: true, outcomeMayBeUnknown: mutation);
        }

        using (response)
        {
            try
            {
                if (!response.IsSuccessStatusCode)
                {
                    var error = await ReadErrorAsync(response, cancellationToken);
                    var message = response.StatusCode == HttpStatusCode.InternalServerError
                        ? $"The API returned a server error: {error.Message}"
                        : error.Message;
                    throw new ApiClientException(message, response.StatusCode, isConnectionFailure: false, outcomeMayBeUnknown: false);
                }

                var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
                return value ?? throw new ApiClientException("The API returned an empty response body.",
                    response.StatusCode, false, mutation);
            }
            catch (JsonException)
            {
                throw new ApiClientException("The API returned a response that did not match its published contract.",
                    response.StatusCode, false, mutation);
            }
            catch (HttpRequestException)
            {
                var mutationOutcomeUnknown = mutation && response.IsSuccessStatusCode;
                var message = response.StatusCode == HttpStatusCode.InternalServerError
                    ? "The API returned HTTP 500, but its safe error body could not be read."
                    : mutationOutcomeUnknown
                        ? "The API accepted the change but the response body was interrupted. Refresh before retrying."
                        : $"The API response body was interrupted after HTTP {(int)response.StatusCode}.";
                throw new ApiClientException(message, response.StatusCode, isConnectionFailure: false,
                    outcomeMayBeUnknown: mutationOutcomeUnknown);
            }
        }
    }

    private static async Task<ApiError> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ApiError>(JsonOptions, cancellationToken)
                ?? new ApiError("http_error", $"The API returned HTTP {(int)response.StatusCode}.");
        }
        catch (JsonException)
        {
            return new ApiError("http_error", $"The API returned HTTP {(int)response.StatusCode}.");
        }
    }
}

public sealed class ApiClientException : Exception
{
    public HttpStatusCode? StatusCode { get; }
    public bool IsConnectionFailure { get; }
    public bool OutcomeMayBeUnknown { get; }

    public ApiClientException(string message, HttpStatusCode? statusCode, bool isConnectionFailure, bool outcomeMayBeUnknown)
        : base(message)
    {
        StatusCode = statusCode;
        IsConnectionFailure = isConnectionFailure;
        OutcomeMayBeUnknown = outcomeMayBeUnknown;
    }
}
