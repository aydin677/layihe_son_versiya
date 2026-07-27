# Flight Search Result Handling - Testing Guide

## Overview

The Flight Search API now returns **standardized responses** for all three scenarios:
1. ✅ **Flights Found** - Success with data
2. ✅ **No Flights Found** - Success with empty data (not an error!)
3. ✅ **System Error** - Error response

---

## API Response Structure

All endpoints now return this consistent format:

```json
{
  "success": boolean,
  "message": string,
  "data": object | array | null
}
```

### Response Types

| Scenario | HTTP Status | success | message | data |
|----------|-------------|---------|---------|------|
| Flights Found | 200 OK | true | "Flights found" | FlightResponse[] |
| No Flights Found | 200 OK | true | "No flights found" | [] (empty array) |
| Validation Error | 400 Bad Request | false | Error description | null |
| System Error | 500 Internal Server Error | false | "Something went wrong..." | null |

---

## Testing Scenarios in Swagger

### Prerequisites

1. Start the API:
```powershell
cd c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend
dotnet run --project Eiphorus_Airlines.csproj
```

2. Open Swagger UI:
```
https://localhost:7001/swagger
```

3. Navigate to **Flights** section

---

## Scenario 1: Flights Found ✅

### Test Case: GYD → IST (Flights Exist)

**Endpoint:** `POST /api/Flights/search`

**Request Body:**
```json
{
  "tripType": "round-trip",
  "fromCode": "GYD",
  "toCode": "IST",
  "departureDate": "2026-08-15",
  "returnDate": "2026-08-22",
  "passengers": 2,
  "travelClass": "Economy"
}
```

**Expected Response:**
```json
{
  "success": true,
  "message": "Flights found",
  "data": [
    {
      "id": 1,
      "airline": "Eiphorus Airlines",
      "flightNumber": "EA201",
      "flightDate": "0001-01-01",
      "route": {
        "from": "GYD",
        "to": "IST"
      },
      "schedule": {
        "departureTime": "07:30:00",
        "arrivalTime": "09:55:00",
        "durationMinutes": 145
      },
      "prices": {
        "currency": "USD",
        "economy": 179,
        "premiumEconomy": null,
        "business": null,
        "first": null
      },
      "aircraft": "Airbus A320",
      "stops": 1,
      "status": "Scheduled",
      "selectedClassPrice": 179,
      "availableSeats": 0,
      "totalSeats": 0
    },
    {
      "id": 2,
      "flightNumber": "EA203",
      "...": "..."
    },
    {
      "id": 3,
      "flightNumber": "EA205",
      "...": "..."
    }
  ]
}
```

**Verification:**
- ✅ HTTP Status: **200 OK**
- ✅ `success`: **true**
- ✅ `message`: **"Flights found"**
- ✅ `data`: Array with 3 flights (EA201, EA203, EA205)
- ✅ All flights have GYD → IST route
- ✅ All flights have Economy pricing

---

## Scenario 2: No Flights Found ✅

### Test Case 1: GYD → JFK (Route Does Not Exist)

**Endpoint:** `POST /api/Flights/search`

**Request Body:**
```json
{
  "tripType": "one-way",
  "fromCode": "GYD",
  "toCode": "JFK",
  "departureDate": "2026-08-15",
  "passengers": 1,
  "travelClass": "Economy"
}
```

**Expected Response:**
```json
{
  "success": true,
  "message": "No flights found",
  "data": []
}
```

**Verification:**
- ✅ HTTP Status: **200 OK** (not 404!)
- ✅ `success`: **true** (this is a successful search)
- ✅ `message`: **"No flights found"**
- ✅ `data`: **Empty array** `[]`

**Why This Is Correct:**
- The search request was **valid**
- The API successfully searched the database
- No matching flights exist (not an error)
- Frontend will show "No flights found" message

---

### Test Case 2: GYD → DXB with First Class (No First Class on this route)

**Request Body:**
```json
{
  "tripType": "one-way",
  "fromCode": "GYD",
  "toCode": "DXB",
  "departureDate": "2026-08-15",
  "passengers": 1,
  "travelClass": "Economy"
}
```

