# Contact Form Implementation - Complete

## Overview

The Contact Us section on `home.html` has been fully implemented with authentication-based behavior and email functionality.

## Features Implemented

### 1. Guest Users (Not Logged In)

**Behavior:**
- All fields are completely non-editable (read-only)
- Clicking any field or the "Send Message" button shows a localized validation message
- Form cannot be submitted

**Validation Message:**
- **AZ:** Mesaj göndərmək üçün hesabınıza daxil olmalısınız.
- **EN:** You must be signed in to send a message.
- **RU:** Чтобы отправить сообщение, необходимо войти в свою учетную запись.

**Implementation:**
```javascript
// All fields set to readOnly
fullNameInput.readOnly = true;
emailInput.readOnly = true;
subjectInput.readOnly = true;
messageInput.readOnly = true;

// Click handler shows localized message
field.addEventListener("click", showMustSignInMessage);
```

---

### 2. Logged-In Users

**Auto-Fill (Read-Only):**
- **Full Name:** Automatically filled with `firstName + lastName`
- **Email Address:** Automatically filled with user's email
- Both fields are read-only and cannot be edited

**Editable Fields:**

**Subject:**
- Maximum 30 characters
- No other restrictions
- Character limit enforced with `maxlength` attribute

**Message:**
- Maximum 200 characters
- No other restrictions
- Character limit enforced with `maxlength` attribute
- Real-time character counter shows: `current/200`
- Counter turns red when < 20 characters remaining

**Implementation:**
```javascript
// Auto-fill user data
fullNameInput.value = `${currentUser.firstName} ${currentUser.lastName}`;
fullNameInput.readOnly = true;

emailInput.value = currentUser.email;
emailInput.readOnly = true;

// Set limits
subjectInput.setAttribute("maxlength", 30);
messageInput.setAttribute("maxlength", 200);
```

---

### 3. Email Sending

