using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAirportUtcOffset : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Store IANA time zone identifier instead of a fixed decimal offset.
            // IANA IDs (e.g. "Asia/Baku", "Europe/Istanbul") allow the backend to
            // compute accurate UTC offsets that respect DST transitions.
            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "Airports",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "UTC");

            // ── Seed: set correct IANA time zone ID for every airport ──

            // Azerbaijan (UTC+4, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Baku' WHERE Code = 'GYD'");

            // Turkey (UTC+3, no DST since 2016)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Istanbul' WHERE Code IN ('IST','SAW')");

            // UAE (UTC+4, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Dubai' WHERE Code IN ('DXB','AUH','SHJ')");

            // Qatar (UTC+3, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Qatar' WHERE Code = 'DOH'");

            // Germany (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Berlin' WHERE Code IN ('FRA','MUC','BER','DUS','HAM','STR','CGN')");

            // Netherlands (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Amsterdam' WHERE Code = 'AMS'");

            // France (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Paris' WHERE Code IN ('CDG','ORY','LYS','NCE','MRS')");

            // UK (UTC+0, DST → UTC+1)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/London' WHERE Code IN ('LHR','LGW','MAN','EDI','GLA','STN','LTN')");

            // Italy (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Rome' WHERE Code IN ('FCO','MXP','LIN','VCE','NAP','BGY')");

            // Spain (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Madrid' WHERE Code IN ('MAD','BCN','AGP','PMI','VLC','SVQ')");

            // Belgium (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Brussels' WHERE Code IN ('BRU','CRL')");

            // Switzerland (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Zurich' WHERE Code IN ('ZRH','GVA','BSL')");

            // Austria (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Vienna' WHERE Code IN ('VIE','GRZ','INN')");

            // Portugal (UTC+0, DST → UTC+1)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Lisbon' WHERE Code IN ('LIS','OPO','FAO')");

            // Greece (UTC+2, DST → UTC+3)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Athens' WHERE Code IN ('ATH','SKG','HER','RHO')");

            // Ireland (UTC+0, DST → UTC+1)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Dublin' WHERE Code IN ('DUB','ORK','SNN')");

            // Sweden (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Stockholm' WHERE Code IN ('ARN','GOT','MMX')");

            // Norway (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Oslo' WHERE Code IN ('OSL','BGO','SVG')");

            // Denmark (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Copenhagen' WHERE Code IN ('CPH','AAL','BLL')");

            // Finland (UTC+2, DST → UTC+3)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Helsinki' WHERE Code IN ('HEL','TMP','TKU')");

            // Poland (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Warsaw' WHERE Code IN ('WAW','KRK','POZ','WRO')");

            // Czech Republic (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Prague' WHERE Code = 'PRG'");

            // Hungary (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Budapest' WHERE Code = 'BUD'");

            // Romania (UTC+2, DST → UTC+3)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Bucharest' WHERE Code IN ('OTP','CLJ','TSR')");

            // Bulgaria (UTC+2, DST → UTC+3)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Sofia' WHERE Code IN ('SOF','VAR','BOJ')");

            // Serbia (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Belgrade' WHERE Code = 'BEG'");

            // Croatia (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Zagreb' WHERE Code IN ('ZAG','DBV','SPU')");

            // Albania (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Tirane' WHERE Code = 'TIA'");

            // North Macedonia (UTC+1, DST → UTC+2)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Skopje' WHERE Code = 'SKP'");

            // Russia — Moscow (UTC+3, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Europe/Moscow' WHERE Code IN ('SVO','DME','VKO','LED')");

            // Kazakhstan — Almaty (UTC+5, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Almaty' WHERE Code = 'ALA'");

            // Kazakhstan — Astana (UTC+5, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Almaty' WHERE Code = 'NQZ'");

            // Uzbekistan (UTC+5, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Tashkent' WHERE Code = 'TAS'");

            // Turkmenistan (UTC+5, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Ashgabat' WHERE Code = 'ASB'");

            // Tajikistan (UTC+5, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Dushanbe' WHERE Code = 'DYU'");

            // Kyrgyzstan (UTC+6, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Bishkek' WHERE Code = 'FRU'");

            // Georgia (UTC+4, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Tbilisi' WHERE Code IN ('TBS','BUS')");

            // Armenia (UTC+4, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Yerevan' WHERE Code = 'EVN'");

            // Iran (UTC+3:30, DST → UTC+4:30)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Tehran' WHERE Code IN ('IKA','THR','TBZ','MHD','SYZ','IFN')");

            // Iraq (UTC+3, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Baghdad' WHERE Code IN ('BGW','EBL','BSR','NJF')");

            // Kuwait (UTC+3, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Kuwait' WHERE Code = 'KWI'");

            // Bahrain (UTC+3, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Bahrain' WHERE Code = 'BAH'");

            // Oman (UTC+4, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Muscat' WHERE Code IN ('MCT','SLL','MSH')");

            // Jordan (UTC+3)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Amman' WHERE Code IN ('AMM','AQJ')");

            // Lebanon (UTC+2, DST → UTC+3)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Beirut' WHERE Code = 'BEY'");

            // Israel (UTC+2, DST → UTC+3)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Jerusalem' WHERE Code IN ('TLV','ETH','HFA')");

            // Saudi Arabia (UTC+3, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Riyadh' WHERE Code IN ('RUH','JED','DMM','MED','TIF','GIZ','TUU','AHB')");

            // Egypt (UTC+2, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Africa/Cairo' WHERE Code IN ('CAI','HRG','SSH','LXR','ASW','MRE','HBE','CAM')");

            // Morocco (UTC+1, variable DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Africa/Casablanca' WHERE Code IN ('CMN','RAK','AGA','FEZ','TNG','OUD','RBA')");

            // Algeria (UTC+1, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Africa/Algiers' WHERE Code IN ('ALG','ORN','AAE','TLM','CZL','TMR')");

            // India (UTC+5:30, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Kolkata' WHERE Code IN ('DEL','BOM','BLR','MAA','CCU','HYD','GOI','COK','AMD','PNQ','JAI','LKO','IXC','VTZ')");

            // China (UTC+8, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Shanghai' WHERE Code IN ('PEK','PKX','PVG','SHA','CAN','CTU','SZX','KMG','WUH','XIY','HGH','CSX','NKG','TSN','HAK','SYX','HRB','TAO','NNG','XMN','DLC','CKG','FOC','KWE','CGO')");

            // Japan (UTC+9, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Tokyo' WHERE Code IN ('NRT','HND','KIX','NGO','ITM','FUK','CTS','OKA','SDJ','HIJ','KOJ','KMI','OIT','MYJ','TAK','KCZ','ASJ','NGS','UBJ','AOJ','AXT','SHM','TKS')");

            // South Korea (UTC+9, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Seoul' WHERE Code IN ('ICN','GMP','PUS','CJU','TAE','KWJ','RSU','WJU','KPO','YEC','HIN','CHN','KAG','MWX','USN','SHO')");

            // Singapore (UTC+8, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Singapore' WHERE Code = 'SIN'");

            // Thailand (UTC+7, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Bangkok' WHERE Code IN ('BKK','DMK','HKT','CNX','KBV','HDY','UTH','CEI','PYX','NST','URT','SNO','NAW','THS','MAQ','UBP','KKC','KOP','LOE','PHS','TKH','VHH','TDX','BAO')");

            // Hong Kong (UTC+8, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Asia/Hong_Kong' WHERE Code = 'HKG'");

            // Australia — Eastern (UTC+10, DST → UTC+11)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Australia/Sydney' WHERE Code IN ('SYD','MEL','BNE','OOL','CBR','AVV')");

            // Australia — Central (UTC+9:30, DST → UTC+10:30)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Australia/Adelaide' WHERE Code = 'ADL'");

            // Australia — Western (UTC+8, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Australia/Perth' WHERE Code = 'PER'");

            // New Zealand (UTC+12, DST → UTC+13)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Pacific/Auckland' WHERE Code IN ('AKL','WLG','CHC','ZQN','DUD','NSN','HLZ','PMR')");

            // USA — Eastern (UTC-5, DST → UTC-4)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/New_York' WHERE Code IN ('JFK','LGA','EWR','BOS','MIA','MCO','TPA','RSW','FLL','PHL','BWI','DCA','IAD','CLT','RDU','ATL','DTW','MSP','ORD','MDW','STL','MCI','MEM','CVG','CLE','BUF','PIT','CMH','IND','MKE','MSN')");

            // USA — Central (UTC-6, DST → UTC-5)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Chicago' WHERE Code IN ('DFW','DAL','IAH','HOU','MSY','SAT','AUS','OKC','TUL','DSM','OMA','BNA','MEM')");

            // USA — Mountain (UTC-7, DST → UTC-6)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Denver' WHERE Code IN ('DEN','ABQ','TUS','SLC','BZN','GJT','FSD')");

            // USA — Arizona (UTC-7, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Phoenix' WHERE Code = 'PHX'");

            // USA — Pacific (UTC-8, DST → UTC-7)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Los_Angeles' WHERE Code IN ('LAX','SFO','SAN','SEA','PDX','SJC','SMF','OAK','SNA','ONT','BUR','LAS','RNO','GEG','FAT','PSP')");

            // USA — Alaska (UTC-9, DST → UTC-8)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Anchorage' WHERE Code IN ('ANC','FAI')");

            // USA — Hawaii (UTC-10, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'Pacific/Honolulu' WHERE Code IN ('HNL','OGG','KOA','LIH','ITO')");

            // Canada — Eastern (UTC-5, DST → UTC-4)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Toronto' WHERE Code IN ('YYZ','YUL','YOW','YHM')");

            // Canada — Pacific (UTC-8, DST → UTC-7)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Vancouver' WHERE Code IN ('YVR','YYJ','YXX')");

            // Canada — Mountain (UTC-7, DST → UTC-6)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Edmonton' WHERE Code IN ('YYC','YEG','YXE')");

            // Brazil — Brasilia (UTC-3, no DST currently)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Sao_Paulo' WHERE Code IN ('GRU','CGH','VCP','GIG','SDU','BSB','CNF','POA','CWB','FOR','REC','SSA','BEL','MAO')");

            // Argentina (UTC-3, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Argentina/Buenos_Aires' WHERE Code IN ('EZE','AEP','MDQ','COR','MZA','NQN','BRC','USH','IGR','FTE','SLA','TUC','ROS','SFN','CNQ','IRJ','JUJ','PMY','RSA')");

            // Chile (UTC-3/UTC-4 with DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Santiago' WHERE Code IN ('SCL','PMC','MHC','ZCO','ZAL','CPO','ESR','WPU','LSC','WCA','ZIC','ANF','IQQ','ARI')");

            // Colombia (UTC-5, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Bogota' WHERE Code IN ('BOG','MDE','CTG','CLO','BAQ','BGA','PEI','ADZ','VVC','IBE','LET','EOH','AXM','PSO','RCH','MZL','BSC','UIB','TLU','NAR','NVA','CZU','APO','OTU','MTR','SVI','PCR')");

            // Mexico City (UTC-6, DST → UTC-5)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Mexico_City' WHERE Code IN ('MEX','GDL','MTY','PVR','MID','OAX','VER','TAP','BJX','AGU','SLP','ZIH','CME','CTM','CEN','CPE','CVM','LOV','MAM','PBC','QRO','REX','TAM','TRC','VSA')");

            // Mexico — Pacific / Baja (UTC-7, DST → UTC-6)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Tijuana' WHERE Code IN ('TIJ','MXL','HMO')");

            // Mexico — Cancun (UTC-5, no DST)
            migrationBuilder.Sql("UPDATE Airports SET TimeZoneId = 'America/Cancun' WHERE Code IN ('CUN','SJD')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "Airports");
        }
    }
}
