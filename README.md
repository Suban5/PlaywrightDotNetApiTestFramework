# PlaywrightDotNetApiTestFramework

A robust, production-ready API testing framework built with [Playwright for .NET](https://playwright.dev/dotnet/) and NUnit. This project demonstrates best practices for API testing, including authentication handling, retry policies, strongly-typed response models, and comprehensive test organization.

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Playwright](https://img.shields.io/badge/Playwright-1.58.0-45ba4b?logo=playwright)](https://playwright.dev/)
[![NUnit](https://img.shields.io/badge/NUnit-4.4.0-green)](https://nunit.org/)

---

## Description

**PlaywrightDotNetApiTestFramework** is a .NET 8.0 API testing framework that leverages Playwright's powerful `APIRequestContext` for HTTP operations. Originally converted from a Postman collection, this project tests the [DummyJSON API](https://dummyjson.com/) and serves as a template for building scalable API test suites.

### Key Features

- **Unified Testing Framework** — Combine UI and API tests in a single project
- **Built-in Authentication** — Automatic token management and authenticated context creation
- **Retry Policies** — Configurable retry logic with exponential backoff for transient failures
- **Strongly-Typed Models** — Type-safe response deserialization with C# record types
- **Centralized Endpoints** — All API routes defined in a single, maintainable location
- **Environment Configuration** — Flexible configuration via environment variables
- **Comprehensive Logging** — Detailed request/response logging for debugging

### Project Structure

```
PlaywrightDotNetApiTestFramework/
├── Constants/
│   └── Endpoints.cs          # Centralized API endpoint definitions
├── Models/
│   └── Responses/            # Strongly-typed response models
│       ├── AuthResponses.cs
│       ├── ProductResponses.cs
│       └── UserResponses.cs
├── Tests/
│   ├── ApiTestBase.cs        # Base class with common setup/teardown
│   ├── LoginTests.cs         # Authentication tests
│   ├── ProductTests.cs       # Product API tests
│   └── UserTests.cs          # User API tests
├── Utilities/
│   └── RetryPolicy.cs        # Retry logic with exponential backoff
└── docs/
    └── PlaywrightApiGuide.md # Comprehensive testing guide
```

---

## Installation

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- PowerShell (for Playwright browser installation)
- Visual Studio 2022, VS Code with C# extension, or JetBrains Rider

### Step 1: Clone the Repository

```powershell
git clone https://github.com/Suban5/PlaywrightDotNetApiTestFramework.git
cd PlaywrightDotNetApiTestFramework
```

### Step 2: Restore NuGet Packages

```powershell
dotnet restore
```

### Step 3: Build the Project

```powershell
dotnet build
```

### Step 4: Install Playwright Browsers

```powershell
pwsh bin/Debug/net8.0/playwright.ps1 install
```

> **Note:** On Windows without PowerShell Core, use:
> ```powershell
> .\bin\Debug\net8.0\playwright.ps1 install
> ```

### Environment Variables (Optional)

| Variable | Description | Default |
|----------|-------------|---------|
| `API_BASE_URL` | Override the base API URL | `https://dummyjson.com` |
| `ENABLE_RETRY` | Enable retry policy for transient failures | `false` |

---

## Usage

### Running Tests

**Run all tests:**
```powershell
dotnet test
```

**Run with detailed output:**
```powershell
dotnet test --logger "console;verbosity=detailed"
```

**Run specific test class:**
```powershell
dotnet test --filter "FullyQualifiedName~LoginTests"
dotnet test --filter "FullyQualifiedName~UserTests"
dotnet test --filter "FullyQualifiedName~ProductTests"
```

**Run with custom settings:**
```powershell
dotnet test --settings playwright.runsettings
```

### Code Examples

#### Basic GET Request

```csharp
[Test]
public async Task GetAllUsers()
{
    var response = await GetWithLoggingAsync(Endpoints.Users.Base);
    
    Assert.That(response.Status, Is.EqualTo(200));
    
    var users = await GetResponseAsync<UsersResponse>(response);
    Assert.That(users.Users, Is.Not.Empty);
}
```

#### POST Request with Authentication

```csharp
[Test]
public async Task LoginWithValidCredentials()
{
    var response = await PostWithLoggingAsync(Endpoints.Auth.Login, new APIRequestContextOptions
    {
        DataObject = new
        {
            username = "emilys",
            password = "emilyspass"
        }
    });

    Assert.That(response.Status, Is.EqualTo(200));
    
    var loginResponse = await GetResponseAsync<LoginResponse>(response);
    Assert.That(loginResponse.AccessToken, Is.Not.Empty);
}
```

#### Authenticated API Call

```csharp
[Test]
public async Task GetCurrentUserWithAuth()
{
    // Login and cache token
    var loginResponse = await LoginAsync();
    
    // Create authenticated context
    await using var authContext = await CreateAuthenticatedContextAsync();
    var response = await authContext.GetAsync(Endpoints.Auth.Me);
    
    Assert.That(response.Status, Is.EqualTo(200));
}
```

### API Endpoints Tested

| Category | Endpoint | Method | Description |
|----------|----------|--------|-------------|
| **Auth** | `/auth/login` | POST | Login with credentials |
| | `/auth/me` | GET | Get current user |
| | `/auth/refresh` | POST | Refresh access token |
| **Users** | `/users` | GET | Get all users |
| | `/users/{id}` | GET | Get user by ID |
| | `/users/search?q={query}` | GET | Search users |
| **Products** | `/products` | GET | Get all products |
| | `/products/{id}` | GET | Get product by ID |
| | `/products/search?q={query}` | GET | Search products |
| | `/products/categories` | GET | Get all categories |
| | `/products/category/{name}` | GET | Get products by category |
| | `/products/add` | POST | Add new product |
| | `/products/{id}` | PUT | Update product |
| | `/products/{id}` | DELETE | Delete product |

---

## Contributing

We welcome contributions from the community! Here's how you can help:

### Getting Started

1. **Fork the repository** on GitHub
2. **Clone your fork** locally:
   ```powershell
    git clone https://github.com/your-username/PlaywrightDotNetApiTestFramework.git
   ```
3. **Create a feature branch:**
   ```powershell
   git checkout -b feature/your-feature-name
   ```

### Development Guidelines

- **Follow C# conventions** — Use PascalCase for public members, async suffix for async methods
- **Write tests** — All new features should include corresponding test coverage
- **Use strongly-typed models** — Avoid using dynamic or anonymous types for responses
- **Document your code** — Add XML documentation for public APIs
- **Keep commits atomic** — One logical change per commit

### Submitting Changes

1. **Ensure all tests pass:**
   ```powershell
   dotnet test
   ```
2. **Commit your changes** with a descriptive message:
   ```powershell
   git commit -m "Add: New endpoint tests for user search"
   ```
3. **Push to your fork:**
   ```powershell
   git push origin feature/your-feature-name
   ```
4. **Open a Pull Request** against the `main` branch

### Reporting Issues

- Use GitHub Issues to report bugs or suggest features
- Include steps to reproduce for bug reports
- Provide expected vs. actual behavior

---

## License

This project is licensed under the **MIT License**.

```
MIT License

Copyright (c) 2026 PlaywrightDotNetApiTestFramework Contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

---

## Resources

- [Playwright for .NET Documentation](https://playwright.dev/dotnet/docs/api-testing)
- [NUnit Documentation](https://docs.nunit.org/)
- [DummyJSON API Documentation](https://dummyjson.com/docs)
- [Project Guide](docs/PlaywrightApiGuide.md) — Comprehensive beginner's guide included in this repository
