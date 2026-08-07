namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Provider-independent AI interface.
/// Supports multiple AI providers (Gemini, OpenAI, Claude, Grok, etc.).
/// </summary>
public interface IAIProvider
{
    /// <summary>
    /// Sends a prompt to the AI provider and returns the response.
    /// </summary>
    /// <param name="systemPrompt">System instructions for the AI (role, rules, context).</param>
    /// <param name="conversationHistory">Previous messages in the conversation (role, content).</param>
    /// <param name="userMessage">Current user message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>AI-generated response.</returns>
    Task<string> GenerateResponseAsync(
        string systemPrompt,
        List<(string role, string content)> conversationHistory,
        string userMessage,
        CancellationToken cancellationToken = default);
}