Change `travelClass` to see different results:
- `"Economy"` → Should find flights (EA303 has Economy pricing)
- `"Business"` → Should find flights (EA305 has Business pricing)
- `"First"` → Should find flights (EA307, EA309, EA308 have First pricing)

If no flights match the criteria:
```json
{
  "success": true,
  "message": "No flights found",
  "data": []
}
```

---

### Test Case 3: Past Date

**Request Body:**
```json
{
  "tripType": "one-way",
  "fromCode": "GYD",
  "toCode": "IST",
  "departureDate": "2020-01-01",
  "passengers": 1,
  "travelClass": "Economy"
}
```

**Expected Response:**
```json
{
  "success": false,
  "message": "Departure date cannot be in the past",
  "data": null
}
```

**Verification:**
- ✅ HTTP Status: **400 Bad Request**
- ✅ `success`: **false**
- ✅ `message`: Validation error description
- ✅ `data`: **null**

---

## Scenario 3: Validation Errors (400 Bad Request)

### Test Case 1: Missing Airport Code

**Request Body:**
```json
{
  "tripType": "one-way",
  "fromCode": "",
  "toCode": "IST",
  "departureDate": "2026-08-15",
  "passengers": 1,
  "travelClass": "Economy"
}
```

**Expected Response:**
```json
{
  "success": false,
  "message": "Departure and arrival airport codes are required",
  "data": null
}
```

---

### Test Case 2: Invalid Passenger Count

**Request Body:**
```json
{
  "tripType": "one-way",
  "fromCode": "GYD",
  "toCode": "IST",
  "departureDate": "2026-08-15",
  "passengers": 15,
  "travelClass": "Economy"
}
```

**Expected Response:**
```json
{
  "success": false,
  "message": "Number of passengers must be between 1 and 9",
  "data": null
}
```

---

### Test Case 3: Invalid Cabin Class

**Request Body:**
```json
{
  "tripType": "one-way",
  "fromCode": "GYD",
  "toCode": "IST",
  "departureDate": "2026-08-15",
  "passengers": 1,
  "travelClass": "SuperLuxury"
}
```

**Expected Response:**
```json
{
  "success": false,
  "message": "Invalid travel class: SuperLuxury",
  "data": null
}
```

Valid cabin classes:
- `"Economy"`
- `"Premium Economy"` or `"PremiumEconomy"`
- `"Business"`
- `"First"`

---

## Scenario 4: System Error (500)

### Simulating System Errors

System errors occur when:
- Database connection fails
- Unexpected exception occurs
- Service layer throws unhandled exception

**Cannot easily simulate in Swagger**, but when they occur:

**Expected Response:**
```json
{
  "success": false,
  "message": "Something went wrong. Please try again later.",
  "data": null
}
```

**Verification:**
- ✅ HTTP Status: **500 Internal Server Error**
- ✅ `success`: **false**
- ✅ `message`: Generic error message (no sensitive info)
- ✅ `data`: **null**
- ✅ Error logged in application logs

---

## Testing Other Endpoints

### GET /api/Flights

**Expected Response (Flights exist):**
```json
{
  "success": true,
  "message": "14 flights retrieved",
  "data": [...]
}
```

**Expected Response (No flights):**
```json
{
  "success": true,
  "message": "No flights available",
  "data": []
}
```

---

### GET /api/Flights/{id}

**Test with existing flight (ID = 1):**

**Expected Response:**
```json
{
  "success": true,
  "message": "Flight retrieved",
  "data": {
    "id": 1,
    "flightNumber": "EA201",
    "...": "..."
  }
}
```

**Test with non-existing flight (ID = 9999):**

**Expected Response:**
```json
{
  "success": false,
  "message": "Flight with ID 9999 not found",
  "data": null
}
```

HTTP Status: **404 Not Found**

---

### GET /api/Flights/route

**Test Query Parameters:**
```
from=GYD
to=IST
date=2026-08-15
```

**Expected Response (Flights found):**
```json
{
  "success": true,
  "message": "3 flights found",
  "data": [...]
}
```

**Expected Response (No flights):**
```json
{
  "success": true,
  "message": "No flights found for this route and date",
  "data": []
}
```

---

### GET /api/Flights/{id}/availability

**Test with ID = 1, seats = 2:**

**Expected Response (Available):**
```json
{
  "success": true,
  "message": "Seats available",
  "data": {
    "available": true
  }
}
```

