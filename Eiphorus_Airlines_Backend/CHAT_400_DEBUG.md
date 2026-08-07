# Chat API 400 Bad Request - Debug Analysis

## Frontend Payload (from chatbot.js line 81-87)

```javascript
body: JSON.stringify({
    message,                    // ✅ lowercase
    sessionId: getSessionId(),  // ✅ camelCase
    conversationId: conversationId ?? null,  // ✅ camelCase
    preferredLanguage: lang     // ✅ camelCase
})
```

## Backend DTO (ChatRequest.cs)

```csharp
public class ChatRequest
{
    public string? SessionId { get; set; }         // PascalCase
    public int? ConversationId { get; set; }       // PascalCase
    public string Message { get; set; }            // PascalCase - REQUIRED
    public string? PreferredLanguage { get; set; } // PascalCase
}
```

## Analysis

ASP.NET Core's default JSON model binder is **case-insensitive** by default, so:
- `message` → `Message` ✅ Should work
- `sessionId` → `SessionId` ✅ Should work
- `conversationId` → `ConversationId` ✅ Should work
- `preferredLanguage` → `PreferredLanguage` ✅ Should work

**The mismatch should NOT cause 400.**

## Possible Causes

1. ✅ **CORS issue** - Already configured with `AllowAnyHeader()` and `AllowAnyMethod()`
2. ⚠️ **Content-Type mismatch** - Frontend sends `application/json`, backend expects `[FromBody]`
3. ⚠️ **Empty message** - If message is empty string, validation might fail
4. ⚠️ **API endpoint URL** - Frontend uses `http://localhost:5123/api/chat`, check if backend runs on port 5123
5. ⚠️ **Model binding failure** - Check if JSON deserializes correctly

## Added Fixes

1. ✅ Added `[Required]` and `[StringLength(500)]` to Message property
2. ✅ Added comprehensive logging in ChatController:
   - Log incoming request with all properties
   - Log ModelState errors
   - Log empty message errors
   - Log exceptions

## Next Steps

1. Start the backend and monitor logs
2. Open browser console, send a test message
3. Check backend console for logged errors
4. Identify exact validation failure
5. Fix based on logs

## Test Payload

Try this via Postman or curl:

```bash
curl -X POST http://localhost:5123/api/chat \
  -H "Content-Type: application/json" \
  -d '{
    "message": "Hello",
    "sessionId": "test-session-123",
    "conversationId": null,
    "preferredLanguage": "en"
  }'
```

Expected: 200 OK (if Gemini API key is configured)
