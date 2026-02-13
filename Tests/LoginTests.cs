using Microsoft.Playwright;
using NUnit.Framework;
using PlaywrightApiTest.Constants;
using PlaywrightApiTest.Models.Responses;

namespace PlaywrightApiTest.Tests;

[TestFixture]
public class LoginTests : ApiTestBase
{
    [Test]
    public async Task LoginTestWithInvalidCredential()
    {
        // Act - Use logging method
        var response = await PostWithLoggingAsync(Endpoints.Auth.Login, new APIRequestContextOptions
        {
            DataObject = new
            {
                username = "ABCD",
                password = "apple"
            }
        });

        // Assert - Use overload with expected status code for negative scenarios
        var errorResponse = await GetResponseAsync<ErrorResponse>(response, expectedStatus: 400);
        Assert.That(errorResponse.Message, Is.EqualTo("Invalid credentials"));
    }

    [Test]
    public async Task LoginTestWithValidCredential()
    {
        // Act - Use logging method
        var response = await PostWithLoggingAsync(Endpoints.Auth.Login, new APIRequestContextOptions
        {
            DataObject = new
            {
                username = "emilys",
                password = "emilyspass"
            }
        });

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var loginResponse = await GetResponseAsync<LoginResponse>(response);
        
        // Verify required fields using strongly-typed model
        Assert.Multiple(() =>
        {
            Assert.That(loginResponse.AccessToken, Is.Not.Empty, "Response should have accessToken");
            Assert.That(loginResponse.RefreshToken, Is.Not.Empty, "Response should have refreshToken");
            Assert.That(loginResponse.Id, Is.GreaterThan(0), "Response should have valid id");
            Assert.That(loginResponse.Username, Is.Not.Empty, "Response should have username");
            Assert.That(loginResponse.Email, Is.Not.Empty, "Response should have email");
        });
    }

    [Test]
    public async Task TestWithoutAuthenticationToken()
    {
        // Act - Use logging method
        var response = await GetWithLoggingAsync(Endpoints.Auth.Me);

        // Assert - Use overload with expected status code for negative scenarios
        var errorResponse = await GetResponseAsync<ErrorResponse>(response, expectedStatus: 401);
        Assert.That(errorResponse.Message, Does.Contain("Access Token is required"));
    }

    [Test]
    public async Task TestWithAuthToken()
    {
        // Arrange - Login and get token using helper (already has logging)
        var loginResponse = await LoginAsync();
        TestContext.WriteLine($"Logged in as: {loginResponse.Username} (ID: {loginResponse.Id})");

        // Act - Create authenticated context using helper
        await using var authenticatedContext = await CreateAuthenticatedContextAsync();
        var response = await authenticatedContext.GetAsync(Endpoints.Auth.Me);

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));
        
        var userResponse = await GetResponseAsync<LoginResponse>(response);
        Assert.That(userResponse.Username, Is.EqualTo("emilys"));
    }

    [Test]
    public async Task RefreshTokenTest()
    {
        // Arrange - Login to get refresh token using helper
        await LoginAsync();

        // Act - Use refresh token with logging
        var response = await PostWithLoggingAsync(Endpoints.Auth.Refresh, new APIRequestContextOptions
        {
            DataObject = new
            {
                refreshToken = RefreshToken,
                expiresInMins = 30
            }
        });

        // Assert using strongly-typed model
        var tokenResponse = await GetResponseAsync<TokenRefreshResponse>(response);
        
        Assert.Multiple(() =>
        {
            Assert.That(tokenResponse.AccessToken, Is.Not.Empty, "Should return new access token");
            Assert.That(tokenResponse.RefreshToken, Is.Not.Empty, "Should return new refresh token");
        });
    }
}
