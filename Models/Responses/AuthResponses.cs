using System.Text.Json.Serialization;

namespace PlaywrightApiTest.Models.Responses;

/// <summary>
/// Response model for login endpoint.
/// </summary>
public record LoginResponse
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;

    [JsonPropertyName("firstName")]
    public string FirstName { get; init; } = string.Empty;

    [JsonPropertyName("lastName")]
    public string LastName { get; init; } = string.Empty;

    [JsonPropertyName("gender")]
    public string Gender { get; init; } = string.Empty;

    [JsonPropertyName("image")]
    public string Image { get; init; } = string.Empty;

    [JsonPropertyName("accessToken")]
    public string AccessToken { get; init; } = string.Empty;

    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; init; } = string.Empty;
}

/// <summary>
/// Response model for token refresh endpoint.
/// </summary>
public record TokenRefreshResponse
{
    [JsonPropertyName("accessToken")]
    public string AccessToken { get; init; } = string.Empty;

    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; init; } = string.Empty;
}

/// <summary>
/// Response model for error responses.
/// </summary>
public record ErrorResponse
{
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;
}
