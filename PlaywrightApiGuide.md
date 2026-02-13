# Playwright API Testing Guide for .NET

A comprehensive beginner's guide to API testing with Playwright in .NET

---

## Table of Contents

1. [Introduction to Playwright](#1-introduction-to-playwright)
2. [Setup Guide](#2-setup-guide)
3. [Writing Your First API Test](#3-writing-your-first-api-test)
4. [Working with Authentication](#4-working-with-authentication)
5. [Advanced Testing Techniques](#5-advanced-testing-techniques)
6. [Debugging and Troubleshooting](#6-debugging-and-troubleshooting)
7. [FAQ](#7-faq)

---

## 1. Introduction to Playwright

### What is Playwright?

Playwright is a modern automation library developed by Microsoft for end-to-end testing. While primarily known for browser automation, Playwright also provides powerful **API testing capabilities** through its `APIRequestContext`.

### Why Use Playwright for API Testing?

| Benefit | Description |
|---------|-------------|
| **Unified Framework** | Test both UI and API in the same project |
| **Built-in Async Support** | Native async/await patterns for efficient testing |
| **Auto-waiting** | Intelligent waiting mechanisms for requests |
| **Cross-platform** | Works on Windows, macOS, and Linux |
| **Rich Assertions** | Combined with NUnit for powerful test assertions |
| **Request Context** | Manages cookies, headers, and authentication automatically |

### Playwright vs Traditional HTTP Clients

```
┌─────────────────────────────────────────────────────────────────┐
│                    Playwright API Testing                        │
├─────────────────────────────────────────────────────────────────┤
│  ✓ Session management (cookies, headers persist)                │
│  ✓ Built-in JSON handling                                       │
│  ✓ Automatic retries on network failures                        │
│  ✓ Same context can be used for UI + API testing                │
│  ✓ Rich debugging with traces                                   │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│                    HttpClient                                    │
├─────────────────────────────────────────────────────────────────┤
│  ✓ Lightweight, no browser dependencies                         │
│  ✓ Lower memory footprint                                       │
│  ✗ Manual session management                                    │
│  ✗ Separate setup from UI tests                                 │
└─────────────────────────────────────────────────────────────────┘
```

---

## 2. Setup Guide

### Prerequisites

- **.NET 8.0 SDK** or later
- **Visual Studio 2022** or **VS Code** with C# extension
- **PowerShell** (for Playwright browser installation)

### Step 1: Create a New Test Project

```powershell
# Create a new folder and navigate to it
mkdir PlaywrightApiTest
cd PlaywrightApiTest

# Create a new NUnit test project
dotnet new nunit -n PlaywrightApiTest

# Navigate into the project
cd PlaywrightApiTest
```

### Step 2: Install Required Packages

```powershell
# Install Playwright packages
dotnet add package Microsoft.Playwright
dotnet add package Microsoft.Playwright.NUnit

# Restore and build
dotnet build
```

### Step 3: Install Playwright Browsers

```powershell
# Run the Playwright installation script
pwsh bin/Debug/net8.0/playwright.ps1 install
```

> **Note:** Even for API testing, Playwright requires browser binaries to be installed.

### Step 4: Create Project Structure

Recommended folder structure:

```
PlaywrightApiTest/
├── Tests/
│   ├── ApiTestBase.cs      # Base class with common setup
│   ├── LoginTests.cs       # Authentication tests
│   ├── UserTests.cs        # User API tests
│   └── ProductTests.cs     # Product API tests
├── playwright.runsettings  # Test configuration
└── PlaywrightApiTest.csproj
```

### Step 5: Configure Environment Variables

Create a `playwright.runsettings` file in the root folder:

```xml
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <RunConfiguration>
    <EnvironmentVariables>
      <API_BASE_URL>https://dummyjson.com</API_BASE_URL>
    </EnvironmentVariables>
  </RunConfiguration>
  <NUnit>
    <NumberOfTestWorkers>1</NumberOfTestWorkers>
  </NUnit>
</RunSettings>
```

Add to your `.csproj` file:

```xml
<PropertyGroup>
  <RunSettingsFilePath>$(MSBuildProjectDirectory)\playwright.runsettings</RunSettingsFilePath>
</PropertyGroup>
```

---

## 3. Writing Your First API Test

### Creating the Base Test Class

Create `Tests/ApiTestBase.cs`:

```csharp
using Microsoft.Playwright;
using NUnit.Framework;

namespace PlaywrightApiTest.Tests;

[TestFixture]
public abstract class ApiTestBase
{
    // Load URL from environment variable or use default
    protected virtual string BaseUrl =>
        Environment.GetEnvironmentVariable("API_BASE_URL") ?? "https://dummyjson.com";

    protected IPlaywright Playwright { get; private set; } = null!;
    protected IAPIRequestContext ApiContext { get; private set; } = null!;

    [SetUp]
    public async Task SetUp()
    {
        // Create Playwright instance
        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        
        // Create API context with base configuration
        ApiContext = await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = BaseUrl,
            IgnoreHTTPSErrors = true,  // Useful for self-signed certificates
            ExtraHTTPHeaders = new Dictionary<string, string>
            {
                ["Content-Type"] = "application/json",
                ["Accept"] = "application/json"
            }
        });
    }

    [TearDown]
    public async Task TearDown()
    {
        // Clean up resources
        if (ApiContext != null)
            await ApiContext.DisposeAsync();
        
        Playwright?.Dispose();
    }
}
```

### Writing a Simple GET Test

Create `Tests/UserTests.cs`:

```csharp
using Microsoft.Playwright;
using NUnit.Framework;

namespace PlaywrightApiTest.Tests;

[TestFixture]
public class UserTests : ApiTestBase
{
    [Test]
    public async Task GetAllUsers_ShouldReturn200()
    {
        // Act - Make the API request
        var response = await ApiContext.GetAsync("/users");

        // Assert - Verify the response
        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(response.Ok, Is.True);

        // Parse and verify JSON response
        var jsonResponse = await response.JsonAsync();
        Assert.That(jsonResponse, Is.Not.Null);
    }

    [Test]
    public async Task GetUserById_ShouldReturnUserData()
    {
        // Arrange
        var userId = 1;

        // Act
        var response = await ApiContext.GetAsync($"/users/{userId}");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var json = await response.JsonAsync();
        var id = json?.GetProperty("id").GetInt32();
        var username = json?.GetProperty("username").GetString();

        Assert.That(id, Is.EqualTo(userId));
        Assert.That(username, Is.Not.Null.And.Not.Empty);
    }
}
```

### Writing a POST Test

```csharp
[Test]
public async Task CreateProduct_ShouldReturn201()
{
    // Arrange - Prepare request body
    var newProduct = new
    {
        title = "Test Product",
        description = "A test product description",
        price = 99.99,
        category = "electronics"
    };

    // Act - Send POST request
    var response = await ApiContext.PostAsync("/products/add", new APIRequestContextOptions
    {
        DataObject = newProduct  // Automatically serialized to JSON
    });

    // Assert
    Assert.That(response.Status, Is.EqualTo(201));

    var json = await response.JsonAsync();
    var createdId = json?.GetProperty("id").GetInt32();
    
    Assert.That(createdId, Is.GreaterThan(0));
}
```

### Writing PUT and DELETE Tests

```csharp
[Test]
public async Task UpdateProduct_ShouldReturn200()
{
    // Arrange
    var productId = 1;
    var updateData = new
    {
        title = "Updated Product Name",
        price = 149.99
    };

    // Act
    var response = await ApiContext.PutAsync($"/products/{productId}", new APIRequestContextOptions
    {
        DataObject = updateData
    });

    // Assert
    Assert.That(response.Status, Is.EqualTo(200));

    var json = await response.JsonAsync();
    Assert.That(json?.GetProperty("title").GetString(), Is.EqualTo("Updated Product Name"));
}

[Test]
public async Task DeleteProduct_ShouldReturn200()
{
    // Arrange
    var productId = 1;

    // Act
    var response = await ApiContext.DeleteAsync($"/products/{productId}");

    // Assert
    Assert.That(response.Status, Is.EqualTo(200));

    var json = await response.JsonAsync();
    Assert.That(json?.GetProperty("isDeleted").GetBoolean(), Is.True);
}
```

### Running Your Tests

```powershell
# Run all tests
dotnet test

# Run with detailed output
dotnet test --logger "console;verbosity=detailed"

# Run specific test class
dotnet test --filter "FullyQualifiedName~UserTests"

# Run specific test method
dotnet test --filter "Name=GetAllUsers_ShouldReturn200"
```

---

## 4. Working with Authentication

### Testing Login Endpoints

```csharp
[TestFixture]
public class LoginTests : ApiTestBase
{
    [Test]
    public async Task Login_WithValidCredentials_ReturnsAccessToken()
    {
        // Arrange
        var credentials = new
        {
            username = "emilys",
            password = "emilyspass"
        };

        // Act
        var response = await ApiContext.PostAsync("/auth/login", new APIRequestContextOptions
        {
            DataObject = credentials
        });

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var json = await response.JsonAsync();
        var accessToken = json?.GetProperty("accessToken").GetString();
        var refreshToken = json?.GetProperty("refreshToken").GetString();

        Assert.That(accessToken, Is.Not.Null.And.Not.Empty);
        Assert.That(refreshToken, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public async Task Login_WithInvalidCredentials_Returns400()
    {
        // Arrange
        var credentials = new
        {
            username = "invalid_user",
            password = "wrong_password"
        };

        // Act
        var response = await ApiContext.PostAsync("/auth/login", new APIRequestContextOptions
        {
            DataObject = credentials
        });

        // Assert
        Assert.That(response.Status, Is.EqualTo(400));

        var json = await response.JsonAsync();
        var message = json?.GetProperty("message").GetString();
        Assert.That(message, Does.Contain("Invalid credentials"));
    }
}
```

### Testing Protected Endpoints

```csharp
[Test]
public async Task GetCurrentUser_WithValidToken_ReturnsUserData()
{
    // Step 1: Login to get access token
    var loginResponse = await ApiContext.PostAsync("/auth/login", new APIRequestContextOptions
    {
        DataObject = new { username = "emilys", password = "emilyspass" }
    });

    var loginJson = await loginResponse.JsonAsync();
    var accessToken = loginJson?.GetProperty("accessToken").GetString();

    // Step 2: Create authenticated context
    var authContext = await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
    {
        BaseURL = BaseUrl,
        IgnoreHTTPSErrors = true,
        ExtraHTTPHeaders = new Dictionary<string, string>
        {
            ["Authorization"] = $"Bearer {accessToken}"
        }
    });

    // Step 3: Access protected endpoint
    var response = await authContext.GetAsync("/auth/me");

    // Assert
    Assert.That(response.Status, Is.EqualTo(200));

    var json = await response.JsonAsync();
    Assert.That(json?.GetProperty("username").GetString(), Is.EqualTo("emilys"));

    // Cleanup
    await authContext.DisposeAsync();
}

[Test]
public async Task GetCurrentUser_WithoutToken_Returns401()
{
    // Act - Try to access protected endpoint without token
    var response = await ApiContext.GetAsync("/auth/me");

    // Assert
    Assert.That(response.Status, Is.EqualTo(401));
}
```

### Creating a Reusable Login Helper

Add to your `ApiTestBase.cs`:

```csharp
protected string? AccessToken { get; set; }
protected string? RefreshToken { get; set; }

protected async Task<(string AccessToken, string RefreshToken)> LoginAsync(
    string username = "emilys",
    string password = "emilyspass")
{
    var response = await ApiContext.PostAsync("/auth/login", new APIRequestContextOptions
    {
        DataObject = new { username, password }
    });

    if (!response.Ok)
    {
        var error = await response.TextAsync();
        throw new Exception($"Login failed: {error}");
    }

    var json = await response.JsonAsync();
    AccessToken = json?.GetProperty("accessToken").GetString();
    RefreshToken = json?.GetProperty("refreshToken").GetString();

    return (AccessToken!, RefreshToken!);
}

protected async Task<IAPIRequestContext> CreateAuthenticatedContextAsync()
{
    if (string.IsNullOrEmpty(AccessToken))
        throw new InvalidOperationException("Call LoginAsync first");

    return await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
    {
        BaseURL = BaseUrl,
        IgnoreHTTPSErrors = true,
        ExtraHTTPHeaders = new Dictionary<string, string>
        {
            ["Authorization"] = $"Bearer {AccessToken}",
            ["Content-Type"] = "application/json"
        }
    });
}
```

Usage:

```csharp
[Test]
public async Task ProtectedEndpoint_WithHelper_Works()
{
    // Login using helper
    await LoginAsync();

    // Create authenticated context
    await using var authContext = await CreateAuthenticatedContextAsync();

    // Use authenticated context
    var response = await authContext.GetAsync("/auth/me");
    Assert.That(response.Status, Is.EqualTo(200));
}
```

---

## 5. Advanced Testing Techniques

### Testing Query Parameters

```csharp
[Test]
public async Task SearchUsers_WithQueryParameter_ReturnsFilteredResults()
{
    // Method 1: Query string in URL
    var response = await ApiContext.GetAsync("/users/search?q=John");

    // Method 2: Using params option
    var response2 = await ApiContext.GetAsync("/users/search", new APIRequestContextOptions
    {
        Params = new Dictionary<string, object>
        {
            ["q"] = "John",
            ["limit"] = 10
        }
    });

    Assert.That(response.Status, Is.EqualTo(200));
}
```

### Testing with Custom Headers

```csharp
[Test]
public async Task Request_WithCustomHeaders_SendsCorrectly()
{
    var response = await ApiContext.GetAsync("/products", new APIRequestContextOptions
    {
        Headers = new Dictionary<string, string>
        {
            ["X-Custom-Header"] = "CustomValue",
            ["X-Request-ID"] = Guid.NewGuid().ToString()
        }
    });

    Assert.That(response.Status, Is.EqualTo(200));
}
```

### Validating Response Structure

```csharp
[Test]
public async Task GetUser_ResponseHasRequiredFields()
{
    var response = await ApiContext.GetAsync("/users/1");
    var json = await response.JsonAsync();

    // Verify all required fields exist
    Assert.Multiple(() =>
    {
        Assert.That(json?.TryGetProperty("id", out _), Is.True, "Missing 'id' field");
        Assert.That(json?.TryGetProperty("username", out _), Is.True, "Missing 'username' field");
        Assert.That(json?.TryGetProperty("email", out _), Is.True, "Missing 'email' field");
        Assert.That(json?.TryGetProperty("firstName", out _), Is.True, "Missing 'firstName' field");
        Assert.That(json?.TryGetProperty("lastName", out _), Is.True, "Missing 'lastName' field");
    });
}
```

### Testing Response Time

```csharp
[Test]
public async Task GetProducts_RespondsWithin2Seconds()
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    
    var response = await ApiContext.GetAsync("/products");
    
    stopwatch.Stop();

    Assert.That(response.Status, Is.EqualTo(200));
    Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(2000), 
        "API response took longer than 2 seconds");
    
    TestContext.WriteLine($"Response time: {stopwatch.ElapsedMilliseconds}ms");
}
```

### Data-Driven Tests

```csharp
[TestFixture]
public class DataDrivenTests : ApiTestBase
{
    [TestCase(1, "emilys")]
    [TestCase(2, "michaelw")]
    [TestCase(3, "sophiab")]
    public async Task GetUserById_ReturnsCorrectUsername(int userId, string expectedUsername)
    {
        var response = await ApiContext.GetAsync($"/users/{userId}");
        var json = await response.JsonAsync();

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(json?.GetProperty("username").GetString(), Is.EqualTo(expectedUsername));
    }

    [TestCaseSource(nameof(InvalidUserIds))]
    public async Task GetUserById_WithInvalidId_Returns404(int invalidId)
    {
        var response = await ApiContext.GetAsync($"/users/{invalidId}");
        Assert.That(response.Status, Is.EqualTo(404));
    }

    private static int[] InvalidUserIds => new[] { -1, 0, 99999 };
}
```

---

## 6. Debugging and Troubleshooting

### Common Issues and Solutions

#### Issue 1: SSL Certificate Errors

**Error:** `unable to get local issuer certificate`

**Solution:** Add `IgnoreHTTPSErrors = true` to your context options:

```csharp
ApiContext = await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
{
    BaseURL = BaseUrl,
    IgnoreHTTPSErrors = true  // Add this line
});
```

#### Issue 2: Request Timeout

**Error:** `Timeout 30000ms exceeded`

**Solution:** Increase the timeout:

```csharp
ApiContext = await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
{
    BaseURL = BaseUrl,
    Timeout = 60000  // 60 seconds
});
```

#### Issue 3: JSON Parsing Errors

**Error:** `The JSON value could not be converted`

**Solution:** Check the raw response first:

```csharp
var response = await ApiContext.GetAsync("/endpoint");
var rawText = await response.TextAsync();
TestContext.WriteLine($"Raw response: {rawText}");

// Then try to parse
var json = await response.JsonAsync();
```

#### Issue 4: Tests Work Locally but Fail in CI

**Common Causes:**
- Environment variables not set
- Network restrictions in CI environment
- Timing issues

**Solution:** Add logging and retry logic:

```csharp
[Test]
[Retry(3)]  // NUnit retry attribute
public async Task FlakyTest_WithRetry()
{
    TestContext.WriteLine($"Base URL: {BaseUrl}");
    TestContext.WriteLine($"Test started at: {DateTime.Now}");
    
    var response = await ApiContext.GetAsync("/endpoint");
    
    TestContext.WriteLine($"Response status: {response.Status}");
    // ... assertions
}
```

### Adding Request/Response Logging

Create a logging wrapper:

```csharp
protected async Task<IAPIResponse> LoggedRequestAsync(
    Func<Task<IAPIResponse>> requestFunc,
    string description)
{
    TestContext.WriteLine($"━━━ REQUEST: {description} ━━━");
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();

    var response = await requestFunc();

    stopwatch.Stop();
    TestContext.WriteLine($"━━━ RESPONSE ━━━");
    TestContext.WriteLine($"Status: {response.Status} {response.StatusText}");
    TestContext.WriteLine($"Time: {stopwatch.ElapsedMilliseconds}ms");

    if (!response.Ok)
    {
        var body = await response.TextAsync();
        TestContext.WriteLine($"Body: {body}");
    }

    return response;
}

// Usage
[Test]
public async Task GetUser_WithLogging()
{
    var response = await LoggedRequestAsync(
        () => ApiContext.GetAsync("/users/1"),
        "GET /users/1"
    );

    Assert.That(response.Status, Is.EqualTo(200));
}
```

### Using Visual Studio Test Explorer

1. Open **Test Explorer**: `View > Test Explorer` (Ctrl+E, T)
2. **Run tests**: Click the green play button
3. **View output**: Click on a test, then click "Open additional output for this result"
4. **Debug tests**: Right-click a test > "Debug"

### Debugging with Breakpoints

```csharp
[Test]
public async Task DebugExample()
{
    var response = await ApiContext.GetAsync("/users/1");
    
    // Set breakpoint here to inspect response
    var json = await response.JsonAsync();
    
    // Inspect json in debugger
    System.Diagnostics.Debugger.Break();  // Force break
    
    Assert.That(response.Status, Is.EqualTo(200));
}
```

---

## 7. FAQ

### General Questions

**Q: Do I need to install browsers for API testing?**

A: Yes, Playwright requires browser binaries even for API-only testing. Run:
```powershell
pwsh bin/Debug/net8.0/playwright.ps1 install
```

**Q: Can I use Playwright for API testing without NUnit?**

A: Yes, Playwright works with any test framework (xUnit, MSTest) or even console applications.

**Q: How do I test file uploads?**

A: Use multipart form data:
```csharp
var response = await ApiContext.PostAsync("/upload", new APIRequestContextOptions
{
    Multipart = new[]
    {
        new FormData
        {
            Name = "file",
            FileName = "test.txt",
            MimeType = "text/plain",
            Buffer = System.Text.Encoding.UTF8.GetBytes("file content")
        }
    }
});
```

### Authentication Questions

**Q: How do I handle OAuth 2.0 authentication?**

A: Store the access token after login and include it in subsequent requests:
```csharp
var authContext = await Playwright.APIRequest.NewContextAsync(new()
{
    BaseURL = BaseUrl,
    ExtraHTTPHeaders = new Dictionary<string, string>
    {
        ["Authorization"] = $"Bearer {accessToken}"
    }
});
```

**Q: How do I handle API keys?**

A: Add them as headers or query parameters:
```csharp
// As header
ExtraHTTPHeaders = new Dictionary<string, string>
{
    ["X-API-Key"] = "your-api-key"
}

// As query parameter
var response = await ApiContext.GetAsync("/endpoint?api_key=your-api-key");
```

### Performance Questions

**Q: Are Playwright API tests slower than HttpClient?**

A: Slightly, due to browser engine overhead. For pure API testing at scale, consider HttpClient. For mixed UI+API testing, Playwright excels.

**Q: How do I run tests in parallel?**

A: Configure in `playwright.runsettings`:
```xml
<NUnit>
  <NumberOfTestWorkers>4</NumberOfTestWorkers>
</NUnit>
```

> **Note:** Ensure tests are independent and don't share state.

### Troubleshooting Questions

**Q: Why am I getting "Content-Type not set" errors?**

A: Ensure you're using `DataObject` which auto-sets Content-Type:
```csharp
// Correct
new APIRequestContextOptions { DataObject = new { } }

// Manual (if needed)
new APIRequestContextOptions 
{ 
    Data = "{\"key\":\"value\"}",
    Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" }
}
```

**Q: How do I see the actual request being sent?**

A: Use Playwright's tracing or add manual logging:
```csharp
TestContext.WriteLine($"Sending to: {BaseUrl}/endpoint");
TestContext.WriteLine($"Body: {JsonSerializer.Serialize(requestBody)}");
```

**Q: Tests pass locally but fail in CI with timeout errors?**

A: Common solutions:
1. Increase timeout values
2. Add retry logic
3. Check if the API is accessible from CI environment
4. Verify environment variables are set correctly

---

## Quick Reference Card

### HTTP Methods

```csharp
await ApiContext.GetAsync("/endpoint");
await ApiContext.PostAsync("/endpoint", new() { DataObject = data });
await ApiContext.PutAsync("/endpoint", new() { DataObject = data });
await ApiContext.PatchAsync("/endpoint", new() { DataObject = data });
await ApiContext.DeleteAsync("/endpoint");
await ApiContext.HeadAsync("/endpoint");
```

### Response Assertions

```csharp
Assert.That(response.Status, Is.EqualTo(200));
Assert.That(response.Ok, Is.True);
Assert.That(response.StatusText, Is.EqualTo("OK"));

var json = await response.JsonAsync();
var text = await response.TextAsync();
var bytes = await response.BodyAsync();
```

### Common Status Codes

| Code | Meaning | When to Use |
|------|---------|-------------|
| 200 | OK | Successful GET, PUT, DELETE |
| 201 | Created | Successful POST creating resource |
| 204 | No Content | Successful DELETE with no body |
| 400 | Bad Request | Invalid request data |
| 401 | Unauthorized | Missing or invalid auth |
| 403 | Forbidden | Valid auth but no permission |
| 404 | Not Found | Resource doesn't exist |
| 500 | Server Error | API had an error |

---

## Next Steps

1. **Practice**: Clone this repository and run the example tests
2. **Explore**: Read the [official Playwright documentation](https://playwright.dev/dotnet/docs/api-testing)
3. **Extend**: Add new test cases for your own APIs
4. **Integrate**: Set up CI/CD pipeline for automated testing

---

*Happy Testing! 🎭*
