using Eiphorus.Application.DTOs.Chat;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Eiphorus Airlines chatbot API.
/// Home sayfası (floating) ve 24/7 Support sayfası (full-screen) bu controller'ı kullanır.
/// Anonim ve kimlik doğrulanmış kullanıcıları destekler.
/// AllowAnonymous: giriş yapmadan da kullanılabilir.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(IChatService chatService, ILogger<ChatController> logger)
    {
        _chatService = chatService;
        _logger = logger;
    }

    /// <summary>
    /// Chatbot'a mesaj gönder ve yanıt al.
    /// POST /api/chat
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendMessage(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        // Log incoming request for debugging
        _logger.LogInformation("Received chat request: Message={Message}, SessionId={SessionId}, ConversationId={ConversationId}, PreferredLanguage={PreferredLanguage}",
            request.Message, request.SessionId, request.ConversationId, request.PreferredLanguage);

        // Validate model
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Invalid chat request model: {Errors}",
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return BadRequest(ModelState);
        }

        // Validate required field
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            _logger.LogWarning("Chat request received with empty message");
            return BadRequest(new { error = "Message is required" });
        }

        try
        {
            // Kimlik doğrulanmış kullanıcı varsa ID al, anonim kullanıcıda null
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            _logger.LogInformation("Processing chat message for userId={UserId}", userId ?? "anonymous");

            var response = await _chatService.SendMessageAsync(request, userId, cancellationToken);
            
            _logger.LogInformation("Chat response generated successfully, ConversationId={ConversationId}", response.ConversationId);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Konuşma geçmişini getir.
    /// GET /api/chat/{conversationId}/history
    /// </summary>
    [HttpGet("{conversationId:int}/history")]
    [ProducesResponseType(typeof(IEnumerable<ChatMessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(
        int conversationId,
        CancellationToken cancellationToken)
    {
        var history = await _chatService.GetHistoryAsync(conversationId, cancellationToken);
        return Ok(history);
    }
}
