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

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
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
        // Kimlik doğrulanmış kullanıcı varsa ID al, anonim kullanıcıda null
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var response = await _chatService.SendMessageAsync(request, userId, cancellationToken);
        return Ok(response);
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
