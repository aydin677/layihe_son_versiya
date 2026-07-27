namespace Eiphorus.Application.DTOs.Common;

/// <summary>
/// Standardized API response wrapper for all endpoints.
/// Provides consistent structure for success and error responses.
/// </summary>
/// <typeparam name="T">The type of data being returned</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// Indicates whether the request was successful.
    /// true = Success (HTTP 200, 201)
    /// false = Error (HTTP 400, 500)
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Human-readable message describing the result.
    /// Examples: "Flights found", "No flights found", "Something went wrong"
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// The actual response data. Can be null for errors or empty results.
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Creates a successful response with data.
    /// </summary>
    public static ApiResponse<T> SuccessResponse(T data, string message = "Success")
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message,
            Data = data
        };
    }

    /// <summary>
    /// Creates a successful response with no data (e.g., empty search results).
    /// </summary>
    public static ApiResponse<T> SuccessResponse(string message)
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message,
            Data = default
        };
    }

    /// <summary>
    /// Creates an error response.
    /// </summary>
    public static ApiResponse<T> ErrorResponse(string message)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Data = default
        };
    }
}
