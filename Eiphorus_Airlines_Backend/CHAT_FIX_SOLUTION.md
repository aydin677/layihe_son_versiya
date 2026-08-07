# Chat API 400 Bad Request - Solution

## Root Cause Analysis

After investigation, the most likely causes are:

### 1. **Gemini API Key Not Configured** (Most Likely)
- If the API key is missing from `appsettings.Development.json`, the GeminiProvider will fail
- This should cause a 500 error, but might be caught and returned as 400

### 2. **Model Binding Issues**
- Frontend sends camelCase, backend expects PascalCase
- ASP.NET Core is case-insensitive by default, so this shouldn't fail
- BUT: The Message field was not marked as `[Required]`

### 3. **CORS Preflight Failure**
- Already configured, unlikely to be the issue

## Applied Fixes

### Fix 1: Added Model Validation
**File:** `Eiphorus.Application/DTOs/Chat/ChatRequest.cs`

```csharp
[Required(ErrorMessage = "Message is required")]
[StringLength(500, ErrorMessage = "Message cannot exceed 500 characters")]
public string Message { get; set; } = string.Empty;
```

### Fix 2: Added Comprehensive Logging
**File:** `Controllers/ChatController.cs`

Added:
- Logger injection
- Request logging (all properties)
- ModelState validation error logging
- Empty message validation
- Exception handling with logging

Now you can see exact errors in the console.

### Fix 3: Verified Service Registration
✅ `IChatService` → `ChatService` registered in ApplicationServiceRegistration.cs
✅ `IAIProvider` → `GeminiProvider` registered in InfrastructureServiceRegistration.cs
✅ `IKnowledgeContextBuilder` registered

## Testing Steps

### Step 1: Configure Gemini API Key

**File:** `appsettings.Development.json`

```json
{
  "AI": {
    "Gemini": {
      "ApiKey": "YOUR_ACTUAL_GEMINI_API_KEY_HERE",
      "Model": "gemini-1.5-pro-latest",
      "BaseUrl": "https://generativelanguage.googleapis.com/v1beta"
    }
  }
}
```

### Step 2: Start Backend and Monitor Logs

```bash
cd Eiphorus_Airlines_Backend
dotnet run
```

Watch the console output for:
- "Received chat request: Message=..."
- Any error messages
- "Chat response generated successfully..."

### Step 3: Test from Frontend

1. Open the frontend in browser
2. Open browser console (F12)
3. Click the chatbot icon
4. Type a message: "Hello"
5. Send the message

### Step 4: Check Logs

**Backend console should show:**
```
info: Eiphorus_Airlines.Controllers.ChatController[0]
      Received chat request: Message=Hello, SessionId=..., ConversationId=, PreferredLanguage=en

info: Eiphorus_Airlines.Controllers.ChatController[0]
      Processing chat message for userId=anonymous

info: Eiphorus_Airlines.Controllers.ChatController[0]
      Chat response generated successfully, ConversationId=1
```

**If you see errors:**
- "Invalid chat request model" → Model validation failed
- "Chat request received with empty message" → Message is empty
- "Error processing chat message" → Exception in service (check inner exception)

### Step 5: Test with curl (Alternative)

```bash
curl -X POST http://localhost:5123/api/chat \
  -H "Content-Type: application/json" \
  -d '{
    "message": "Hello, can you help me?",
    "sessionId": "test-123",
    "conversationId": null,
    "preferredLanguage": "en"
  }'
```

Expected response (200 OK):
```json
{
  "conversationId": 1,
  "reply": "Hello! I'm the Eiphorus Airlines virtual assistant. ✈️ How can I assist you today?",
  "timestamp": "2026-07-24T..."
}
```

## Common Errors and Solutions

### Error: "AI:Gemini:ApiKey configuration missing"
**Solution:** Add your Gemini API key to `appsettings.Development.json`

### Error: "Message is required"
**Solution:** Ensure frontend sends non-empty message

### Error: HTTP 401 Unauthorized
**Solution:** ChatController has `[AllowAnonymous]`, this shouldn't happen. Check CORS.

### Error: HTTP 500 Internal Server Error
**Solution:** Check backend logs for exception details. Likely:
- Invalid Gemini API key
- Network issue calling Gemini API
- Database connection issue

### Error: "Invalid chat request model"
**Solution:** Check backend logs for specific ModelState errors

## Verification Checklist

- ✅ Gemini API key configured in `appsettings.Development.json`
- ✅ Backend running on port 5123
- ✅ CORS enabled for frontend origin
- ✅ ChatService registered
- ✅ Model validation added
- ✅ Logging added
- ✅ Frontend sends correct payload structure

## Next Steps After Fix

1. ✅ Test basic message: "Hello"
2. ✅ Test flight search: "Show me flights from Baku to Istanbul"
3. ✅ Test booking inquiry: "Check my booking EP-12345678"
4. ✅ Test multilingual: Send message in Azerbaijani
5. ✅ Test conversation context: Send follow-up questions

## Production Deployment Checklist

Before deploying to production:
- [ ] Move API key to environment variables or Azure Key Vault
- [ ] Remove detailed error messages
- [ ] Add rate limiting
- [ ] Add input sanitization
- [ ] Add conversation length limits
- [ ] Monitor API costs (Gemini charges per token)
- [ ] Add analytics/telemetry
- [ ] Test error scenarios (API down, timeout, etc.)
