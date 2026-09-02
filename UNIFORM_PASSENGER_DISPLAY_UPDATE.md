# Admin Reservation Details - Uniform Passenger Display Update

## ✅ Summary

Updated the Admin Reservation Details modal to display a **uniform, complete passenger information structure** for ALL passengers (1-9), regardless of which fields have values.

## 🎯 Key Changes

### Frontend Update: `admin_panel.js`

**Modified**: `renderReservationPassengers()` function

**Change 1**: Enhanced `addRow()` function to support always-visible fields

```javascript
const addRow = (parent, labelKey, value, alwaysShow = false) => {
    // If alwaysShow is true, display the row even if value is empty (show "—")
    // If alwaysShow is false, only display if value exists (backward compatible)
    if (!alwaysShow && (value === null || value === undefined || String(value).trim() === "")) return;
    
    const row = document.createElement("div");
    row.className = "passenger-extra";
    const label = document.createElement("span");
    label.className = "extra-label";
    label.textContent = `${tr(labelKey)}:`;
    const content = document.createElement("span");
    content.className = "extra-value";
    content.textContent = (value === null || value === undefined || String(value).trim() === "") ? "—" : value;
    row.append(label, content);
    parent.appendChild(row);
};
```

**Change 2**: Structured passenger information display with `alwaysShow=true` for personal, document, and contact fields

```javascript
// === PERSONAL INFORMATION (always show) ===
addRow(information, "bookings_modal_passenger_first_name", firstName, true);
addRow(information, "bookings_modal_passenger_last_name", lastName, true);
addRow(information, "bookings_modal_passenger_date_of_birth", dateOfBirth, true);
addRow(information, "bookings_modal_passenger_gender", gender, true);
addRow(information, "bookings_modal_passenger_nationality", nationality, true);

// === DOCUMENT INFORMATION (always show) ===
addRow(information, "bookings_modal_passenger_document_type", documentType, true);
addRow(information, "bookings_modal_passenger_document_subtype", documentSubtype, true);
addRow(information, "bookings_modal_passenger_fin_code", finCode, true);
addRow(information, "bookings_modal_passenger_serial_number", serialNumber, true);
addRow(information, "bookings_modal_passenger_document_number", documentNumber, true);
addRow(information, "bookings_modal_passenger_document_expiry_date", expiryDate, true);

// === CONTACT INFORMATION (always show) ===
addRow(information, "bookings_modal_passenger_country_code", countryCode, true);
addRow(information, "bookings_modal_passenger_phone_prefix", phonePrefix, true);
addRow(information, "bookings_modal_passenger_phone_number", phoneNumber, true);

// === SEAT/EXTRAS (only show if exists) ===
addRow(information, "bookings_modal_passenger_seat", seatNumber);
addRow(information, "bookings_modal_passenger_seat_type", seatType);
```

## 📋 Display Behavior

### For ALL Passengers (1-9)

**Always Displayed**:
1. Personal Information (5 fields)
   - First name
   - Last name  
   - Date of birth
   - Gender
   - Nationality

2. Document Information (6 fields)
   - Document type
   - Document subtype/type
   - FIN code
   - Serial number
   - Document number
   - Document expiry date

3. Contact Information (3 fields)
   - Country calling code
   - Phone prefix
   - Phone number

**Field Values**:
- ✅ If field has a persisted value → Display the actual value
- ✅ If field is null/empty/unavailable → Display `—` (em dash)

**Conditionally Displayed** (backward compatible):
- Seat number (only if assigned)
- Seat type (only if assigned)
- Extras (baggage/meal/assistance - only if selected)

## 🏗️ Current Data Architecture

### Owner Passenger
**Data Source**: `AppUser` entity (user profile)

**Available Fields**:
- ✅ FirstName, LastName
- ✅ BirthDate (DateOnly)
- ✅ Gender (enum)
- ✅ CitizenshipCountryCode
- ✅ DocumentType (enum), DocumentNumber, ExpiryDate
- ✅ PhoneNumber, PhoneCountryCode

### Non-Owner Passengers  
**Data Source**: `SeatReservation.PassengerName` only

