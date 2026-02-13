using Microsoft.Playwright;
using NUnit.Framework;
using PlaywrightApiTest.Constants;
using PlaywrightApiTest.Models.Responses;

namespace PlaywrightApiTest.Tests;

[TestFixture]
public class ProductTests : ApiTestBase
{
    [Test]
    public async Task TestGetAllProducts()
    {
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Products.Base);

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var productList = await GetResponseAsync<ProductListResponse>(response);
        
        Assert.Multiple(() =>
        {
            Assert.That(productList.Products, Is.Not.Empty, "Products list should not be empty");
            Assert.That(productList.Total, Is.GreaterThan(0), "Total should be greater than 0");
        });
        
        TestContext.WriteLine($"Total number of products: {productList.Total}");
    }

    [Test]
    public async Task TestGetSingleProductById()
    {
        // Arrange
        var productId = 1;
        
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Products.ById(productId));

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var product = await GetResponseAsync<ProductResponse>(response);
        
        Assert.Multiple(() =>
        {
            Assert.That(product.Id, Is.EqualTo(productId));
            Assert.That(product.Title, Is.Not.Empty);
            Assert.That(product.Price, Is.GreaterThan(0));
            Assert.That(product.Category, Is.Not.Empty);
        });
        
        TestContext.WriteLine($"Product: {product.Title} - ${product.Price}");
    }

    [Test]
    public async Task TestSearchProducts()
    {
        // Arrange
        var searchQuery = "Apple";
        
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Products.Search(searchQuery));

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var searchResult = await GetResponseAsync<ProductListResponse>(response);
        
        Assert.That(searchResult.Total, Is.EqualTo(10), 
            $"Expected 10 products matching '{searchQuery}'");
        
        TestContext.WriteLine($"Found {searchResult.Total} products matching '{searchQuery}'");
    }

    [Test]
    public async Task TestGetAllCategories()
    {
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Products.Categories);

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var categories = await GetResponseAsync<List<CategoryResponse>>(response);
        
        Assert.That(categories, Is.Not.Empty, "Categories list should not be empty");
        
        TestContext.WriteLine($"Found {categories.Count} categories");
    }

    [Test]
    public async Task TestGetProductsByCategory()
    {
        // Arrange
        var categoryName = "smartphones";
        
        // Act
        var response = await GetWithLoggingAsync(Endpoints.Products.ByCategory(categoryName));

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var productList = await GetResponseAsync<ProductListResponse>(response);
        
        Assert.That(productList.Products, Is.Not.Empty, 
            $"Should have products in category '{categoryName}'");
        
        // Verify all products belong to the requested category
        foreach (var product in productList.Products)
        {
            Assert.That(product.Category.ToLower(), Is.EqualTo(categoryName.ToLower()),
                $"Product '{product.Title}' should be in category '{categoryName}'");
        }
        
        TestContext.WriteLine($"Found {productList.Total} products in '{categoryName}' category");
    }

    [Test]
    public async Task TestAddNewProduct()
    {
        // Arrange
        var newProduct = new
        {
            title = "Test Speaker",
            description = "Test Sound product",
            price = 1000,
            discountPercentage = 9.5,
            rating = 4.5,
            stock = 50,
            brand = "Test Brand",
            category = "test"
        };

        // Act
        var response = await PostWithLoggingAsync(Endpoints.Products.Add, new APIRequestContextOptions
        {
            DataObject = newProduct
        });

        // Assert
        Assert.That(response.Status, Is.EqualTo(201));

        var createdProduct = await GetResponseAsync<ProductResponse>(response);
        
        Assert.Multiple(() =>
        {
            Assert.That(createdProduct.Id, Is.EqualTo(195), "New product should have ID 195");
            Assert.That(createdProduct.Title, Is.EqualTo(newProduct.title));
            Assert.That(createdProduct.Price, Is.EqualTo(newProduct.price));
        });
        
        TestContext.WriteLine($"Created product with ID: {createdProduct.Id}");
    }

    [Test]
    public async Task TestUpdateProductById()
    {
        // Arrange
        var productId = 1;
        var updateData = new
        {
            title = "Test Speaker",
            description = "Test Sound product",
            price = 1000,
            discountPercentage = 9.5,
            rating = 4.5,
            stock = 50,
            brand = "Test Brand",
            category = "test"
        };

        // Act
        var response = await PutWithLoggingAsync(Endpoints.Products.ById(productId), new APIRequestContextOptions
        {
            DataObject = updateData
        });

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var updatedProduct = await GetResponseAsync<ProductResponse>(response);
        
        Assert.Multiple(() =>
        {
            Assert.That(updatedProduct.Title, Is.EqualTo(updateData.title));
            Assert.That(updatedProduct.Price, Is.EqualTo(updateData.price));
            Assert.That(updatedProduct.DiscountPercentage, Is.EqualTo(updateData.discountPercentage));
            Assert.That(updatedProduct.Stock, Is.EqualTo(updateData.stock));
            Assert.That(updatedProduct.Brand, Is.EqualTo(updateData.brand));
        });
        
        TestContext.WriteLine($"Updated product {productId}: {updatedProduct.Title}");
    }

    [Test]
    public async Task TestDeleteProductById()
    {
        // Arrange
        var productId = 1;

        // Act
        var response = await DeleteWithLoggingAsync(Endpoints.Products.ById(productId));

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var deletedProduct = await GetResponseAsync<ProductResponse>(response);
        
        Assert.That(deletedProduct.IsDeleted, Is.True, "Product should be marked as deleted");
        
        TestContext.WriteLine($"Deleted product {productId}: {deletedProduct.Title}");
    }
}
