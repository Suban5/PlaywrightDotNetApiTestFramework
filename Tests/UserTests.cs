using Microsoft.Playwright;
using NUnit.Framework;
using PlaywrightApiTest.Constants;
using PlaywrightApiTest.Models.Responses;

namespace PlaywrightApiTest.Tests;

[TestFixture]
public class UserTests : ApiTestBase
{
    [Test]
    public async Task TestGetUsers()
    {
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Users.Base);

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var userList = await GetResponseAsync<UserListResponse>(response);
        
        Assert.Multiple(() =>
        {
            Assert.That(userList.Users, Is.Not.Empty, "Users list should not be empty");
            Assert.That(userList.Total, Is.GreaterThan(0), "Total should be greater than 0");
        });
        
        TestContext.WriteLine($"Retrieved {userList.Users.Count} users out of {userList.Total} total");
    }

    [Test]
    public async Task TestGetUserById()
    {
        // Arrange
        var userId = 1;
        
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Users.ById(userId));

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var user = await GetResponseAsync<UserResponse>(response);
        
        Assert.Multiple(() =>
        {
            Assert.That(user.Id, Is.EqualTo(userId));
            Assert.That(user.Username, Is.Not.Empty);
            Assert.That(user.Email, Is.Not.Empty);
            Assert.That(user.FirstName, Is.Not.Empty);
            Assert.That(user.LastName, Is.Not.Empty);
        });
        
        TestContext.WriteLine($"User: {user.FirstName} {user.LastName} ({user.Username})");
    }

    [Test]
    public async Task TestSearchUsers()
    {
        // Arrange
        var searchQuery = "John";
        
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Users.Search(searchQuery));

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var searchResult = await GetResponseAsync<UserListResponse>(response);
        
        Assert.That(searchResult.Total, Is.GreaterThanOrEqualTo(0));
        
        // Verify all returned users contain the search query in their name
        foreach (var user in searchResult.Users)
        {
            var fullName = $"{user.FirstName} {user.LastName}".ToLower();
            Assert.That(fullName, Does.Contain(searchQuery.ToLower()),
                $"User {user.Username} should match search query '{searchQuery}'");
        }
        
        TestContext.WriteLine($"Found {searchResult.Total} users matching '{searchQuery}'");
    }
}
