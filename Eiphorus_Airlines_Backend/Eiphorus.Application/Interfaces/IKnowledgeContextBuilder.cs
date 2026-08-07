namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Builds dynamic knowledge context from the database for AI chatbot.
/// Fetches real-time data: flights, airports, policies, user bookings, etc.
/// </summary>
public interface IKnowledgeContextBuilder
{
    /// <summary>
    /// Builds a comprehensive knowledge context for the AI.
    /// Includes: airline info, available routes, baggage policy, cancellation policy, check-in rules.
    /// If userId is provided, also includes user's bookings.
    /// </summary>
    /// <param name="userId">Optional user ID for personalized context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Formatted knowledge context string.</returns>
    Task<string> BuildKnowledgeContextAsync(string? userId, CancellationToken cancellationToken = default);
}
