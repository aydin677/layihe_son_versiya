-- ============================================
-- Aircraft API Verification - Database Check
-- ============================================

-- 1. Check total aircraft count (should be 13)
SELECT COUNT(*) as TotalAircrafts FROM Aircrafts;

-- 2. List all aircrafts
SELECT Id, Model FROM Aircrafts ORDER BY Id;

-- 3. Check total cabin count (should be 13+)
SELECT COUNT(*) as TotalCabins FROM AircraftCabins;

-- 4. Verify Aircraft-Cabin relationship
SELECT 
    a.Id as AircraftId,
    a.Model,
    COUNT(ac.Id) as CabinCount,
    STRING_AGG(CAST(ac.CabinClass as VARCHAR), ', ') as CabinClasses
FROM Aircrafts a
LEFT JOIN AircraftCabins ac ON a.Id = ac.AircraftId
GROUP BY a.Id, a.Model
ORDER BY a.Id;
-- Each aircraft should have at least 1 cabin

-- 5. Detailed Airbus A320 configuration
SELECT 
    ac.Id,
    ac.AircraftId,
    CASE ac.CabinClass 
        WHEN 0 THEN 'Economy'
        WHEN 1 THEN 'PremiumEconomy'
        WHEN 2 THEN 'Business'
        WHEN 3 THEN 'First'
    END as CabinClass,
    ac.Layout,
    ac.Rows,
    ac.SeatLettersJson,
    ac.WindowSeatsJson,
    ac.AisleSeatsJson,
    ac.MiddleSeatsJson
FROM AircraftCabins ac
WHERE ac.AircraftId = 1
ORDER BY ac.CabinClass;
-- Expected: 2 rows (Economy and Business)

-- 6. Detailed Airbus A330 configuration (has 3 cabin classes)
SELECT 
    ac.Id,
    ac.AircraftId,
    CASE ac.CabinClass 
        WHEN 0 THEN 'Economy'
        WHEN 1 THEN 'PremiumEconomy'
        WHEN 2 THEN 'Business'
        WHEN 3 THEN 'First'
    END as CabinClass,
    ac.Layout,
    ac.Rows,
    ac.SeatLettersJson
FROM AircraftCabins ac
WHERE ac.AircraftId = 3
ORDER BY ac.CabinClass;
-- Expected: 3 rows (Economy, PremiumEconomy, Business)

-- 7. Detailed Boeing 777-300ER configuration (has 4 cabin classes)
SELECT 
    ac.Id,
    ac.AircraftId,
    CASE ac.CabinClass 
        WHEN 0 THEN 'Economy'
        WHEN 1 THEN 'PremiumEconomy'
        WHEN 2 THEN 'Business'
        WHEN 3 THEN 'First'
    END as CabinClass,
    ac.Layout,
    ac.Rows,
    ac.SeatLettersJson
FROM AircraftCabins ac
WHERE ac.AircraftId = 5
ORDER BY ac.CabinClass;
-- Expected: 4 rows (Economy, PremiumEconomy, Business, First)

-- 8. Check if any aircraft has no cabins (should return 0 rows)
SELECT 
    a.Id,
    a.Model
FROM Aircrafts a
LEFT JOIN AircraftCabins ac ON a.Id = ac.AircraftId
WHERE ac.Id IS NULL;
-- Expected: 0 rows (all aircraft should have cabins)

-- 9. Verify CabinClass enum values are correct
SELECT 
    DISTINCT ac.CabinClass,
    CASE ac.CabinClass 
        WHEN 0 THEN 'Economy'
        WHEN 1 THEN 'PremiumEconomy'
        WHEN 2 THEN 'Business'
        WHEN 3 THEN 'First'
        ELSE 'UNKNOWN'
    END as CabinClassName
FROM AircraftCabins ac
ORDER BY ac.CabinClass;
-- Expected: 0, 1, 2, 3 (Economy, PremiumEconomy, Business, First)

-- 10. Verify JSON fields are properly formatted
SELECT 
    a.Model,
    CASE ac.CabinClass 
        WHEN 0 THEN 'Economy'
        WHEN 1 THEN 'PremiumEconomy'
        WHEN 2 THEN 'Business'
        WHEN 3 THEN 'First'
    END as CabinClass,
    ac.SeatLettersJson,
    CASE 
        WHEN ac.SeatLettersJson LIKE '[%]' THEN 'Valid JSON Array'
        ELSE 'INVALID JSON'
    END as JsonFormat
FROM Aircrafts a
JOIN AircraftCabins ac ON a.Id = ac.AircraftId
ORDER BY a.Id, ac.CabinClass;
-- All should show 'Valid JSON Array'
