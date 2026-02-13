using System.Text.Json.Serialization;

namespace PlaywrightApiTest.Models.Responses;

/// <summary>
/// Response model for a single product.
/// </summary>
public record ProductResponse
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    [JsonPropertyName("price")]
    public decimal Price { get; init; }

    [JsonPropertyName("discountPercentage")]
    public decimal DiscountPercentage { get; init; }

    [JsonPropertyName("rating")]
    public decimal Rating { get; init; }

    [JsonPropertyName("stock")]
    public int Stock { get; init; }

    [JsonPropertyName("brand")]
    public string Brand { get; init; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; init; } = string.Empty;

    [JsonPropertyName("thumbnail")]
    public string Thumbnail { get; init; } = string.Empty;

    [JsonPropertyName("images")]
    public List<string> Images { get; init; } = new();

    [JsonPropertyName("isDeleted")]
    public bool? IsDeleted { get; init; }

    [JsonPropertyName("deletedOn")]
    public string? DeletedOn { get; init; }
}

/// <summary>
/// Response model for paginated product list.
/// </summary>
public record ProductListResponse
{
    [JsonPropertyName("products")]
    public List<ProductResponse> Products { get; init; } = new();

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("skip")]
    public int Skip { get; init; }

    [JsonPropertyName("limit")]
    public int Limit { get; init; }
}

/// <summary>
/// Response model for product category.
/// </summary>
public record CategoryResponse
{
    [JsonPropertyName("slug")]
    public string Slug { get; init; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;
}
