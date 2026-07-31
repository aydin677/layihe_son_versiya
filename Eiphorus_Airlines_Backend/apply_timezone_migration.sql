-- Apply migration: 20260728000001_AddAirportUtcOffset
-- Column already added via ALTER TABLE; now populate IANA time zone IDs.

-- Azerbaijan
UPDATE Airports SET TimeZoneId = 'Asia/Baku' WHERE Code = 'GYD';
-- Turkey
UPDATE Airports SET TimeZoneId = 'Europe/Istanbul' WHERE Code IN ('IST','SAW');
-- UAE
UPDATE Airports SET TimeZoneId = 'Asia/Dubai' WHERE Code IN ('DXB','AUH','SHJ');
-- Qatar
UPDATE Airports SET TimeZoneId = 'Asia/Qatar' WHERE Code = 'DOH';
-- Germany
UPDATE Airports SET TimeZoneId = 'Europe/Berlin' WHERE Code IN ('FRA','MUC','BER','DUS','HAM','STR','CGN');
-- Netherlands
UPDATE Airports SET TimeZoneId = 'Europe/Amsterdam' WHERE Code = 'AMS';
-- France
UPDATE Airports SET TimeZoneId = 'Europe/Paris' WHERE Code IN ('CDG','ORY','LYS','NCE','MRS');
-- UK
UPDATE Airports SET TimeZoneId = 'Europe/London' WHERE Code IN ('LHR','LGW','MAN','EDI','GLA','STN','LTN');
-- Italy
UPDATE Airports SET TimeZoneId = 'Europe/Rome' WHERE Code IN ('FCO','MXP','LIN','VCE','NAP','BGY');
-- Spain
UPDATE Airports SET TimeZoneId = 'Europe/Madrid' WHERE Code IN ('MAD','BCN','AGP','PMI','VLC','SVQ');
-- Belgium
UPDATE Airports SET TimeZoneId = 'Europe/Brussels' WHERE Code IN ('BRU','CRL');
-- Switzerland
UPDATE Airports SET TimeZoneId = 'Europe/Zurich' WHERE Code IN ('ZRH','GVA','BSL');
-- Austria
UPDATE Airports SET TimeZoneId = 'Europe/Vienna' WHERE Code IN ('VIE','GRZ','INN');
-- Portugal
UPDATE Airports SET TimeZoneId = 'Europe/Lisbon' WHERE Code IN ('LIS','OPO','FAO');
-- Greece
UPDATE Airports SET TimeZoneId = 'Europe/Athens' WHERE Code IN ('ATH','SKG','HER','RHO');
-- Ireland
UPDATE Airports SET TimeZoneId = 'Europe/Dublin' WHERE Code IN ('DUB','ORK','SNN');
-- Sweden
UPDATE Airports SET TimeZoneId = 'Europe/Stockholm' WHERE Code IN ('ARN','GOT','MMX');
-- Norway
UPDATE Airports SET TimeZoneId = 'Europe/Oslo' WHERE Code IN ('OSL','BGO','SVG');
-- Denmark
UPDATE Airports SET TimeZoneId = 'Europe/Copenhagen' WHERE Code IN ('CPH','AAL','BLL');
-- Finland
UPDATE Airports SET TimeZoneId = 'Europe/Helsinki' WHERE Code IN ('HEL','TMP','TKU');
-- Poland
UPDATE Airports SET TimeZoneId = 'Europe/Warsaw' WHERE Code IN ('WAW','KRK','POZ','WRO');
-- Czech Republic
UPDATE Airports SET TimeZoneId = 'Europe/Prague' WHERE Code = 'PRG';
-- Hungary
UPDATE Airports SET TimeZoneId = 'Europe/Budapest' WHERE Code = 'BUD';
-- Romania
UPDATE Airports SET TimeZoneId = 'Europe/Bucharest' WHERE Code IN ('OTP','CLJ','TSR');
-- Bulgaria
UPDATE Airports SET TimeZoneId = 'Europe/Sofia' WHERE Code IN ('SOF','VAR','BOJ');
-- Serbia
UPDATE Airports SET TimeZoneId = 'Europe/Belgrade' WHERE Code = 'BEG';
-- Croatia
UPDATE Airports SET TimeZoneId = 'Europe/Zagreb' WHERE Code IN ('ZAG','DBV','SPU');
-- Albania
UPDATE Airports SET TimeZoneId = 'Europe/Tirane' WHERE Code = 'TIA';
-- North Macedonia
UPDATE Airports SET TimeZoneId = 'Europe/Skopje' WHERE Code = 'SKP';
-- Russia Moscow
UPDATE Airports SET TimeZoneId = 'Europe/Moscow' WHERE Code IN ('SVO','DME','VKO','LED');
-- Kazakhstan Almaty
UPDATE Airports SET TimeZoneId = 'Asia/Almaty' WHERE Code IN ('ALA','NQZ');
-- Uzbekistan
UPDATE Airports SET TimeZoneId = 'Asia/Tashkent' WHERE Code = 'TAS';
-- Turkmenistan
UPDATE Airports SET TimeZoneId = 'Asia/Ashgabat' WHERE Code = 'ASB';
-- Tajikistan
UPDATE Airports SET TimeZoneId = 'Asia/Dushanbe' WHERE Code = 'DYU';
-- Kyrgyzstan
UPDATE Airports SET TimeZoneId = 'Asia/Bishkek' WHERE Code = 'FRU';
-- Georgia
UPDATE Airports SET TimeZoneId = 'Asia/Tbilisi' WHERE Code IN ('TBS','BUS');
-- Armenia
UPDATE Airports SET TimeZoneId = 'Asia/Yerevan' WHERE Code = 'EVN';
-- Iran
UPDATE Airports SET TimeZoneId = 'Asia/Tehran' WHERE Code IN ('IKA','THR','TBZ','MHD','SYZ','IFN');
-- Iraq
UPDATE Airports SET TimeZoneId = 'Asia/Baghdad' WHERE Code IN ('BGW','EBL','BSR','NJF');
-- Kuwait
UPDATE Airports SET TimeZoneId = 'Asia/Kuwait' WHERE Code = 'KWI';
-- Bahrain
UPDATE Airports SET TimeZoneId = 'Asia/Bahrain' WHERE Code = 'BAH';
-- Oman
UPDATE Airports SET TimeZoneId = 'Asia/Muscat' WHERE Code IN ('MCT','SLL','MSH');
-- Jordan
UPDATE Airports SET TimeZoneId = 'Asia/Amman' WHERE Code IN ('AMM','AQJ');
-- Lebanon
UPDATE Airports SET TimeZoneId = 'Asia/Beirut' WHERE Code = 'BEY';
-- Israel
UPDATE Airports SET TimeZoneId = 'Asia/Jerusalem' WHERE Code IN ('TLV','ETH','HFA');
-- Saudi Arabia
UPDATE Airports SET TimeZoneId = 'Asia/Riyadh' WHERE Code IN ('RUH','JED','DMM','MED','TIF','GIZ','TUU','AHB');
-- Egypt
UPDATE Airports SET TimeZoneId = 'Africa/Cairo' WHERE Code IN ('CAI','HRG','SSH','LXR','ASW','MRE','HBE','CAM');
-- Morocco
UPDATE Airports SET TimeZoneId = 'Africa/Casablanca' WHERE Code IN ('CMN','RAK','AGA','FEZ','TNG','OUD','RBA');
-- Algeria
UPDATE Airports SET TimeZoneId = 'Africa/Algiers' WHERE Code IN ('ALG','ORN','AAE','TLM','CZL','TMR');
-- India
UPDATE Airports SET TimeZoneId = 'Asia/Kolkata' WHERE Code IN ('DEL','BOM','BLR','MAA','CCU','HYD','GOI','COK','AMD','PNQ','JAI','LKO','IXC','VTZ');
-- China
UPDATE Airports SET TimeZoneId = 'Asia/Shanghai' WHERE Code IN ('PEK','PKX','PVG','SHA','CAN','CTU','SZX','KMG','WUH','XIY','HGH','CSX','NKG','TSN','HAK','SYX','HRB','TAO','NNG','XMN','DLC','CKG','FOC','KWE','CGO');
-- Japan
UPDATE Airports SET TimeZoneId = 'Asia/Tokyo' WHERE Code IN ('NRT','HND','KIX','NGO','ITM','FUK','CTS','OKA','SDJ','HIJ','KOJ','KMI','OIT','MYJ','TAK','KCZ','ASJ','NGS','UBJ','AOJ','AXT','SHM','TKS');
-- South Korea
UPDATE Airports SET TimeZoneId = 'Asia/Seoul' WHERE Code IN ('ICN','GMP','PUS','CJU','TAE','KWJ','RSU','WJU','KPO','YEC','HIN','CHN','KAG','MWX','USN','SHO');
-- Singapore
UPDATE Airports SET TimeZoneId = 'Asia/Singapore' WHERE Code = 'SIN';
-- Thailand
UPDATE Airports SET TimeZoneId = 'Asia/Bangkok' WHERE Code IN ('BKK','DMK','HKT','CNX','KBV','HDY','UTH','CEI','PYX','NST','URT','SNO','NAW','THS','MAQ','UBP','KKC','KOP','LOE','PHS','TKH','VHH','TDX','BAO');
-- Hong Kong
UPDATE Airports SET TimeZoneId = 'Asia/Hong_Kong' WHERE Code = 'HKG';
-- Australia Eastern
UPDATE Airports SET TimeZoneId = 'Australia/Sydney' WHERE Code IN ('SYD','MEL','BNE','OOL','CBR','AVV');
-- Australia Central
UPDATE Airports SET TimeZoneId = 'Australia/Adelaide' WHERE Code = 'ADL';
-- Australia Western
UPDATE Airports SET TimeZoneId = 'Australia/Perth' WHERE Code = 'PER';
-- New Zealand
UPDATE Airports SET TimeZoneId = 'Pacific/Auckland' WHERE Code IN ('AKL','WLG','CHC','ZQN','DUD','NSN','HLZ','PMR');
-- USA Eastern
UPDATE Airports SET TimeZoneId = 'America/New_York' WHERE Code IN ('JFK','LGA','EWR','BOS','MIA','MCO','TPA','RSW','FLL','PHL','BWI','DCA','IAD','CLT','RDU','ATL','DTW','MSP','ORD','MDW','STL','MCI','MEM','CVG','CLE','BUF','PIT','CMH','IND','MKE','MSN');
-- USA Central
UPDATE Airports SET TimeZoneId = 'America/Chicago' WHERE Code IN ('DFW','DAL','IAH','HOU','MSY','SAT','AUS','OKC','TUL','DSM','OMA','BNA');
-- USA Mountain
UPDATE Airports SET TimeZoneId = 'America/Denver' WHERE Code IN ('DEN','ABQ','TUS','SLC','BZN','GJT','FSD');
-- USA Arizona
UPDATE Airports SET TimeZoneId = 'America/Phoenix' WHERE Code = 'PHX';
-- USA Pacific
UPDATE Airports SET TimeZoneId = 'America/Los_Angeles' WHERE Code IN ('LAX','SFO','SAN','SEA','PDX','SJC','SMF','OAK','SNA','ONT','BUR','LAS','RNO','GEG','FAT','PSP');
-- USA Alaska
UPDATE Airports SET TimeZoneId = 'America/Anchorage' WHERE Code IN ('ANC','FAI');
-- USA Hawaii
UPDATE Airports SET TimeZoneId = 'Pacific/Honolulu' WHERE Code IN ('HNL','OGG','KOA','LIH','ITO');
-- Canada Eastern
UPDATE Airports SET TimeZoneId = 'America/Toronto' WHERE Code IN ('YYZ','YUL','YOW','YHM');
-- Canada Pacific
UPDATE Airports SET TimeZoneId = 'America/Vancouver' WHERE Code IN ('YVR','YYJ','YXX');
-- Canada Mountain
UPDATE Airports SET TimeZoneId = 'America/Edmonton' WHERE Code IN ('YYC','YEG','YXE');
-- Brazil
UPDATE Airports SET TimeZoneId = 'America/Sao_Paulo' WHERE Code IN ('GRU','CGH','VCP','GIG','SDU','BSB','CNF','POA','CWB','FOR','REC','SSA','BEL','MAO');
-- Argentina
UPDATE Airports SET TimeZoneId = 'America/Argentina/Buenos_Aires' WHERE Code IN ('EZE','AEP','MDQ','COR','MZA','NQN','BRC','USH','IGR','FTE','SLA','TUC','ROS','SFN','CNQ','IRJ','JUJ','PMY','RSA');
-- Chile
UPDATE Airports SET TimeZoneId = 'America/Santiago' WHERE Code IN ('SCL','PMC','MHC','ZCO','ZAL','CPO','ESR','WPU','LSC','WCA','ZIC','ANF','IQQ','ARI');
-- Colombia
UPDATE Airports SET TimeZoneId = 'America/Bogota' WHERE Code IN ('BOG','MDE','CTG','CLO','BAQ','BGA','PEI','ADZ','VVC','IBE','LET','EOH','AXM','PSO','RCH','MZL','BSC','UIB','TLU','NAR','NVA','CZU','APO','OTU','MTR','SVI','PCR');
-- Mexico City
UPDATE Airports SET TimeZoneId = 'America/Mexico_City' WHERE Code IN ('MEX','GDL','MTY','PVR','MID','OAX','VER','TAP','BJX','AGU','SLP','ZIH','CME','CTM','CEN','CPE','CVM','LOV','MAM','PBC','QRO','REX','TAM','TRC','VSA');
-- Mexico Baja
UPDATE Airports SET TimeZoneId = 'America/Tijuana' WHERE Code IN ('TIJ','MXL','HMO');
-- Mexico Cancun
UPDATE Airports SET TimeZoneId = 'America/Cancun' WHERE Code IN ('CUN','SJD');

-- Record migration as applied
INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
VALUES ('20260728000001_AddAirportUtcOffset', '8.0.11');

-- Verify
SELECT COUNT(*) AS TotalAirports, 
       SUM(CASE WHEN TimeZoneId = 'UTC' THEN 1 ELSE 0 END) AS StillUTC,
       SUM(CASE WHEN TimeZoneId != 'UTC' THEN 1 ELSE 0 END) AS Updated
FROM Airports;
