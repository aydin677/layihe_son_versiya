# Intentionally Unavailable Routes - Demo Database

This document lists all airport pairs that are **intentionally configured** to return no direct flights in the Eiphorus Airlines demo database.

These routes are realistic scenarios that would normally require one or more transfers in real life, and are kept unavailable to demonstrate the "No flights found" functionality.

---

## Intentionally Unavailable Direct Routes

### 1. **HND → GYD**
- **From:** Haneda International Airport (Tokyo, Japan)
- **To:** Heydar Aliyev International Airport (Baku, Azerbaijan)
- **Reason:** No direct service; would require transfer through IST, DXB, or another major hub

### 2. **ICN → MAD**
- **From:** Incheon International Airport (Seoul, South Korea)
- **To:** Adolfo Suarez Madrid-Barajas Airport (Madrid, Spain)
- **Reason:** No direct service; would require transfer through major European hub (FRA, CDG, or LHR)

### 3. **SIN → FRA**
- **From:** Singapore Changi Airport (Singapore)
- **To:** Frankfurt Airport (Frankfurt, Germany)
- **Reason:** No direct service in our demo; would require transfer through DXB, IST, or another hub

### 4. **PEK → GYD**
- **From:** Beijing Capital International Airport (Beijing, China)
- **To:** Heydar Aliyev International Airport (Baku, Azerbaijan)
- **Reason:** No direct service; would require transfer through regional hub

### 5. **MEL → LHR**
- **From:** Melbourne Airport (Melbourne, Australia)
- **To:** Heathrow Airport (London, United Kingdom)
- **Reason:** No direct ultra-long-haul service; would require transfer through SIN, DXB, or another hub

### 6. **LAX → GYD**
- **From:** Los Angeles International Airport (Los Angeles, United States)
- **To:** Heydar Aliyev International Airport (Baku, Azerbaijan)
- **Reason:** No direct service; would require transfer through European or Middle Eastern hub

---

## Testing Instructions

To test the "No flights found" page, search for any of the above route combinations with any valid future date. The system should display the normal "No flights found" message.

**Note:** All other reasonable airport pairs available in the demo should return at least one flight option (direct or with connections if the booking system supports multi-leg searches).

---

## Coverage Summary

- **Total airports in system:** 86
- **Total direct routes available:** ~100 flight routes
- **Intentionally unavailable routes:** 6 (for demo purposes)
- **Coverage:** Most major airport pairs have at least one flight option

---

*Last Updated: 2026-07-24*  
*Demo Database Version: 1.0*
