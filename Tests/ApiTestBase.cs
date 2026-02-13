using Microsoft.Playwright;
using NUnit.Framework;
using System.Diagnostics;
using System.Text.Json;
using PlaywrightApiTest.Constants;
using PlaywrightApiTest.Models.Responses;
using PlaywrightApiTest.Utilities;

namespace PlaywrightApiTest.Tests;

[TestFixture]
public abstract class ApiTestBase
{
    // Configuration - can be overridden or loaded from environment
    protected virtual string BaseUrl =>
        Environment.GetEnvironmentVariable("API_BASE_URL") ?? "https://dummyjson.com";

    protected virtual int DefaultTimeout => 30000; // 30 seconds

    // Retry configuration - can be overridden per test class
    protected virtual bool EnableRetry => 
        bool.TryParse(Environment.GetEnvironmentVariable("ENABLE_RETRY"), out var enabled) && enabled;
    protected virtual int MaxRetries => 3;
    protected virtual int RetryDelayMs => 1000;

    // Playwright instances
    private static IPlaywright? _playwright;
    private static readonly SemaphoreSlim _playwrightLock = new(1, 1);

    protected IPlaywright Playwright => _playwright!;
    protected IAPIRequestContext ApiContext { get; private set; } = null!;

    // Cached authentication tokens for reuse
    protected string? AccessToken { get; set; }
    protected string? RefreshToken { get; set; }

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        await _playwrightLock.WaitAsync();
        try
        {
            _playwright ??= await Microsoft.Playwright.Playwright.CreateAsync();
        }
        finally
        {
            _playwrightLock.Release();
        }
    }

    [SetUp]
    public virtual async Task SetUp()
    {
        ApiContext = await CreateApiContextAsync();
    }

    [TearDown]
    public virtual async Task TearDown()
    {
        if (ApiContext != null)
        {
            await ApiContext.DisposeAsync();
        }
    }

    [OneTimeTearDown]
    public static void OneTimeTearDown()
    {
        _playwright?.Dispose();
        _playwright = null;
    }

    /// <summary>
    /// Creates a new API context with default configuration.
    /// </summary>
    protected virtual async Task<IAPIRequestContext> CreateApiContextAsync(
        Dictionary<string, string>? additionalHeaders = null)
    {
        var headers = new Dictionary<string, string>
        {
            ["Content-Type"] = "application/json",
            ["Accept"] = "application/json"
        };

        if (additionalHeaders != null)
        {
            foreach (var header in additionalHeaders)
            {
                headers[header.Key] = header.Value;
            }
        }

        return await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = BaseUrl,
            IgnoreHTTPSErrors = true,
            Timeout = DefaultTimeout,
            ExtraHTTPHeaders = headers
        });
    }

    /// <summary>
    /// Creates an authenticated API context with Bearer token.
    /// </summary>
    protected async Task<IAPIRequestContext> CreateAuthenticatedContextAsync(string? token = null)
    {
        var authToken = token ?? AccessToken
            ?? throw new InvalidOperationException("No access token available. Call LoginAsync first.");

        return await CreateApiContextAsync(new Dictionary<string, string>
        {
            ["Authorization"] = $"Bearer {authToken}"
        });
    }

    /// <summary>
    /// Performs login and stores tokens for reuse.
    /// </summary>
    protected async Task<LoginResponse> LoginAsync(string username = "emilys", string password = "emilyspass")
    {
        var response = await PostWithLoggingAsync(Endpoints.Auth.Login, new APIRequestContextOptions
        {
            DataObject = new { username, password }
        });

        var loginResponse = await GetResponseAsync<LoginResponse>(response);

        AccessToken = loginResponse.AccessToken;
        RefreshToken = loginResponse.RefreshToken;

        return loginResponse;
    }

    #region Assertion Helpers

    /// <summary>
    /// Asserts that the response has a success status code (2xx).
    /// </summary>
    protected static async Task AssertSuccessStatusAsync(IAPIResponse response)
    {
        if (!response.Ok)
        {
            var body = await response.TextAsync();
            Assert.Fail($"Expected success status but got {response.Status}. Response: {body}");
        }
    }

    /// <summary>
    /// Asserts that the response has the expected status code.
    /// </summary>
    protected static async Task AssertStatusAsync(IAPIResponse response, int expectedStatus)
    {
        if (response.Status != expectedStatus)
        {
            var body = await response.TextAsync();
            Assert.Fail($"Expected status {expectedStatus} but got {response.Status}. Response: {body}");
        }
    }

    /// <summary>
    /// Gets JSON response and asserts success status.
    /// </summary>
    protected static async Task<JsonElement> GetJsonResponseAsync(IAPIResponse response)
    {
        await AssertSuccessStatusAsync(response);
        var json = await response.JsonAsync();
        Assert.That(json, Is.Not.Null, "Response body should not be null");
        return json!.Value;
    }

    #endregion

    #region Response Deserialization

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Deserializes the API response to the specified type without any status assertion.
    /// Use this when you need to deserialize regardless of status code.
    /// </summary>
    protected static async Task<T> DeserializeResponseAsync<T>(IAPIResponse response) where T : class
    {
        var body = await response.TextAsync();
        return JsonSerializer.Deserialize<T>(body, JsonOptions)
            ?? throw new JsonException($"Failed to deserialize response to {typeof(T).Name}");
    }

    /// <summary>
    /// Gets the response deserialized to the specified type, asserting success status (2xx) first.
    /// Use this for positive test scenarios.
    /// </summary>
    protected static async Task<T> GetResponseAsync<T>(IAPIResponse response) where T : class
    {
        await AssertSuccessStatusAsync(response);
        return await DeserializeResponseAsync<T>(response);
    }

    /// <summary>
    /// Gets the response deserialized to the specified type, asserting the expected status code first.
    /// Use this for both positive and negative test scenarios.
    /// </summary>
    /// <param name="response">The API response</param>
    /// <param name="expectedStatus">The expected HTTP status code (e.g., 200, 400, 404)</param>
    protected static async Task<T> GetResponseAsync<T>(IAPIResponse response, int expectedStatus) where T : class
    {
        await AssertStatusAsync(response, expectedStatus);
        return await DeserializeResponseAsync<T>(response);
    }

    #endregion

    #region Request/Response Logging

    /// <summary>
    /// Executes a GET request with logging.
    /// </summary>
    protected async Task<IAPIResponse> GetWithLoggingAsync(string endpoint, APIRequestContextOptions? options = null, bool? enableRetry = null)
    {
        return await ExecuteWithLoggingAsync("GET", endpoint, () => ApiContext.GetAsync(endpoint, options), enableRetry: enableRetry);
    }

    /// <summary>
    /// Executes a POST request with logging.
    /// </summary>
    protected async Task<IAPIResponse> PostWithLoggingAsync(string endpoint, APIRequestContextOptions? options = null, bool? enableRetry = null)
    {
        return await ExecuteWithLoggingAsync("POST", endpoint, () => ApiContext.PostAsync(endpoint, options), options?.DataObject, enableRetry);
    }

    /// <summary>
    /// Executes a PUT request with logging.
    /// </summary>
    protected async Task<IAPIResponse> PutWithLoggingAsync(string endpoint, APIRequestContextOptions? options = null, bool? enableRetry = null)
    {
        return await ExecuteWithLoggingAsync("PUT", endpoint, () => ApiContext.PutAsync(endpoint, options), options?.DataObject, enableRetry);
    }

    /// <summary>
    /// Executes a DELETE request with logging.
    /// </summary>
    protected async Task<IAPIResponse> DeleteWithLoggingAsync(string endpoint, APIRequestContextOptions? options = null, bool? enableRetry = null)
    {
        return await ExecuteWithLoggingAsync("DELETE", endpoint, () => ApiContext.DeleteAsync(endpoint, options), enableRetry: enableRetry);
    }

    /// <summary>
    /// Core logging method that wraps any API request with optional retry support.
    /// </summary>
    private async Task<IAPIResponse> ExecuteWithLoggingAsync(
        string method,
        string endpoint,
        Func<Task<IAPIResponse>> requestFunc,
        object? requestBody = null,
        bool? enableRetry = null)
    {
        var shouldRetry = enableRetry ?? EnableRetry;

        if (shouldRetry)
        {
            return await RetryPolicy.ExecuteWithRetryAsync(
                () => ExecuteRequestCoreAsync(method, endpoint, requestFunc, requestBody),
                MaxRetries,
                RetryDelayMs);
        }

        return await ExecuteRequestCoreAsync(method, endpoint, requestFunc, requestBody);
    }

    /// <summary>
    /// Core request execution with logging (used by retry wrapper).
    /// </summary>
    private async Task<IAPIResponse> ExecuteRequestCoreAsync(
        string method,
        string endpoint,
        Func<Task<IAPIResponse>> requestFunc,
        object? requestBody = null)
    {
        var requestId = Guid.NewGuid().ToString("N")[..8];
        var stopwatch = Stopwatch.StartNew();

        // Log request
        LogRequest(requestId, method, endpoint, requestBody);

        IAPIResponse response;
        try
        {
            response = await requestFunc();
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            LogError(requestId, method, endpoint, ex, stopwatch.ElapsedMilliseconds);
            throw;
        }

        stopwatch.Stop();

        // Log response
        await LogResponseAsync(requestId, response, stopwatch.ElapsedMilliseconds);

        return response;
    }

    private static void LogRequest(string requestId, string method, string endpoint, object? body)
    {
        TestContext.WriteLine($"");
        TestContext.WriteLine($"╔══════════════════════════════════════════════════════════════");
        TestContext.WriteLine($"║ [{requestId}] REQUEST: {method} {endpoint}");
        TestContext.WriteLine($"║ Time: {DateTime.Now:HH:mm:ss.fff}");

        if (body != null)
        {
            var bodyJson = JsonSerializer.Serialize(body, new JsonSerializerOptions { WriteIndented = true });
            var indentedBody = bodyJson.Replace("\n", "\n║        ");
            TestContext.WriteLine($"║ Body: {indentedBody}");
        }

        TestContext.WriteLine($"╚══════════════════════════════════════════════════════════════");
    }

    private static async Task LogResponseAsync(string requestId, IAPIResponse response, long elapsedMs)
    {
        // Use neutral logging - success/failure is determined by test assertions, not HTTP status
        var statusCategory = response.Status switch
        {
            >= 200 and < 300 => "2xx OK",
            >= 300 and < 400 => "3xx REDIRECT",
            >= 400 and < 500 => "4xx CLIENT ERROR",
            >= 500 => "5xx SERVER ERROR",
            _ => "UNKNOWN"
        };

        TestContext.WriteLine($"");
        TestContext.WriteLine($"╔══════════════════════════════════════════════════════════════");
        TestContext.WriteLine($"║ [{requestId}] RESPONSE: {response.Status} {response.StatusText} [{statusCategory}]");
        TestContext.WriteLine($"║ Duration: {elapsedMs}ms");

        // Log body for non-2xx responses to aid debugging
        if (!response.Ok)
        {
            var body = await response.TextAsync();
            var indentedBody = body.Replace("\n", "\n║        ");
            TestContext.WriteLine($"║ Body: {TruncateForLogging(indentedBody)}");
        }

        TestContext.WriteLine($"╚══════════════════════════════════════════════════════════════");
    }

    private static void LogError(string requestId, string method, string endpoint, Exception ex, long elapsedMs)
    {
        TestContext.WriteLine($"");
        TestContext.WriteLine($"╔══════════════════════════════════════════════════════════════");
        TestContext.WriteLine($"║ [{requestId}] ERROR: {method} {endpoint}");
        TestContext.WriteLine($"║ Duration: {elapsedMs}ms");
        TestContext.WriteLine($"║ Exception: {ex.GetType().Name}: {ex.Message}");
        TestContext.WriteLine($"╚══════════════════════════════════════════════════════════════");
    }

    private static string TruncateForLogging(string text, int maxLength = 500)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;

        return text[..maxLength] + "... [truncated]";
    }

    #endregion
}
