# Test Chat API - Instructions

## ✅ Fixes Applied

1. ✅ Added comprehensive logging to ChatController
2. ✅ Added model validation to ChatRequest
3. ✅ Added defensive null-checking in KnowledgeContextBuilder
4. ✅ Added try-catch blocks around flight and booking formatting
5. ✅ Added API key format validation in GeminiProvider
6. ✅ Added all required Gemini configuration fields

## 🧪 Testing Steps

### Step 1: Start the Backend

```powershell
cd Eiphorus_Airlines_Backend
dotnet run
```

Watch the console output. You should see:
```
info: Gemini AI Provider initialized with model: gemini-1.5-pro-latest
```

If you see an error about the API key, check Step 2.

### Step 2: Verify API Key

Your current API key in `appsettings.Development.json`:
```
AIzaSyAb8RN6LWWrytjuruAZwBQG-L0vjRHk5mHdy6jJFzEHegOacQMg
```

**If this is NOT your real API key:**
1. Go to https://makersuite.google.com/app/apikey
2. Create a new API key
3. Copy it
4. Paste it into `appsettings.Development.json` at `AI:Gemini:ApiKey`

### Step 3: Send Test Message

Open a new PowerShell window and run:

```powershell
$body = @{
    message = "Salam"
    sessionId = "test-session-123"
    conversationId = $null
    preferredLanguage = "az"
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5123/api/chat" `
    -Method POST `
    -Body $body `
    -ContentType "application/json"
```

### Step 4: Check Backend Console

**✅ Success - You should see:**
```
info: Received chat request: Message=Salam, SessionId=test-session-123, ...
info: Processing chat message for userId=anonymous
info: Building knowledge context for user anonymous
info: Fetching system settings
info: Fetching airports
info: Fetching upcoming flights from database
info: Found 10 scheduled and 0 delayed flights
info: Added 10 flights to knowledge context
info: Built knowledge context (5234 characters) for user anonymous
info: Generating AI response for conversation 1 with 0 history messages
info: Sending request to Gemini API with 4 messages
info: Received response from Gemini API (123 chars)
info: Successfully generated AI response for conversation 1
info: Chat response generated successfully, ConversationId=1
```

And the PowerShell should return:
```json
{
    "conversationId": 1,
    "reply": "Salam! Mən Eiphorus Airlines virtual köməkçisiyəm. ✈️ Sizə necə kömək edə bilərəm?",
    "language": "az",
    "history": [...]
}
```

**❌ If you see errors:**

### Error: "Gemini API key doesn't match expected format"
**Cause:** Your API key may be invalid.  
**Solution:** Get a new API key from https://makersuite.google.com/app/apikey

### Error: "HTTP error while calling Gemini API - 400"
**Cause:** Invalid API key or bad request format.  
**Solution:** 
1. Verify API key is correct
2. Check if the Gemini API is enabled for your project
3. Try a different model: change `Model` to `gemini-1.5-flash-latest`

### Error: "HTTP error while calling Gemini API - 401"
**Cause:** Invalid or expired API key.  
**Solution:** Generate a new API key.

### Error: "HTTP error while calling Gemini API - 429"
**Cause:** Rate limit exceeded or quota exhausted.  
**Solution:** Wait a few minutes or check your Google Cloud quota.

### Error: "HTTP error while calling Gemini API - 403"
**Cause:** API not enabled for your project.  
**Solution:** 
1. Go to https://console.cloud.google.com/
2. Enable the "Generative Language API"
3. Try again

### Error: "Object reference not set to an instance of an object"
**Cause:** Navigation property not loaded.  
**Already Fixed:** Added null-coalescing operators throughout KnowledgeContextBuilder.

### Error: "Error building knowledge context"
**Cause:** Database query failed.  
**Solution:** Check the exception details in the log. Likely database connection issue.

## 🔍 If Still Getting 500 Error

If you're still getting HTTP 500, check the backend console for the EXACT exception message and stack trace. The logs now show:

1. Where the exception occurred
2. What was being processed
3. Full exception details

Copy the error message and we can fix the specific issue.

## 📋 What Was Fixed

1. **ChatController**: Added logging and try-catch
2. **ChatRequest**: Added [Required] validation
3. **KnowledgeContextBuilder**: 
   - Added null-safe navigation property access
   - Added try-catch around flight formatting
   - Added try-catch around booking formatting
   - Added logging at each step
4. **GeminiProvider**:
   - Added API key format validation
   - Added warning for non-standard key format
   - Better error messages

## 🚀 Next Steps After Success

Once you get HTTP 200 with a valid response:

1. Test from frontend (click chatbot icon)
2. Test multilingual: "Hello", "Привет"
3. Test flight search: "Show me flights to Istanbul"
4. Test booking inquiry: "Check my booking"
5. Test conversation context with follow-up questions

---

**Current Status:** ✅ Code is ready. Now test and check logs for any runtime errors.