**Expected Response (Not Available):**
```json
{
  "success": true,
  "message": "Insufficient seats",
  "data": {
    "available": false,
    "message": "Only 0 seats available",
    "availableSeats": 0
  }
}
```

---

## Complete Test Checklist

### ✅ Scenario 1: Flights Found

- [ ] Test GYD → IST with Economy class
- [ ] Test GYD → DXB with Business class
- [ ] Test GYD → SAW with First class
- [ ] Verify `success: true`
- [ ] Verify `message: "Flights found"`
- [ ] Verify `data` contains flight array
- [ ] Verify HTTP 200 OK

### ✅ Scenario 2: No Flights Found

- [ ] Test GYD → JFK (route doesn't exist)
- [ ] Test GYD → LHR (route doesn't exist)
- [ ] Test past date (if validation doesn't catch it)
- [ ] Verify `success: true` (still success!)
- [ ] Verify `message: "No flights found"`
- [ ] Verify `data: []` (empty array)
- [ ] Verify HTTP 200 OK

### ✅ Scenario 3: Validation Errors

- [ ] Test missing fromCode
- [ ] Test missing toCode
- [ ] Test passengers < 1
- [ ] Test passengers > 9
- [ ] Test past departure date
- [ ] Test invalid cabin class
- [ ] Verify `success: false`
- [ ] Verify descriptive error message
- [ ] Verify `data: null`
- [ ] Verify HTTP 400 Bad Request

### ✅ Scenario 4: Other Endpoints

- [ ] GET /api/Flights
- [ ] GET /api/Flights/{id} (existing)
- [ ] GET /api/Flights/{id} (non-existing)
- [ ] GET /api/Flights/route
- [ ] GET /api/Flights/{id}/availability

---

## Frontend Integration Notes

### Handling Responses in JavaScript

```javascript
// Example fetch call
const response = await fetch('/api/Flights/search', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(searchRequest)
});

const result = await response.json();

// Check success
if (result.success) {
  if (result.data && result.data.length > 0) {
    // Scenario 1: Flights found
    displayFlights(result.data);
  } else {
    // Scenario 2: No flights found
    displayEmptyState({
      title: 'No flights found',
      description: "We couldn't find any flights matching your search.",
      suggestions: [
        'Try changing your travel date',
        'Search for a different airport',
        'Remove some filters'
      ]
    });
  }
} else {
  // Scenario 3: Error occurred
  displayError(result.message);
}
```

### Empty State Design (for "No Flights Found")

**Title:** "No flights found"

**Description:** "We couldn't find any flights matching your search."

**Suggestions:**
- 📅 Try changing your travel date
- ✈️ Search for a different airport
- 🔍 Remove some filters

**Action Button:** "Modify Search"

---

## Logging

All scenarios are logged:

**Flights Found:**
```
LogInformation: Flight search successful: 3 flights found for GYD -> IST on 2026-08-15
```

**No Flights Found:**
```
LogInformation: Flight search completed: No flights found for GYD -> JFK on 2026-08-15, Class: Economy, Passengers: 1
```

**Validation Error:**
```
LogWarning: Flight search validation error: Invalid travel class: SuperLuxury
```

**System Error:**
```
LogError: Flight search failed: Unexpected error occurred
```

---

## Summary

✅ **Standardized Response Structure** - All endpoints use `ApiResponse<T>`  
✅ **Three Clear Scenarios** - Success with data, success without data, error  
✅ **Proper HTTP Status Codes** - 200, 400, 404, 500  
✅ **Descriptive Messages** - Clear, user-friendly error messages  
✅ **Logging** - All scenarios logged appropriately  
✅ **Frontend-Friendly** - Easy to parse and handle  

**No flights found is NOT an error!** It's a successful search with zero results.

---

## Next Steps

1. ✅ Test all three scenarios in Swagger
2. ✅ Verify response structure matches documentation
3. ✅ Check logs for proper logging
4. ✅ Move to frontend integration
5. ✅ Update `flight_booking.js` to consume API
6. ✅ Implement empty state UI for "No flights found"

---

**Date:** 2026-07-25  
**Status:** ✅ Complete - Ready for Testing  
**Author:** Kiro AI Assistant