**Available Fields**:
- ✅ PassengerName (full name as string)
- ❌ No detailed personal information
- ❌ No document details
- ❌ No contact information

**Result**: Non-owner passengers will show `—` for most fields except FullName

## 📝 Example Display

### Passenger 1 (Non-Owner) - BK-202690575

```
Sərnişin 1 – BHJA HBAJ

Ad: —
Soyad: —
Doğum tarixi: —
Cins: —
Vətəndaşlıq: —
Sənəd növü: —
Sənəd alt növü: —
FIN: —
Seriya nömrəsi: —
Sənəd nömrəsi: —
Sənədin etibarlılıq tarixi: —
Ölkə kodu: —
Telefon prefiksi: —
Telefon nömrəsi: —
Oturacaq: 3A
Oturacaq növü: [type]
Bagaj: 32 kg ×3
Yemək: Standard Meal
Yardım: Wheelchair Assistance
```

### Passenger 2 (Owner) - BK-202690575

```
Sərnişin 2 – d dd (Sahib)

Ad: d
Soyad: dd
Doğum tarixi: 01.01.2000
Cins: Qadın
Vətəndaşlıq: Azərbaycan
Sənəd növü: Şəxsiyyət vəsiqəsi
Sənəd alt növü: Köhnə nəsil
FIN: [value]
Seriya nömrəsi: AA1234568
Sənəd nömrəsi: AB123456
Sənədin etibarlılıq tarixi: 01.01.2050
Ölkə kodu: +994
Telefon prefiksi: 50
Telefon nömrəsi: 8252089
Oturacaq: 3B
Oturacaq növü: [type]
Bagaj: 20 kg ×2
Yemək: Vegetarian Meal
Yardım: Medical Assistance
```

## 🔑 Key Points

### What This Update Achieves
1. ✅ **Uniform Structure**: Every passenger shows the same complete field structure
2. ✅ **Clear Empty State**: `—` clearly indicates missing/unpopulated fields
3. ✅ **No Confusion**: Administrators can immediately see which information is available vs missing
4. ✅ **Scalable**: Works for 1-9 passengers
5. ✅ **Localized**: All labels use AZ/EN/RU translation system
6. ✅ **Backward Compatible**: Existing seat/extras display unchanged

### What This Update Does NOT Do
1. ❌ Does not add new database fields
2. ❌ Does not change backend data models
3. ❌ Does not modify checkout flow
4. ❌ Does not persist non-owner passenger details
5. ❌ Does not invent or mock missing data

### Architectural Limitation
The current system **does not persist detailed passenger information for non-owner passengers**. Only the owner's details are stored in their AppUser profile.

To display detailed information for ALL passengers, the system would need:
1. A new `Passenger` entity
2. Migration to add passenger detail fields
3. Updated checkout flow to persist all passenger details
4. Updated payment/booking service to store passenger data

## ✅ Preserved Functionality

- ✅ Dynamic owner detection (`(Sahib)` marker)
- ✅ Passenger-specific seats
- ✅ Passenger-specific seat types
- ✅ Passenger-specific baggage (type/weight/quantity)
- ✅ Passenger-specific meals
- ✅ Passenger-specific special assistance
- ✅ AZ/EN/RU localization
- ✅ Payment information
- ✅ Timeline
- ✅ System information

## 🚫 What Was NOT Changed

- ❌ Backend models/entities
- ❌ Database schema
- ❌ API contracts
- ❌ Checkout flow
- ❌ Payment processing
- ❌ Seat reservation logic
- ❌ Extras logic
- ❌ Owner detection logic

## 🎯 Result

The Admin Reservation Details modal now displays a **professional, consistent interface** where:

1. **Every passenger** has the same information structure
2. **Populated fields** show real persisted values
3. **Empty fields** clearly show `—` to indicate no data
4. **Owner passenger** shows complete details from profile
5. **Non-owner passengers** show name + seat/extras only (due to data not being persisted)

This provides clarity to administrators about what information is available for each passenger without hiding the structure or creating confusion about missing data.
