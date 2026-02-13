namespace PlaywrightApiTest.Constants;

/// <summary>
/// Centralized API endpoint constants.
/// Prevents typos, enables refactoring, and provides API documentation in code.
/// </summary>
public static class Endpoints
{
    /// <summary>
    /// Authentication endpoints.
    /// </summary>
    public static class Auth
    {
        /// <summary>
        /// POST - Login with username and password.
        /// </summary>
        public const string Login = "/auth/login";

        /// <summary>
        /// GET - Get current authenticated user info.
        /// </summary>
        public const string Me = "/auth/me";

        /// <summary>
        /// POST - Refresh access token using refresh token.
        /// </summary>
        public const string Refresh = "/auth/refresh";
    }

    /// <summary>
    /// User management endpoints.
    /// </summary>
    public static class Users
    {
        /// <summary>
        /// GET - Get all users (paginated).
        /// </summary>
        public const string Base = "/users";

        /// <summary>
        /// GET - Get user by ID.
        /// </summary>
        /// <param name="id">The user ID</param>
        public static string ById(int id) => $"/users/{id}";

        /// <summary>
        /// GET - Search users by query string.
        /// </summary>
        /// <param name="query">The search query</param>
        public static string Search(string query) => $"/users/search?q={query}";
    }

    /// <summary>
    /// Product management endpoints.
    /// </summary>
    public static class Products
    {
        /// <summary>
        /// GET - Get all products (paginated).
        /// </summary>
        public const string Base = "/products";

        /// <summary>
        /// POST - Add a new product.
        /// </summary>
        public const string Add = "/products/add";

        /// <summary>
        /// GET - Get all product categories.
        /// </summary>
        public const string Categories = "/products/categories";

        /// <summary>
        /// GET - Get product by ID.
        /// PUT - Update product by ID.
        /// DELETE - Delete product by ID.
        /// </summary>
        /// <param name="id">The product ID</param>
        public static string ById(int id) => $"/products/{id}";

        /// <summary>
        /// GET - Get products by category.
        /// </summary>
        /// <param name="category">The category name</param>
        public static string ByCategory(string category) => $"/products/category/{category}";

        /// <summary>
        /// GET - Search products by query string.
        /// </summary>
        /// <param name="query">The search query</param>
        public static string Search(string query) => $"/products/search?q={query}";
    }
}
