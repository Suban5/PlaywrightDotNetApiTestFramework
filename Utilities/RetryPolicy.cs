using NUnit.Framework;

namespace PlaywrightApiTest.Utilities;

/// <summary>
/// Provides retry functionality for handling transient failures in API tests.
/// </summary>
public static class RetryPolicy
{
    /// <summary>
    /// Default number of retry attempts.
    /// </summary>
    public const int DefaultMaxRetries = 3;

    /// <summary>
    /// Default initial delay between retries in milliseconds.
    /// </summary>
    public const int DefaultDelayMs = 1000;

    /// <summary>
    /// Executes an async operation with retry logic and exponential backoff.
    /// </summary>
    /// <typeparam name="T">The return type of the operation</typeparam>
    /// <param name="action">The async operation to execute</param>
    /// <param name="maxRetries">Maximum number of retry attempts (default: 3)</param>
    /// <param name="delayMs">Initial delay between retries in ms (default: 1000)</param>
    /// <param name="useExponentialBackoff">Whether to use exponential backoff (default: true)</param>
    /// <param name="shouldRetry">Optional predicate to determine if retry should occur based on exception</param>
    /// <returns>The result of the operation</returns>
    public static async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> action,
        int maxRetries = DefaultMaxRetries,
        int delayMs = DefaultDelayMs,
        bool useExponentialBackoff = true,
        Func<Exception, bool>? shouldRetry = null)
    {
        shouldRetry ??= IsTransientException;

        Exception? lastException = null;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await action();
            }
            catch (Exception ex) when (attempt < maxRetries && shouldRetry(ex))
            {
                lastException = ex;
                var delay = useExponentialBackoff ? delayMs * attempt : delayMs;

                TestContext.WriteLine($"");
                TestContext.WriteLine($"⟳ Retry {attempt}/{maxRetries - 1}: {ex.GetType().Name} - {ex.Message}");
                TestContext.WriteLine($"  Waiting {delay}ms before next attempt...");

                await Task.Delay(delay);
            }
        }

        // Final attempt - let exception propagate
        try
        {
            return await action();
        }
        catch (Exception ex)
        {
            TestContext.WriteLine($"");
            TestContext.WriteLine($"✗ All {maxRetries} attempts failed. Last error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Executes an async operation (no return value) with retry logic and exponential backoff.
    /// </summary>
    /// <param name="action">The async operation to execute</param>
    /// <param name="maxRetries">Maximum number of retry attempts (default: 3)</param>
    /// <param name="delayMs">Initial delay between retries in ms (default: 1000)</param>
    /// <param name="useExponentialBackoff">Whether to use exponential backoff (default: true)</param>
    /// <param name="shouldRetry">Optional predicate to determine if retry should occur based on exception</param>
    public static async Task ExecuteWithRetryAsync(
        Func<Task> action,
        int maxRetries = DefaultMaxRetries,
        int delayMs = DefaultDelayMs,
        bool useExponentialBackoff = true,
        Func<Exception, bool>? shouldRetry = null)
    {
        await ExecuteWithRetryAsync(
            async () =>
            {
                await action();
                return true; // Dummy return value
            },
            maxRetries,
            delayMs,
            useExponentialBackoff,
            shouldRetry);
    }

    /// <summary>
    /// Determines if an exception is transient and should be retried.
    /// </summary>
    private static bool IsTransientException(Exception ex)
    {
        // Common transient exceptions that warrant retry
        return ex is HttpRequestException
            || ex is TaskCanceledException
            || ex is TimeoutException
            || ex is System.Net.Sockets.SocketException
            || ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("connection", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("network", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Creates a custom retry predicate that also retries on specific HTTP status codes.
    /// </summary>
    /// <param name="retryableStatusCodes">HTTP status codes that should trigger a retry (e.g., 502, 503, 504)</param>
    /// <returns>A predicate function for use with ExecuteWithRetryAsync</returns>
    public static Func<Exception, bool> RetryOnStatusCodes(params int[] retryableStatusCodes)
    {
        return ex =>
        {
            // First check if it's a transient exception
            if (IsTransientException(ex))
                return true;

            // Check if the exception message contains any of the retryable status codes
            foreach (var statusCode in retryableStatusCodes)
            {
                if (ex.Message.Contains(statusCode.ToString()))
                    return true;
            }

            return false;
        };
    }
}

/// <summary>
/// Configuration options for retry behavior.
/// </summary>
public class RetryOptions
{
    /// <summary>
    /// Maximum number of retry attempts.
    /// </summary>
    public int MaxRetries { get; set; } = RetryPolicy.DefaultMaxRetries;

    /// <summary>
    /// Initial delay between retries in milliseconds.
    /// </summary>
    public int DelayMs { get; set; } = RetryPolicy.DefaultDelayMs;

    /// <summary>
    /// Whether to use exponential backoff for delays.
    /// </summary>
    public bool UseExponentialBackoff { get; set; } = true;

    /// <summary>
    /// Default retry options.
    /// </summary>
    public static RetryOptions Default => new();

    /// <summary>
    /// No retry - execute only once.
    /// </summary>
    public static RetryOptions NoRetry => new() { MaxRetries = 1 };

    /// <summary>
    /// Aggressive retry - more attempts with shorter delays.
    /// </summary>
    public static RetryOptions Aggressive => new() { MaxRetries = 5, DelayMs = 500 };
}