**Backend Flow:**
1. Message saved to database (`ContactMessage` table)
2. Email sent to: `eiphorus.airlines@gmail.com`
3. Email contains:
   - From (user's full name)
   - Email (user's email address)
   - Subject
   - Message
   - Timestamp

**Email Template:**
- Professional HTML email with gradient header
- Clean field layout with labels
- Automatically escapes HTML to prevent injection
- Includes submission timestamp (UTC)

**Error Handling:**
- Email failure does NOT block form submission
- Message is already saved to database before email attempt
- User sees success modal even if email fails (message is still recorded)

---

### 4. Success Modal

**Design:**
- Centered modal with blurred background
- White card with rounded corners
- Shadow for depth
- Smooth fade-in and slide-up animations

**Content:**
- Success icon: `assets/images/icons/booking-success.png` (80x80px)
- Two lines of localized text
- "OK" button with gradient styling

**Localized Messages:**

**Azerbaijani (AZ):**
```
Mesajınız uğurla eiphorus.airlines@gmail.com e-poçt ünvanına göndərildi.
Sizinlə qısa zamanda əlaqə saxlanılacaq.
```

**English (EN):**
```
Your message has been successfully sent to eiphorus.airlines@gmail.com.
We will contact you as soon as possible.
```

**Russian (RU):**
```
Ваше сообщение успешно отправлено на адрес электронной почты eiphorus.airlines@gmail.com.
Мы свяжемся с вами в ближайшее время.
```

**Behavior:**
- Modal closes when clicking "OK" button
- Modal closes when clicking outside the modal (on overlay)
- Form is cleared (subject and message fields)
- Submit button re-enabled after modal appears

---

## Files Modified/Created

### Frontend

**Created:**
- `scripts/components_of_home/contact.js` - Contact form logic

**Modified:**
- `data/languages/az/components_of_home/contact.json` - Added new translation keys
- `data/languages/en/components_of_home/contact.json` - Added new translation keys
- `data/languages/ru/components_of_home/contact.json` - Added new translation keys

**Translation Keys Added:**
```json
{
  "contact_must_sign_in": "...",
  "contact_success_line1": "...",
  "contact_success_line2": "..."
}
```

### Backend

**Modified:**
- `Eiphorus.Application/Services/ContactService.cs`
  - Added email sending functionality
  - Added HTML email template
  - Added error handling for email failures

---

## API Endpoint

**POST** `/api/contact`

**Headers:**
```
Authorization: Bearer {accessToken}
Content-Type: application/json
```

**Request Body:**
```json
{
  "fullName": "John Doe",
  "email": "john@example.com",
  "subject": "Question about flights",
  "message": "I would like to know..."
}
```

**Response (Success):**
```json
{
  "message": "Your message has been received. We will get back to you shortly."
}
```

**Status Codes:**
- `200 OK` - Message received and saved
- `400 Bad Request` - Validation error
- `401 Unauthorized` - No valid token (guest user trying to access)

---

## User Flows

### Flow 1: Guest User Attempts to Send Message

```
1. User not logged in
2. User visits home.html and scrolls to Contact section
3. All fields are greyed out (read-only)
4. User clicks on any field
   → Red banner appears: "You must be signed in to send a message."
   → Banner auto-disappears after 5 seconds
5. User clicks "Send Message" button
   → Same banner appears again
```

### Flow 2: Logged-In User Sends Message

```
1. User logged in
2. User visits home.html and scrolls to Contact section
3. Full Name and Email are pre-filled (read-only)
4. User enters subject (max 30 chars)
5. User enters message (max 200 chars)
   → Character counter updates: "150/200"
6. User clicks "Send Message"
   → Button disabled
   → API call sent
7. Success!
   → Subject and message fields cleared
   → Success modal appears with blurred background
   → Success icon + localized message shown
8. User clicks "OK" or outside modal
   → Modal closes
   → Form ready for new message
```

---

## Validation Rules

### Guest Users
- ✅ All fields non-editable
- ✅ Validation message on any interaction
- ✅ Form submission blocked

### Logged-In Users
- ✅ Full Name: Auto-filled, read-only
- ✅ Email: Auto-filled, read-only
- ✅ Subject: Max 30 characters
- ✅ Message: Max 200 characters
- ✅ Subject and Message: Must not be empty

---

## Styling

All styling is inline (in JavaScript) to avoid modifying existing CSS:
- Auth message: Red background, rounded corners
- Character counter: Right-aligned, turns red when < 20 remaining
- Success overlay: Fixed position, backdrop blur
- Success modal: White card, rounded corners, shadow, animations

**Animations:**
- Overlay: Fade in (0.3s)
- Modal: Slide up + fade in (0.3s)
- Button hover: Scale (1.05x)

---

## Security

### Authentication
- Token checked via `/api/auth/profile` endpoint
- Guest users cannot submit (enforced on frontend and backend)
- All requests require valid JWT token

### Input Sanitization
- Subject: Max 30 characters (enforced)
- Message: Max 200 characters (enforced)
- Backend trims all inputs
- Email template escapes HTML to prevent XSS

### Email Security
- HTML entities encoded (`WebUtility.HtmlEncode`)
- SMTP credentials from environment variables
- Email failure doesn't expose errors to user

---

## Testing Scenarios

### Test 1: Guest User
```
1. Log out (clear localStorage)
2. Visit home.html
3. Scroll to Contact section
4. Verify: All fields are read-only
5. Click on "Full Name" field
6. Verify: Red banner appears with localized message
7. Click "Send Message"
8. Verify: Same banner appears
```

### Test 2: Logged-In User (Successful Send)
```
1. Log in as test user
2. Visit home.html
3. Scroll to Contact section
4. Verify: Name and email are pre-filled
5. Enter subject: "Test Subject"
6. Enter message: "This is a test message."
7. Click "Send Message"
8. Verify: Success modal appears with icon
9. Verify: Localized success message shown
10. Click "OK"
11. Verify: Modal closes, form cleared
12. Check email: eiphorus.airlines@gmail.com
13. Verify: Email received with contact details
```

### Test 3: Character Limits
```
1. Log in
2. Enter 31 characters in Subject
3. Verify: Only 30 characters accepted
4. Enter 201 characters in Message
5. Verify: Only 200 characters accepted
6. Verify: Counter shows "200/200" in red
```

### Test 4: Language Switching
```
1. Log in
2. Scroll to Contact
3. Click language: AZ
4. Click "Full Name"
5. Verify: Message in Azerbaijani
6. Change language to RU
7. Click "Full Name"
8. Verify: Message in Russian
```

---

## Summary

✅ Guest users see validation message (localized)  
✅ Logged-in users have auto-filled name/email (read-only)  
✅ Subject: 30 character limit  
✅ Message: 200 character limit with counter  
✅ Email sent to eiphorus.airlines@gmail.com  
✅ Success modal with icon and localized message  
✅ No changes to existing design or layout  
✅ All functionality working as specified  

**Status:** COMPLETE ✅
