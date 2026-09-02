using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Data;

/// <summary>
/// Migration-based seed data. OnModelCreating içinden çağrılır.
/// Gerçek veriler frontend JSON dosyalarından alınmıştır.
/// </summary>
public static class AppDbSeedData
{
    public static void Seed(ModelBuilder modelBuilder)
    {
        SeedCountries(modelBuilder);
        SeedAirports(modelBuilder);
        SeedAircrafts(modelBuilder);
        SeedAircraftCabins(modelBuilder);
        SeedFlights(modelBuilder);
        SeedExtraOptions(modelBuilder);
        SeedSystemSettings(modelBuilder);
        SeedSeatTypePricing(modelBuilder);
    }

    // ── Countries (sadece uçuşlarda kullanılan ülkeler + major) ──────────
    private static void SeedCountries(ModelBuilder mb)
    {
        mb.Entity<Country>().HasData(
            new Country { Id = 1,  Code = "AZ", PhoneCode = "+994" },
            new Country { Id = 2,  Code = "TR", PhoneCode = "+90"  },
            new Country { Id = 3,  Code = "AE", PhoneCode = "+971" },
            new Country { Id = 4,  Code = "GB", PhoneCode = "+44"  },
            new Country { Id = 5,  Code = "US", PhoneCode = "+1"   },
            new Country { Id = 6,  Code = "DE", PhoneCode = "+49"  },
            new Country { Id = 7,  Code = "FR", PhoneCode = "+33"  },
            new Country { Id = 8,  Code = "RU", PhoneCode = "+7"   },
            new Country { Id = 9,  Code = "JP", PhoneCode = "+81"  },
            new Country { Id = 10, Code = "CN", PhoneCode = "+86"  },
            new Country { Id = 11, Code = "AU", PhoneCode = "+61"  },
            new Country { Id = 12, Code = "CA", PhoneCode = "+1"   },
            new Country { Id = 13, Code = "IN", PhoneCode = "+91"  },
            new Country { Id = 14, Code = "SA", PhoneCode = "+966" },
            new Country { Id = 15, Code = "QA", PhoneCode = "+974" },
            new Country { Id = 16, Code = "KZ", PhoneCode = "+7"   },
            new Country { Id = 17, Code = "GE", PhoneCode = "+995" },
            new Country { Id = 18, Code = "UA", PhoneCode = "+380" },
            new Country { Id = 19, Code = "PL", PhoneCode = "+48"  },
            new Country { Id = 20, Code = "IT", PhoneCode = "+39"  }
        );
    }

    // ── Airports (All 100 airports with multilingual support: AZ, EN, RU) ───
    private static void SeedAirports(ModelBuilder mb)
    {
        mb.Entity<Airport>().HasData(
            // 1. GYD - Baku, Azerbaijan
            new Airport { Id = 1, Code = "GYD", TimeZoneId = "Asia/Baku",
                NameAz = "Heydər Əliyev Beynəlxalq Hava Limanı", NameEn = "Heydar Aliyev International Airport", NameRu = "Международный аэропорт Гейдар Алиев",
                CityAz = "Bakı", CityEn = "Baku", CityRu = "Баку",
                CountryAz = "Azərbaycan", CountryEn = "Azerbaijan", CountryRu = "Азербайджан" },
            
            // 2. IST - Istanbul, Turkey
            new Airport { Id = 2, Code = "IST", TimeZoneId = "Europe/Istanbul",
                NameAz = "İstanbul Hava Limanı", NameEn = "Istanbul Airport", NameRu = "Стамбульский аэропорт",
                CityAz = "İstanbul", CityEn = "Istanbul", CityRu = "Стамбул",
                CountryAz = "Türkiyə", CountryEn = "Turkey", CountryRu = "Турция" },
            
            // 3. SAW - Istanbul Sabiha Gokcen, Turkey
            new Airport { Id = 3, Code = "SAW", TimeZoneId = "Europe/Istanbul",
                NameAz = "Sabiha Gökçen Beynəlxalq Hava Limanı", NameEn = "Sabiha Gokcen International Airport", NameRu = "Международный аэропорт имени Сабихи Гёкчен",
                CityAz = "İstanbul", CityEn = "Istanbul", CityRu = "Стамбул",
                CountryAz = "Türkiyə", CountryEn = "Turkey", CountryRu = "Турция" },
            
            // 4. DXB - Dubai, UAE
            new Airport { Id = 4, Code = "DXB", TimeZoneId = "Asia/Dubai",
                NameAz = "Dubay Beynəlxalq Hava Limanı", NameEn = "Dubai International Airport", NameRu = "Международный аэропорт Дубай",
                CityAz = "Dubay", CityEn = "Dubai", CityRu = "Дубай",
                CountryAz = "BƏƏ", CountryEn = "United Arab Emirates", CountryRu = "Объединённые Арабские Эмираты" },
            
            // 5. AUH - Abu Dhabi, UAE
            new Airport { Id = 5, Code = "AUH", TimeZoneId = "Asia/Abu_Dhabi",
                NameAz = "Zayed Beynəlxalq Hava Limanı", NameEn = "Zayed International Airport", NameRu = "Международный аэропорт имени Заида",
                CityAz = "Əbu-Dabi", CityEn = "Abu Dhabi", CityRu = "Абу-Даби",
                CountryAz = "BƏƏ", CountryEn = "United Arab Emirates", CountryRu = "Объединённые Арабские Эмираты" },
            
            // 6. DOH - Doha, Qatar
            new Airport { Id = 6, Code = "DOH", TimeZoneId = "Asia/Qatar",
                NameAz = "Həməd Beynəlxalq Hava Limanı", NameEn = "Hamad International Airport", NameRu = "Международный аэропорт Хамад",
                CityAz = "Doha", CityEn = "Doha", CityRu = "Доха",
                CountryAz = "Qətər", CountryEn = "Qatar", CountryRu = "Катар" },
            
            // 7. FRA - Frankfurt, Germany
            new Airport { Id = 7, Code = "FRA", TimeZoneId = "Europe/Berlin",
                NameAz = "Frankfurt Hava Limanı", NameEn = "Frankfurt Airport", NameRu = "Аэропорт Франкфурт",
                CityAz = "Frankfurt", CityEn = "Frankfurt", CityRu = "Франкфурт",
                CountryAz = "Almaniya", CountryEn = "Germany", CountryRu = "Германия" },
            
            // 8. MUC - Munich, Germany
            new Airport { Id = 8, Code = "MUC", TimeZoneId = "Europe/Berlin",
                NameAz = "Münhen Beynəlxalq Hava Limanı", NameEn = "Munich International Airport", NameRu = "Международный аэропорт Мюнхен",
                CityAz = "Münhen", CityEn = "Munich", CityRu = "Мюнхен",
                CountryAz = "Almaniya", CountryEn = "Germany", CountryRu = "Германия" },
            
            // 9. CDG - Paris, France
            new Airport { Id = 9, Code = "CDG", TimeZoneId = "Europe/Paris",
                NameAz = "Şarl de Qoll Beynəlxalq Hava Limanı", NameEn = "Charles de Gaulle Airport", NameRu = "Международный аэропорт имени Шарля де Голля",
                CityAz = "Paris", CityEn = "Paris", CityRu = "Париж",
                CountryAz = "Fransa", CountryEn = "France", CountryRu = "Франция" },
            
            // 10. LHR - London, UK
            new Airport { Id = 10, Code = "LHR", TimeZoneId = "Europe/London",
                NameAz = "Hitrou Hava Limanı", NameEn = "Heathrow Airport", NameRu = "Аэропорт Хитроу",
                CityAz = "London", CityEn = "London", CityRu = "Лондон",
                CountryAz = "Böyük Britaniya", CountryEn = "United Kingdom", CountryRu = "Великобритания" },
            
            // 11. AMS - Amsterdam, Netherlands
            new Airport { Id = 11, Code = "AMS", TimeZoneId = "Europe/Amsterdam",
                NameAz = "Amsterdam Schiphol Hava Limanı", NameEn = "Amsterdam Schiphol Airport", NameRu = "Аэропорт Амстердам Схипхол",
                CityAz = "Amsterdam", CityEn = "Amsterdam", CityRu = "Амстердам",
                CountryAz = "Niderland", CountryEn = "Netherlands", CountryRu = "Нидерланды" },
            
            // 12. FCO - Rome, Italy
            new Airport { Id = 12, Code = "FCO", TimeZoneId = "Europe/Rome",
                NameAz = "Leonardo da Vinçi-Fiumicino Hava Limanı", NameEn = "Leonardo da Vinci–Fiumicino Airport", NameRu = "Аэропорт имени Леонардо да Винчи — Фьюмичино",
                CityAz = "Roma", CityEn = "Rome", CityRu = "Рим",
                CountryAz = "İtaliya", CountryEn = "Italy", CountryRu = "Италия" },
            
            // 13. BER - Berlin, Germany
            new Airport { Id = 13, Code = "BER", TimeZoneId = "Europe/Berlin",
                NameAz = "Berlin Brandenburg Hava Limanı", NameEn = "Berlin Brandenburg Airport", NameRu = "Аэропорт Берлин-Бранденбург",
                CityAz = "Berlin", CityEn = "Berlin", CityRu = "Берлин",
                CountryAz = "Almaniya", CountryEn = "Germany", CountryRu = "Германия" },
            
            // 14. VIE - Vienna, Austria
            new Airport { Id = 14, Code = "VIE", TimeZoneId = "Europe/Vienna",
                NameAz = "Vyana Beynəlxalq Hava Limanı", NameEn = "Vienna International Airport", NameRu = "Венский международный аэропорт",
                CityAz = "Vyana", CityEn = "Vienna", CityRu = "Вена",
                CountryAz = "Avstriya", CountryEn = "Austria", CountryRu = "Австрия" },
            
            // 15. JFK - New York, USA
            new Airport { Id = 15, Code = "JFK", TimeZoneId = "America/New_York",
                NameAz = "Con Kennedi Beynəlxalq Hava Limanı", NameEn = "John F. Kennedy International Airport", NameRu = "Международный аэропорт имени Джона Кеннеди",
                CityAz = "Nyu-York", CityEn = "New York", CityRu = "Нью-Йорк",
                CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            
            // 16-25
            new Airport { Id = 16, Code = "LAX", NameAz = "Los Anceles Beynəlxalq Hava Limanı", NameEn = "Los Angeles International Airport", NameRu = "Международный аэропорт Лос-Анджелес", CityAz = "Los Anceles", CityEn = "Los Angeles", CityRu = "Лос-Анджелес", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 17, Code = "ORD", NameAz = "O'Hare Beynəlxalq Hava Limanı", NameEn = "O'Hare International Airport", NameRu = "Международный аэропорт О'Хара", CityAz = "Çikaqo", CityEn = "Chicago", CityRu = "Чикаго", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 18, Code = "YYZ", NameAz = "Toronto Pearson Beynəlxalq Hava Limanı", NameEn = "Toronto Pearson International Airport", NameRu = "Международный аэропорт Торонто Пирсон", CityAz = "Toronto", CityEn = "Toronto", CityRu = "Торонто", CountryAz = "Kanada", CountryEn = "Canada", CountryRu = "Канада" },
            new Airport { Id = 19, Code = "NRT", NameAz = "Narita Beynəlxalq Hava Limanı", NameEn = "Narita International Airport", NameRu = "Международный аэропорт Нарита", CityAz = "Tokio", CityEn = "Tokyo", CityRu = "Токио", CountryAz = "Yaponiya", CountryEn = "Japan", CountryRu = "Япония" },
            new Airport { Id = 20, Code = "HND", NameAz = "Haneda Beynəlxalq Hava Limanı", NameEn = "Haneda International Airport", NameRu = "Международный аэропорт Ханэда", CityAz = "Tokio", CityEn = "Tokyo", CityRu = "Токио", CountryAz = "Yaponiya", CountryEn = "Japan", CountryRu = "Япония" },
            new Airport { Id = 21, Code = "SIN", NameAz = "Sinqapur Çanqi Hava Limanı", NameEn = "Singapore Changi Airport", NameRu = "Сингапурский аэропорт Чанги", CityAz = "Sinqapur", CityEn = "Singapore", CityRu = "Сингапур", CountryAz = "Sinqapur", CountryEn = "Singapore", CountryRu = "Сингапур" },
            new Airport { Id = 22, Code = "BKK", NameAz = "Suvarnabhumi Beynəlxalq Hava Limanı", NameEn = "Suvarnabhumi Airport", NameRu = "Аэропорт Суварнабхуми", CityAz = "Banqkok", CityEn = "Bangkok", CityRu = "Бангкок", CountryAz = "Tayland", CountryEn = "Thailand", CountryRu = "Таиланд" },
            new Airport { Id = 23, Code = "HKG", NameAz = "Honq Konq Beynəlxalq Hava Limanı", NameEn = "Hong Kong International Airport", NameRu = "Международный аэропорт Гонконг", CityAz = "Honq Konq", CityEn = "Hong Kong", CityRu = "Гонконг", CountryAz = "Çin", CountryEn = "China", CountryRu = "Китай" },
            new Airport { Id = 24, Code = "PVG", NameAz = "Şanxay Pudong Beynəlxalq Hava Limanı", NameEn = "Shanghai Pudong International Airport", NameRu = "Международный аэропорт Шанхай Пудун", CityAz = "Şanxay", CityEn = "Shanghai", CityRu = "Шанхай", CountryAz = "Çin", CountryEn = "China", CountryRu = "Китай" },
            new Airport { Id = 25, Code = "SYD", NameAz = "Sidney Kingsford Smith Hava Limanı", NameEn = "Sydney Kingsford Smith Airport", NameRu = "Аэропорт Сидней Кингсфорд Смит", CityAz = "Sidney", CityEn = "Sydney", CityRu = "Сидней", CountryAz = "Avstraliya", CountryEn = "Australia", CountryRu = "Австралия" },
            
            // 26-50
            new Airport { Id = 26, Code = "MEL", NameAz = "Melburn Hava Limanı", NameEn = "Melbourne Airport", NameRu = "Аэропорт Мельбурн", CityAz = "Melburn", CityEn = "Melbourne", CityRu = "Мельбурн", CountryAz = "Avstraliya", CountryEn = "Australia", CountryRu = "Австралия" },
            new Airport { Id = 27, Code = "DEL", NameAz = "İndira Qandi Beynəlxalq Hava Limanı", NameEn = "Indira Gandhi International Airport", NameRu = "Международный аэропорт имени Индиры Ганди", CityAz = "Dehli", CityEn = "Delhi", CityRu = "Дели", CountryAz = "Hindistan", CountryEn = "India", CountryRu = "Индия" },
            new Airport { Id = 28, Code = "BOM", NameAz = "Çhatrapati Şivaci Maharaj Beynəlxalq Hava Limanı", NameEn = "Chhatrapati Shivaji Maharaj International Airport", NameRu = "Международный аэропорт имени Чхатрапати Шиваджи Махараджа", CityAz = "Mumbay", CityEn = "Mumbai", CityRu = "Мумбаи", CountryAz = "Hindistan", CountryEn = "India", CountryRu = "Индия" },
            new Airport { Id = 29, Code = "RUH", NameAz = "Kral Xalid Beynəlxalq Hava Limanı", NameEn = "King Khalid International Airport", NameRu = "Международный аэропорт имени короля Халида", CityAz = "Ər-Riyad", CityEn = "Riyadh", CityRu = "Эр-Рияд", CountryAz = "Səudiyyə Ərəbistanı", CountryEn = "Saudi Arabia", CountryRu = "Саудовская Аравия" },
            new Airport { Id = 30, Code = "JED", NameAz = "Kral Əbdüləziz Beynəlxalq Hava Limanı", NameEn = "King Abdulaziz International Airport", NameRu = "Международный аэропорт имени короля Абдул-Азиза", CityAz = "Ciddə", CityEn = "Jeddah", CityRu = "Джидда", CountryAz = "Səudiyyə Ərəbistanı", CountryEn = "Saudi Arabia", CountryRu = "Саудовская Аравия" },
            new Airport { Id = 31, Code = "CAI", NameAz = "Qahirə Beynəlxalq Hava Limanı", NameEn = "Cairo International Airport", NameRu = "Международный аэропорт Каир", CityAz = "Qahirə", CityEn = "Cairo", CityRu = "Каир", CountryAz = "Misir", CountryEn = "Egypt", CountryRu = "Египет" },
            new Airport { Id = 32, Code = "ATH", NameAz = "Afina Beynəlxalq Hava Limanı", NameEn = "Athens International Airport", NameRu = "Международный аэропорт Афины", CityAz = "Afina", CityEn = "Athens", CityRu = "Афины", CountryAz = "Yunanıstan", CountryEn = "Greece", CountryRu = "Греция" },
            new Airport { Id = 33, Code = "MAD", NameAz = "Adolfo Suares Madrid-Baraxas Hava Limanı", NameEn = "Adolfo Suarez Madrid–Barajas Airport", NameRu = "Аэропорт имени Адольфо Суареса Мадрид-Барахас", CityAz = "Madrid", CityEn = "Madrid", CityRu = "Мадрид", CountryAz = "İspaniya", CountryEn = "Spain", CountryRu = "Испания" },
            new Airport { Id = 34, Code = "BCN", NameAz = "Barselona El Prat Hava Limanı", NameEn = "Barcelona El Prat Airport", NameRu = "Аэропорт Барселона Эль-Прат", CityAz = "Barselona", CityEn = "Barcelona", CityRu = "Барселона", CountryAz = "İspaniya", CountryEn = "Spain", CountryRu = "Испания" },
            new Airport { Id = 35, Code = "BRU", NameAz = "Brüssel Hava Limanı", NameEn = "Brussels Airport", NameRu = "Брюссельский аэропорт", CityAz = "Brüssel", CityEn = "Brussels", CityRu = "Брюссель", CountryAz = "Belçika", CountryEn = "Belgium", CountryRu = "Бельгия" },
            new Airport { Id = 36, Code = "CPH", NameAz = "Kopenhagen Hava Limanı", NameEn = "Copenhagen Airport", NameRu = "Копенгагенский аэропорт", CityAz = "Kopenhagen", CityEn = "Copenhagen", CityRu = "Копенгаген", CountryAz = "Danimarka", CountryEn = "Denmark", CountryRu = "Дания" },
            new Airport { Id = 37, Code = "LIS", NameAz = "Lissabon Humberto Delgado Hava Limanı", NameEn = "Lisbon Humberto Delgado Airport", NameRu = "Аэропорт имени Умберту Делгаду", CityAz = "Lissabon", CityEn = "Lisbon", CityRu = "Лиссабон", CountryAz = "Portuqaliya", CountryEn = "Portugal", CountryRu = "Португалия" },
            new Airport { Id = 38, Code = "OPO", NameAz = "Porto Fransisko Sá Karneiro Hava Limanı", NameEn = "Porto Francisco Sa Carneiro Airport", NameRu = "Аэропорт имени Франсишку Са Карнейру", CityAz = "Porto", CityEn = "Porto", CityRu = "Порту", CountryAz = "Portuqaliya", CountryEn = "Portugal", CountryRu = "Португалия" },
            new Airport { Id = 39, Code = "DUB", NameAz = "Dublin Hava Limanı", NameEn = "Dublin Airport", NameRu = "Дублинский аэропорт", CityAz = "Dublin", CityEn = "Dublin", CityRu = "Дублин", CountryAz = "İrlandiya", CountryEn = "Ireland", CountryRu = "Ирландия" },
            new Airport { Id = 40, Code = "PRG", NameAz = "Praqa Vatslav Havel Hava Limanı", NameEn = "Prague Vaclav Havel Airport", NameRu = "Аэропорт имени Вацлава Гавела", CityAz = "Praqa", CityEn = "Prague", CityRu = "Прага", CountryAz = "Çexiya", CountryEn = "Czech Republic", CountryRu = "Чехия" },
            new Airport { Id = 41, Code = "BUD", NameAz = "Budapeşt Ferents List Hava Limanı", NameEn = "Budapest Ferenc Liszt International Airport", NameRu = "Международный аэропорт имени Ференца Листа", CityAz = "Budapeşt", CityEn = "Budapest", CityRu = "Будапешт", CountryAz = "Macarıstan", CountryEn = "Hungary", CountryRu = "Венгрия" },
            new Airport { Id = 42, Code = "WAW", NameAz = "Varşava Şopen Hava Limanı", NameEn = "Warsaw Chopin Airport", NameRu = "Аэропорт имени Фредерика Шопена", CityAz = "Varşava", CityEn = "Warsaw", CityRu = "Варшава", CountryAz = "Polşa", CountryEn = "Poland", CountryRu = "Польша" },
            new Airport { Id = 43, Code = "SOF", NameAz = "Sofiya Hava Limanı", NameEn = "Sofia Airport", NameRu = "Аэропорт София", CityAz = "Sofiya", CityEn = "Sofia", CityRu = "София", CountryAz = "Bolqarıstan", CountryEn = "Bulgaria", CountryRu = "Болгария" },
            new Airport { Id = 44, Code = "OTP", NameAz = "Henri Koandă Beynəlxalq Hava Limanı", NameEn = "Henri Coanda International Airport", NameRu = "Международный аэропорт имени Анри Коанды", CityAz = "Buxarest", CityEn = "Bucharest", CityRu = "Бухарест", CountryAz = "Rumıniya", CountryEn = "Romania", CountryRu = "Румыния" },
            new Airport { Id = 45, Code = "BEG", NameAz = "Nikola Tesla Belqrad Hava Limanı", NameEn = "Belgrade Nikola Tesla Airport", NameRu = "Аэропорт Белград имени Николы Теслы", CityAz = "Belqrad", CityEn = "Belgrade", CityRu = "Белград", CountryAz = "Serbiya", CountryEn = "Serbia", CountryRu = "Сербия" },
            new Airport { Id = 46, Code = "ZAG", NameAz = "Franjo Tuđman Zagreb Hava Limanı", NameEn = "Franjo Tudman Zagreb Airport", NameRu = "Аэропорт Загреб имени Франьо Туджмана", CityAz = "Zaqreb", CityEn = "Zagreb", CityRu = "Загреб", CountryAz = "Xorvatiya", CountryEn = "Croatia", CountryRu = "Хорватия" },
            new Airport { Id = 47, Code = "TIA", NameAz = "Tirana Beynəlxalq Hava Limanı", NameEn = "Tirana International Airport", NameRu = "Международный аэропорт Тирана", CityAz = "Tirana", CityEn = "Tirana", CityRu = "Тирана", CountryAz = "Albaniya", CountryEn = "Albania", CountryRu = "Албания" },
            new Airport { Id = 48, Code = "SKP", NameAz = "Skopye Beynəlxalq Hava Limanı", NameEn = "Skopje International Airport", NameRu = "Международный аэропорт Скопье", CityAz = "Skopye", CityEn = "Skopje", CityRu = "Скопье", CountryAz = "Şimali Makedoniya", CountryEn = "North Macedonia", CountryRu = "Северная Македония" },
            new Airport { Id = 49, Code = "ALA", NameAz = "Almatı Beynəlxalq Hava Limanı", NameEn = "Almaty International Airport", NameRu = "Международный аэропорт Алматы", CityAz = "Almatı", CityEn = "Almaty", CityRu = "Алматы", CountryAz = "Qazaxıstan", CountryEn = "Kazakhstan", CountryRu = "Казахстан" },
            new Airport { Id = 50, Code = "NQZ", NameAz = "Astana Beynəlxalq Hava Limanı", NameEn = "Astana International Airport", NameRu = "Международный аэропорт Астана", CityAz = "Astana", CityEn = "Astana", CityRu = "Астана", CountryAz = "Qazaxıstan", CountryEn = "Kazakhstan", CountryRu = "Казахстан" },
            
            // 51-75
            new Airport { Id = 51, Code = "TAS", NameAz = "Daşkənd Beynəlxalq Hava Limanı", NameEn = "Tashkent International Airport", NameRu = "Международный аэропорт Ташкент", CityAz = "Daşkənd", CityEn = "Tashkent", CityRu = "Ташкент", CountryAz = "Özbəkistan", CountryEn = "Uzbekistan", CountryRu = "Узбекистан" },
            new Airport { Id = 52, Code = "ASB", NameAz = "Aşgabat Beynəlxalq Hava Limanı", NameEn = "Ashgabat International Airport", NameRu = "Международный аэропорт Ашхабад", CityAz = "Aşgabat", CityEn = "Ashgabat", CityRu = "Ашхабад", CountryAz = "Türkmənistan", CountryEn = "Turkmenistan", CountryRu = "Туркменистан" },
            new Airport { Id = 53, Code = "DYU", NameAz = "Düşənbə Beynəlxalq Hava Limanı", NameEn = "Dushanbe International Airport", NameRu = "Международный аэропорт Душанбе", CityAz = "Düşənbə", CityEn = "Dushanbe", CityRu = "Душанбе", CountryAz = "Tacikistan", CountryEn = "Tajikistan", CountryRu = "Таджикистан" },
            new Airport { Id = 54, Code = "FRU", NameAz = "Manas Beynəlxalq Hava Limanı", NameEn = "Manas International Airport", NameRu = "Международный аэропорт Манас", CityAz = "Bişkek", CityEn = "Bishkek", CityRu = "Бишкек", CountryAz = "Qırğızıstan", CountryEn = "Kyrgyzstan", CountryRu = "Кыргызстан" },
            new Airport { Id = 55, Code = "IKA", NameAz = "İmam Xomeyni Beynəlxalq Hava Limanı", NameEn = "Imam Khomeini International Airport", NameRu = "Международный аэропорт имени Имама Хомейни", CityAz = "Tehran", CityEn = "Tehran", CityRu = "Тегеран", CountryAz = "İran", CountryEn = "Iran", CountryRu = "Иран" },
            new Airport { Id = 56, Code = "THR", NameAz = "Mehrabad Beynəlxalq Hava Limanı", NameEn = "Mehrabad International Airport", NameRu = "Международный аэропорт Мехрабад", CityAz = "Tehran", CityEn = "Tehran", CityRu = "Тегеран", CountryAz = "İran", CountryEn = "Iran", CountryRu = "Иран" },
            new Airport { Id = 57, Code = "TBZ", NameAz = "Təbriz Beynəlxalq Hava Limanı", NameEn = "Tabriz International Airport", NameRu = "Международный аэропорт Тебриз", CityAz = "Təbriz", CityEn = "Tabriz", CityRu = "Тебриз", CountryAz = "İran", CountryEn = "Iran", CountryRu = "Иран" },
            new Airport { Id = 58, Code = "BGW", NameAz = "Bağdad Beynəlxalq Hava Limanı", NameEn = "Baghdad International Airport", NameRu = "Международный аэропорт Багдад", CityAz = "Bağdad", CityEn = "Baghdad", CityRu = "Багдад", CountryAz = "İraq", CountryEn = "Iraq", CountryRu = "Ирак" },
            new Airport { Id = 59, Code = "EBL", NameAz = "Ərbil Beynəlxalq Hava Limanı", NameEn = "Erbil International Airport", NameRu = "Международный аэропорт Эрбиль", CityAz = "Ərbil", CityEn = "Erbil", CityRu = "Эрбиль", CountryAz = "İraq", CountryEn = "Iraq", CountryRu = "Ирак" },
            new Airport { Id = 60, Code = "SHJ", NameAz = "Şarja Beynəlxalq Hava Limanı", NameEn = "Sharjah International Airport", NameRu = "Международный аэропорт Шарджа", CityAz = "Şarja", CityEn = "Sharjah", CityRu = "Шарджа", CountryAz = "BƏƏ", CountryEn = "United Arab Emirates", CountryRu = "Объединённые Арабские Эмираты" },
            new Airport { Id = 61, Code = "KWI", NameAz = "Küveyt Beynəlxalq Hava Limanı", NameEn = "Kuwait International Airport", NameRu = "Международный аэропорт Кувейт", CityAz = "Küveyt", CityEn = "Kuwait City", CityRu = "Кувейт", CountryAz = "Küveyt", CountryEn = "Kuwait", CountryRu = "Кувейт" },
            new Airport { Id = 62, Code = "MCT", NameAz = "Maskat Beynəlxalq Hava Limanı", NameEn = "Muscat International Airport", NameRu = "Международный аэропорт Маскат", CityAz = "Maskat", CityEn = "Muscat", CityRu = "Маскат", CountryAz = "Oman", CountryEn = "Oman", CountryRu = "Оман" },
            new Airport { Id = 63, Code = "BAH", NameAz = "Bəhreyn Beynəlxalq Hava Limanı", NameEn = "Bahrain International Airport", NameRu = "Международный аэропорт Бахрейн", CityAz = "Manama", CityEn = "Manama", CityRu = "Манама", CountryAz = "Bəhreyn", CountryEn = "Bahrain", CountryRu = "Бахрейн" },
            new Airport { Id = 64, Code = "AMM", NameAz = "Kral Hüseyn Beynəlxalq Hava Limanı", NameEn = "Queen Alia International Airport", NameRu = "Международный аэропорт имени короля Хусейна", CityAz = "Əmman", CityEn = "Amman", CityRu = "Амман", CountryAz = "İordaniya", CountryEn = "Jordan", CountryRu = "Иордания" },
            new Airport { Id = 65, Code = "BEY", NameAz = "Rafik Hariri Beynəlxalq Hava Limanı", NameEn = "Rafic Hariri International Airport", NameRu = "Международный аэропорт имени Рафика Харири", CityAz = "Beyrut", CityEn = "Beirut", CityRu = "Бейрут", CountryAz = "Livan", CountryEn = "Lebanon", CountryRu = "Ливан" },
            new Airport { Id = 66, Code = "TLV", NameAz = "Ben Qurion Beynəlxalq Hava Limanı", NameEn = "Ben Gurion International Airport", NameRu = "Международный аэропорт Бен-Гурион", CityAz = "Tel-Əviv", CityEn = "Tel Aviv", CityRu = "Тель-Авив", CountryAz = "İsrail", CountryEn = "Israel", CountryRu = "Израиль" },
            new Airport { Id = 67, Code = "CMN", NameAz = "Məhəmməd V Beynəlxalq Hava Limanı", NameEn = "Mohammed V International Airport", NameRu = "Международный аэропорт имени Мухаммеда V", CityAz = "Kasablanka", CityEn = "Casablanca", CityRu = "Касабланка", CountryAz = "Mərakeş", CountryEn = "Morocco", CountryRu = "Марокко" },
            new Airport { Id = 68, Code = "ALG", NameAz = "Hüari Bumedien Hava Limanı", NameEn = "Houari Boumediene Airport", NameRu = "Аэропорт имени Хуари Бумедьена", CityAz = "Əlcəzair", CityEn = "Algiers", CityRu = "Алжир", CountryAz = "Əlcəzair", CountryEn = "Algeria", CountryRu = "Алжир" },
            new Airport { Id = 69, Code = "EDI", NameAz = "Edinburq Hava Limanı", NameEn = "Edinburgh Airport", NameRu = "Аэропорт Эдинбург", CityAz = "Edinburq", CityEn = "Edinburgh", CityRu = "Эдинбург", CountryAz = "Böyük Britaniya", CountryEn = "United Kingdom", CountryRu = "Великобритания" },
            new Airport { Id = 70, Code = "MAN", NameAz = "Mançester Hava Limanı", NameEn = "Manchester Airport", NameRu = "Аэропорт Манчестер", CityAz = "Mançester", CityEn = "Manchester", CityRu = "Манчестер", CountryAz = "Böyük Britaniya", CountryEn = "United Kingdom", CountryRu = "Великобритания" },
            new Airport { Id = 71, Code = "GLA", NameAz = "Qlazqo Hava Limanı", NameEn = "Glasgow Airport", NameRu = "Аэропорт Глазго", CityAz = "Qlazqo", CityEn = "Glasgow", CityRu = "Глазго", CountryAz = "Böyük Britaniya", CountryEn = "United Kingdom", CountryRu = "Великобритания" },
            new Airport { Id = 72, Code = "ZRH", NameAz = "Sürix Hava Limanı", NameEn = "Zurich Airport", NameRu = "Цюрихский аэропорт", CityAz = "Sürix", CityEn = "Zurich", CityRu = "Цюрих", CountryAz = "İsveçrə", CountryEn = "Switzerland", CountryRu = "Швейцария" },
            new Airport { Id = 73, Code = "ARN", NameAz = "Stokholm Arlanda Hava Limanı", NameEn = "Stockholm Arlanda Airport", NameRu = "Аэропорт Стокгольм Арланда", CityAz = "Stokholm", CityEn = "Stockholm", CityRu = "Стокгольм", CountryAz = "İsveç", CountryEn = "Sweden", CountryRu = "Швеция" },
            new Airport { Id = 74, Code = "OSL", NameAz = "Oslo Qardermoen Hava Limanı", NameEn = "Oslo Gardermoen Airport", NameRu = "Аэропорт Осло Гардермуэн", CityAz = "Oslo", CityEn = "Oslo", CityRu = "Осло", CountryAz = "Norveç", CountryEn = "Norway", CountryRu = "Норвегия" },
            new Airport { Id = 75, Code = "HEL", NameAz = "Helsinki-Vantaa Hava Limanı", NameEn = "Helsinki-Vantaa Airport", NameRu = "Аэропорт Хельсинки-Вантаа", CityAz = "Helsinki", CityEn = "Helsinki", CityRu = "Хельсинки", CountryAz = "Finlandiya", CountryEn = "Finland", CountryRu = "Финляндия" },
            
            // 76-100
            new Airport { Id = 76, Code = "IAD", NameAz = "Vaşinqton Dulles Beynəlxalq Hava Limanı", NameEn = "Washington Dulles International Airport", NameRu = "Международный аэропорт Вашингтон Даллес", CityAz = "Vaşinqton", CityEn = "Washington", CityRu = "Вашингтон", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 77, Code = "SFO", NameAz = "San-Fransisko Beynəlxalq Hava Limanı", NameEn = "San Francisco International Airport", NameRu = "Международный аэропорт Сан-Франциско", CityAz = "San-Fransisko", CityEn = "San Francisco", CityRu = "Сан-Франциско", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 78, Code = "ICN", NameAz = "İnçon Beynəlxalq Hava Limanı", NameEn = "Incheon International Airport", NameRu = "Международный аэропорт Инчхон", CityAz = "Seul", CityEn = "Seoul", CityRu = "Сеул", CountryAz = "Cənubi Koreya", CountryEn = "South Korea", CountryRu = "Южная Корея" },
            new Airport { Id = 79, Code = "PEK", NameAz = "Pekin Kapital Beynəlxalq Hava Limanı", NameEn = "Beijing Capital International Airport", NameRu = "Международный аэропорт Пекин Столичный", CityAz = "Pekin", CityEn = "Beijing", CityRu = "Пекин", CountryAz = "Çin", CountryEn = "China", CountryRu = "Китай" },
            new Airport { Id = 80, Code = "LGW", NameAz = "Qetvikk Hava Limanı", NameEn = "Gatwick Airport", NameRu = "Аэропорт Гатвик", CityAz = "London", CityEn = "London", CityRu = "Лондон", CountryAz = "Böyük Britaniya", CountryEn = "United Kingdom", CountryRu = "Великобритания" },
            new Airport { Id = 81, Code = "ORY", NameAz = "Orli Hava Limanı", NameEn = "Orly Airport", NameRu = "Аэропорт Орли", CityAz = "Paris", CityEn = "Paris", CityRu = "Париж", CountryAz = "Fransa", CountryEn = "France", CountryRu = "Франция" },
            new Airport { Id = 82, Code = "MXP", NameAz = "Milan Malpensa Hava Limanı", NameEn = "Milan Malpensa Airport", NameRu = "Аэропорт Милан Мальпенса", CityAz = "Milan", CityEn = "Milan", CityRu = "Милан", CountryAz = "İtaliya", CountryEn = "Italy", CountryRu = "Италия" },
            new Airport { Id = 83, Code = "LIN", NameAz = "Milan Linate Hava Limanı", NameEn = "Milan Linate Airport", NameRu = "Аэропорт Милан Линате", CityAz = "Milan", CityEn = "Milan", CityRu = "Милан", CountryAz = "İtaliya", CountryEn = "Italy", CountryRu = "Италия" },
            new Airport { Id = 84, Code = "VCE", NameAz = "Venesiya Marko Polo Hava Limanı", NameEn = "Venice Marco Polo Airport", NameRu = "Аэропорт Венеция Марко Поло", CityAz = "Venesiya", CityEn = "Venice", CityRu = "Венеция", CountryAz = "İtaliya", CountryEn = "Italy", CountryRu = "Италия" },
            new Airport { Id = 85, Code = "NAP", NameAz = "Neapol Beynəlxalq Hava Limanı", NameEn = "Naples International Airport", NameRu = "Международный аэропорт Неаполь", CityAz = "Neapol", CityEn = "Naples", CityRu = "Неаполь", CountryAz = "İtaliya", CountryEn = "Italy", CountryRu = "Италия" },
            new Airport { Id = 86, Code = "GVA", NameAz = "Cenevrə Hava Limanı", NameEn = "Geneva Airport", NameRu = "Аэропорт Женева", CityAz = "Cenevrə", CityEn = "Geneva", CityRu = "Женева", CountryAz = "İsveçrə", CountryEn = "Switzerland", CountryRu = "Швейцария" },
            new Airport { Id = 87, Code = "BSL", NameAz = "Bazel-Miluz-Frayburq Hava Limanı", NameEn = "EuroAirport Basel-Mulhouse-Freiburg", NameRu = "Аэропорт Базель-Мюлуз-Фрайбург", CityAz = "Bazel", CityEn = "Basel", CityRu = "Базель", CountryAz = "İsveçrə", CountryEn = "Switzerland", CountryRu = "Швейцария" },
            new Airport { Id = 88, Code = "MIA", NameAz = "Mayami Beynəlxalq Hava Limanı", NameEn = "Miami International Airport", NameRu = "Международный аэропорт Майами", CityAz = "Mayami", CityEn = "Miami", CityRu = "Майами", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 89, Code = "ATL", NameAz = "Hartsfild-Cekson Atlanta Beynəlxalq Hava Limanı", NameEn = "Hartsfield-Jackson Atlanta International Airport", NameRu = "Международный аэропорт Хартсфилд-Джексон Атланта", CityAz = "Atlanta", CityEn = "Atlanta", CityRu = "Атланта", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 90, Code = "DFW", NameAz = "Dallas/Fort Uort Beynəlxalq Hava Limanı", NameEn = "Dallas/Fort Worth International Airport", NameRu = "Международный аэропорт Даллас/Форт-Уэрт", CityAz = "Dallas", CityEn = "Dallas", CityRu = "Даллас", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 91, Code = "SEA", NameAz = "Sietl-Takoma Beynəlxalq Hava Limanı", NameEn = "Seattle-Tacoma International Airport", NameRu = "Международный аэропорт Сиэтл-Такома", CityAz = "Sietl", CityEn = "Seattle", CityRu = "Сиэтл", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 92, Code = "LAS", NameAz = "Harri Rid Beynəlxalq Hava Limanı", NameEn = "Harry Reid International Airport", NameRu = "Международный аэропорт Гарри Рида", CityAz = "Las Veqas", CityEn = "Las Vegas", CityRu = "Лас-Вегас", CountryAz = "ABŞ", CountryEn = "United States", CountryRu = "США" },
            new Airport { Id = 93, Code = "YVR", NameAz = "Vankuver Beynəlxalq Hava Limanı", NameEn = "Vancouver International Airport", NameRu = "Международный аэропорт Ванкувер", CityAz = "Vankuver", CityEn = "Vancouver", CityRu = "Ванкувер", CountryAz = "Kanada", CountryEn = "Canada", CountryRu = "Канада" },
            new Airport { Id = 94, Code = "YUL", NameAz = "Montreal-Pyer Eliot Trüdo Beynəlxalq Hava Limanı", NameEn = "Montreal-Pierre Elliott Trudeau International Airport", NameRu = "Международный аэропорт Монреаль-Трюдо", CityAz = "Montreal", CityEn = "Montreal", CityRu = "Монреаль", CountryAz = "Kanada", CountryEn = "Canada", CountryRu = "Канада" },
            new Airport { Id = 95, Code = "GRU", NameAz = "San-Paulu-Quarulos Beynəlxalq Hava Limanı", NameEn = "Sao Paulo-Guarulhos International Airport", NameRu = "Международный аэропорт Сан-Паулу-Гуарульос", CityAz = "San-Paulu", CityEn = "Sao Paulo", CityRu = "Сан-Паулу", CountryAz = "Braziliya", CountryEn = "Brazil", CountryRu = "Бразилия" },
            new Airport { Id = 96, Code = "GIG", NameAz = "Rio-de-Janeyro-Qaleao Beynəlxalq Hava Limanı", NameEn = "Rio de Janeiro-Galeao International Airport", NameRu = "Международный аэропорт Рио-де-Жанейро-Галеан", CityAz = "Rio-de-Janeyro", CityEn = "Rio de Janeiro", CityRu = "Рио-де-Жанейро", CountryAz = "Braziliya", CountryEn = "Brazil", CountryRu = "Бразилия" },
            new Airport { Id = 97, Code = "MEX", NameAz = "Meksiko Siti Beynəlxalq Hava Limanı", NameEn = "Mexico City International Airport", NameRu = "Международный аэропорт Мехико", CityAz = "Meksiko Siti", CityEn = "Mexico City", CityRu = "Мехико", CountryAz = "Meksika", CountryEn = "Mexico", CountryRu = "Мексика" },
            new Airport { Id = 98, Code = "SCL", NameAz = "Arturo Merino Benitez Beynəlxalq Hava Limanı", NameEn = "Arturo Merino Benitez International Airport", NameRu = "Международный аэропорт Артуро Мерино Бенитес", CityAz = "Santyaqo", CityEn = "Santiago", CityRu = "Сантьяго", CountryAz = "Çili", CountryEn = "Chile", CountryRu = "Чили" },
            new Airport { Id = 99, Code = "EZE", NameAz = "Ministro Pistarini Beynəlxalq Hava Limanı", NameEn = "Ministro Pistarini International Airport", NameRu = "Международный аэропорт Министро Пистарини", CityAz = "Buenos-Ayres", CityEn = "Buenos Aires", CityRu = "Буэнос-Айрес", CountryAz = "Argentina", CountryEn = "Argentina", CountryRu = "Аргентина" },
            new Airport { Id = 100, Code = "BOG", NameAz = "El Dorado Beynəlxalq Hava Limanı", NameEn = "El Dorado International Airport", NameRu = "Международный аэропорт Эльдорадо", CityAz = "Baqota", CityEn = "Bogota", CityRu = "Богота", CountryAz = "Kolumbiya", CountryEn = "Colombia", CountryRu = "Колумбия" }
        );
    }


    // ── Aircrafts ────────────────────────────────────────────────────────
    private static void SeedAircrafts(ModelBuilder mb)
    {
        mb.Entity<Aircraft>().HasData(
            new Aircraft { Id = 1,  Model = "Airbus A320"               },
            new Aircraft { Id = 2,  Model = "Airbus A321"               },
            new Aircraft { Id = 3,  Model = "Airbus A330"               },
            new Aircraft { Id = 4,  Model = "Boeing 737-800"            },
            new Aircraft { Id = 5,  Model = "Boeing 777-300ER"          },
            new Aircraft { Id = 6,  Model = "Airbus A340-300"           },
            new Aircraft { Id = 7,  Model = "Airbus A350-900"           },
            new Aircraft { Id = 8,  Model = "Airbus A380-800"           },
            new Aircraft { Id = 9,  Model = "Boeing 737 MAX 8"          },
            new Aircraft { Id = 10, Model = "Boeing 747-8"              },
            new Aircraft { Id = 11, Model = "Boeing 787-9 Dreamliner"   },
            new Aircraft { Id = 12, Model = "Boeing 767-300ER"          },
            new Aircraft { Id = 13, Model = "Embraer E190-E2"           }
        );
    }

    // ── AircraftCabins ───────────────────────────────────────────────────
    private static void SeedAircraftCabins(ModelBuilder mb)
    {
        mb.Entity<AircraftCabin>().HasData(
            // Airbus A320 (Id=1)
            new AircraftCabin { Id = 1,  AircraftId = 1, CabinClass = CabinClass.Economy,  Layout = "3-3",   Rows = 30,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[\"B\",\"E\"]" },
            new AircraftCabin { Id = 2,  AircraftId = 1, CabinClass = CabinClass.Business,  Layout = "2-2",  Rows = 5,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[]" },
            // Airbus A321 (Id=2)
            new AircraftCabin { Id = 3,  AircraftId = 2, CabinClass = CabinClass.Economy,  Layout = "3-3",   Rows = 35,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[\"B\",\"E\"]" },
            new AircraftCabin { Id = 4,  AircraftId = 2, CabinClass = CabinClass.Business,  Layout = "2-2",  Rows = 7,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[]" },
            // Airbus A330 (Id=3)
            new AircraftCabin { Id = 5,  AircraftId = 3, CabinClass = CabinClass.Economy,  Layout = "2-4-2", Rows = 40,
                SeatLettersJson = "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 6,  AircraftId = 3, CabinClass = CabinClass.PremiumEconomy, Layout = "2-3-2", Rows = 6,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"C\",\"H\"]", MiddleSeatsJson = "[\"D\",\"E\",\"F\"]" },
            new AircraftCabin { Id = 7,  AircraftId = 3, CabinClass = CabinClass.Business, Layout = "1-2-1", Rows = 8,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },
            // Boeing 737-800 (Id=4)
            new AircraftCabin { Id = 8,  AircraftId = 4, CabinClass = CabinClass.Economy,  Layout = "3-3",   Rows = 30,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[\"B\",\"E\"]" },
            new AircraftCabin { Id = 9,  AircraftId = 4, CabinClass = CabinClass.Business,  Layout = "2-2",  Rows = 4,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[]" },
            // Boeing 777-300ER (Id=5)
            new AircraftCabin { Id = 10, AircraftId = 5, CabinClass = CabinClass.Economy,  Layout = "3-4-3", Rows = 45,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"C\",\"D\",\"G\",\"H\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 11, AircraftId = 5, CabinClass = CabinClass.PremiumEconomy, Layout = "2-4-2", Rows = 8,
                SeatLettersJson = "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 12, AircraftId = 5, CabinClass = CabinClass.Business,  Layout = "1-2-1", Rows = 10,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },
            new AircraftCabin { Id = 13, AircraftId = 5, CabinClass = CabinClass.First,     Layout = "1-2-1", Rows = 2,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },

            // Airbus A340-300 (Id=6) - Long-haul widebody
            new AircraftCabin { Id = 14, AircraftId = 6, CabinClass = CabinClass.Economy, Layout = "2-4-2", Rows = 38,
                SeatLettersJson = "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 15, AircraftId = 6, CabinClass = CabinClass.PremiumEconomy, Layout = "2-3-2", Rows = 5,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"C\",\"H\"]", MiddleSeatsJson = "[\"D\",\"E\",\"F\"]" },
            new AircraftCabin { Id = 16, AircraftId = 6, CabinClass = CabinClass.Business, Layout = "1-2-1", Rows = 9,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },

            // Airbus A350-900 (Id=7) - Modern widebody
            new AircraftCabin { Id = 17, AircraftId = 7, CabinClass = CabinClass.Economy, Layout = "3-3-3", Rows = 42,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\"]",
                WindowSeatsJson = "[\"A\",\"J\"]", AisleSeatsJson = "[\"C\",\"D\",\"F\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"H\"]" },
            new AircraftCabin { Id = 18, AircraftId = 7, CabinClass = CabinClass.PremiumEconomy, Layout = "2-4-2", Rows = 7,
                SeatLettersJson = "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 19, AircraftId = 7, CabinClass = CabinClass.Business, Layout = "1-2-1", Rows = 10,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },

            // Airbus A380-800 (Id=8) - Superjumbo double-deck
            new AircraftCabin { Id = 20, AircraftId = 8, CabinClass = CabinClass.Economy, Layout = "3-4-3", Rows = 55,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"C\",\"D\",\"G\",\"H\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 21, AircraftId = 8, CabinClass = CabinClass.PremiumEconomy, Layout = "2-4-2", Rows = 10,
                SeatLettersJson = "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 22, AircraftId = 8, CabinClass = CabinClass.Business, Layout = "1-2-1", Rows = 12,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },
            new AircraftCabin { Id = 23, AircraftId = 8, CabinClass = CabinClass.First, Layout = "1-2-1", Rows = 3,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },

            // Boeing 737 MAX 8 (Id=9) - Modern narrowbody
            new AircraftCabin { Id = 24, AircraftId = 9, CabinClass = CabinClass.Economy, Layout = "3-3", Rows = 32,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[\"B\",\"E\"]" },
            new AircraftCabin { Id = 25, AircraftId = 9, CabinClass = CabinClass.Business, Layout = "2-2", Rows = 5,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[]" },

            // Boeing 747-8 (Id=10) - Queen of the Skies
            new AircraftCabin { Id = 26, AircraftId = 10, CabinClass = CabinClass.Economy, Layout = "3-4-3", Rows = 50,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"C\",\"D\",\"G\",\"H\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 27, AircraftId = 10, CabinClass = CabinClass.PremiumEconomy, Layout = "2-4-2", Rows = 8,
                SeatLettersJson = "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"F\",\"J\"]" },
            new AircraftCabin { Id = 28, AircraftId = 10, CabinClass = CabinClass.Business, Layout = "2-2-2", Rows = 11,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"F\",\"G\",\"J\"]",
                WindowSeatsJson = "[\"A\",\"J\"]", AisleSeatsJson = "[\"C\",\"D\",\"F\",\"G\"]", MiddleSeatsJson = "[]" },
            new AircraftCabin { Id = 29, AircraftId = 10, CabinClass = CabinClass.First, Layout = "1-1-1", Rows = 2,
                SeatLettersJson = "[\"A\",\"D\",\"G\"]",
                WindowSeatsJson = "[\"A\",\"G\"]", AisleSeatsJson = "[\"D\"]", MiddleSeatsJson = "[]" },

            // Boeing 787-9 Dreamliner (Id=11) - Modern fuel-efficient widebody
            new AircraftCabin { Id = 30, AircraftId = 11, CabinClass = CabinClass.Economy, Layout = "3-3-3", Rows = 44,
                SeatLettersJson = "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\"]",
                WindowSeatsJson = "[\"A\",\"J\"]", AisleSeatsJson = "[\"C\",\"D\",\"F\",\"G\"]", MiddleSeatsJson = "[\"B\",\"E\",\"H\"]" },
            new AircraftCabin { Id = 31, AircraftId = 11, CabinClass = CabinClass.PremiumEconomy, Layout = "2-3-2", Rows = 8,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"C\",\"H\"]", MiddleSeatsJson = "[\"D\",\"E\",\"F\"]" },
            new AircraftCabin { Id = 32, AircraftId = 11, CabinClass = CabinClass.Business, Layout = "1-2-1", Rows = 9,
                SeatLettersJson = "[\"A\",\"D\",\"G\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" },

            // Boeing 767-300ER (Id=12) - Widebody workhorse
            new AircraftCabin { Id = 33, AircraftId = 12, CabinClass = CabinClass.Economy, Layout = "2-3-2", Rows = 36,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]",
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"C\",\"H\"]", MiddleSeatsJson = "[\"D\",\"E\",\"F\"]" },
            new AircraftCabin { Id = 34, AircraftId = 12, CabinClass = CabinClass.Business, Layout = "2-2-2", Rows = 6,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"F\",\"G\",\"J\"]",
                WindowSeatsJson = "[\"A\",\"J\"]", AisleSeatsJson = "[\"C\",\"D\",\"F\",\"G\"]", MiddleSeatsJson = "[]" },

            // Embraer E190-E2 (Id=13) - Regional jet
            new AircraftCabin { Id = 35, AircraftId = 13, CabinClass = CabinClass.Economy, Layout = "2-2", Rows = 25,
                SeatLettersJson = "[\"A\",\"C\",\"D\",\"F\"]",
                WindowSeatsJson = "[\"A\",\"F\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[]" },
            new AircraftCabin { Id = 36, AircraftId = 13, CabinClass = CabinClass.Business, Layout = "1-2", Rows = 4,
                SeatLettersJson = "[\"A\",\"C\",\"D\"]",
                WindowSeatsJson = "[\"A\"]", AisleSeatsJson = "[\"C\",\"D\"]", MiddleSeatsJson = "[]" }
        );
    }


    // ── Flights — Initial demo dataset (6 flights, no separate return-leg rows) ─
    // These 6 rows are development/testing seed data only.
    // The Admin Panel will create, edit, schedule and remove production flights.
    // This block can be safely replaced by admin-managed data without any
    // architectural changes — it is purely initial demo content.
    //
    // Round Trip flights (EA102, EA201) carry their return leg on the SAME row
    // via the Return* columns. There are NO separate EA102R / EA201R rows.
    //
    // Aircraft IDs : A320=1, A321=2, A350-900=7, B777-300ER=5, E190-E2=13
    // Airport IDs  : GYD=1, IST=2, DXB=4, AUH=5, LHR=10, FRA=7, JFK=15
    //
    // Outbound DurationMinutes (actual flight time, UTC):
    //   EA101          GYD(+4)09:00 → IST(+3)11:30   local 09:00→11:30  = 150 min  (2h 30m)
    //   EA102          Round Trip product duration     = 150 min  (2h 30m)
    //   EA201          DXB(+4)08:30 → LHR(+1)13:15   UTC 04:30→12:15   = 465 min  (7h 45m)
    //   EA301          DXB(+4)10:00 → AUH(+4)11:10   UTC 06:00→07:10  =  70 min
    //   EA401          IST(+3)09:30 → JFK(-4)13:20   UTC 06:30→17:20  = 650 min
    //   EA501          LHR(+1)09:45 → FRA(+2)12:15   UTC 08:45→10:15  =  90 min
    //
    // Return DurationMinutes:
    //   EA102-ret      IST(+3)13:00 → GYD(+4)16:30   UTC 10:00→12:30  = 150 min
    //   EA201-ret      LHR(+1)10:00 → DXB(+4)20:45   UTC 09:00→16:45  = 465 min
    private static void SeedFlights(ModelBuilder mb)
    {
        static TimeOnly T(string t) => TimeOnly.Parse(t);
        static DateOnly D(int y, int m, int d) => new DateOnly(y, m, d);

        mb.Entity<Flight>().HasData(

            // ── EA101: GYD → IST  (One Way) ────────────────────────────
            new Flight
            {
                Id                 = 1,
                Airline            = "Eiphorus Airlines",
                FlightNumber       = "EA101",
                RouteFrom          = "GYD",
                RouteTo            = "IST",
                DepartureTime      = T("09:00"),
                ArrivalTime        = T("11:30"),
                DurationMinutes    = 210,
                FlightDate         = D(2026, 8, 20),
                PriceCurrency      = "USD",
                PriceEconomy       = 120,
                PriceBusiness      = 350,
                TripType           = TripType.OneWay,
                AircraftId         = 1,   // Airbus A320
                DepartureAirportId = 1,   // GYD
                ArrivalAirportId   = 2,   // IST
                Stops              = 0,
                Status             = FlightStatus.Scheduled
                // Return leg fields: null (One Way)
            },

            // ── EA102: GYD ↔ IST  (Round Trip — return leg embedded) ───
            new Flight
            {
                Id                 = 2,
                Airline            = "Eiphorus Airlines",
                FlightNumber       = "EA102",
                RouteFrom          = "GYD",
                RouteTo            = "IST",
                DepartureTime      = T("09:00"),
                ArrivalTime        = T("10:30"),   // IST — consistent with 2h 30m duration (UTC math)
                DurationMinutes    = 150,   // 2h 30m — round-trip product duration
                FlightDate         = D(2026, 8, 20),
                PriceCurrency      = "USD",
                PriceEconomy       = 130,
                PriceBusiness      = 370,
                TripType           = TripType.RoundTrip,
                AircraftId         = 1,   // Airbus A320
                DepartureAirportId = 1,   // GYD
                ArrivalAirportId   = 2,   // IST
                Stops              = 0,
                Status             = FlightStatus.Scheduled,
                // Return leg: IST(+3) 13:00 → GYD(+4) 16:30  on 2026-08-27  (same 2h 30m product duration)
                ReturnFlightDate         = D(2026, 8, 27),
                ReturnDepartureTime      = T("13:00"),
                ReturnArrivalTime        = T("16:30"),
                ReturnDurationMinutes    = 150,
                ReturnDepartureAirportId = 2,   // IST
                ReturnArrivalAirportId   = 1    // GYD
            },

            // ── EA201: DXB ↔ LHR  (Round Trip — return leg embedded) ───
            new Flight
            {
                Id                 = 3,
                Airline            = "Eiphorus Airlines",
                FlightNumber       = "EA201",
                RouteFrom          = "DXB",
                RouteTo            = "LHR",
                DepartureTime      = T("08:30"),
                ArrivalTime        = T("13:15"),
                DurationMinutes    = 465,
                FlightDate         = D(2026, 8, 25),
                PriceCurrency      = "USD",
                PriceEconomy       = 450,
                PriceBusiness      = 1200,
                PriceFirst         = 2500,
                TripType           = TripType.RoundTrip,
                AircraftId         = 5,   // Boeing 777-300ER
                DepartureAirportId = 4,   // DXB
                ArrivalAirportId   = 10,  // LHR
                Stops              = 0,
                Status             = FlightStatus.Scheduled,
                // Return leg: LHR(+1) 10:00 → DXB(+4) 20:45  on 2026-09-01
                ReturnFlightDate         = D(2026, 9, 1),
                ReturnDepartureTime      = T("10:00"),
                ReturnArrivalTime        = T("20:45"),
                ReturnDurationMinutes    = 465,
                ReturnDepartureAirportId = 10,  // LHR
                ReturnArrivalAirportId   = 4    // DXB
            },

            // ── EA301: DXB → AUH  (One Way) ────────────────────────────
            new Flight
            {
                Id                 = 4,
                Airline            = "Eiphorus Airlines",
                FlightNumber       = "EA301",
                RouteFrom          = "DXB",
                RouteTo            = "AUH",
                DepartureTime      = T("10:00"),
                ArrivalTime        = T("11:10"),
                DurationMinutes    = 70,
                FlightDate         = D(2026, 8, 28),
                PriceCurrency      = "USD",
                PriceEconomy       = 80,
                PriceBusiness      = 150,
                TripType           = TripType.OneWay,
                AircraftId         = 13,  // Embraer E190-E2
                DepartureAirportId = 4,   // DXB
                ArrivalAirportId   = 5,   // AUH
                Stops              = 0,
                Status             = FlightStatus.Scheduled
            },

            // ── EA401: IST → JFK  (One Way) ────────────────────────────
            new Flight
            {
                Id                 = 5,
                Airline            = "Eiphorus Airlines",
                FlightNumber       = "EA401",
                RouteFrom          = "IST",
                RouteTo            = "JFK",
                DepartureTime      = T("09:30"),
                ArrivalTime        = T("13:20"),
                DurationMinutes    = 650,
                FlightDate         = D(2026, 9, 5),
                PriceCurrency      = "USD",
                PriceEconomy       = 600,
                PriceBusiness      = 1800,
                PriceFirst         = 3500,
                TripType           = TripType.OneWay,
                AircraftId         = 7,   // Airbus A350-900
                DepartureAirportId = 2,   // IST
                ArrivalAirportId   = 15,  // JFK
                Stops              = 0,
                Status             = FlightStatus.Scheduled
            },

            // ── EA501: LHR → FRA  (One Way) ────────────────────────────
            new Flight
            {
                Id                 = 6,
                Airline            = "Eiphorus Airlines",
                FlightNumber       = "EA501",
                RouteFrom          = "LHR",
                RouteTo            = "FRA",
                DepartureTime      = T("09:45"),
                ArrivalTime        = T("12:15"),
                DurationMinutes    = 90,
                FlightDate         = D(2026, 9, 10),
                PriceCurrency      = "USD",
                PriceEconomy       = 110,
                PriceBusiness      = 280,
                TripType           = TripType.OneWay,
                AircraftId         = 2,   // Airbus A321
                DepartureAirportId = 10,  // LHR
                ArrivalAirportId   = 7,   // FRA
                Stops              = 0,
                Status             = FlightStatus.Scheduled
            }
        );
    }

    // ── ExtraOptions (baggage / meal / assistance) ────────────────────────
    private static void SeedExtraOptions(ModelBuilder mb)
    {
        mb.Entity<ExtraOption>().HasData(
            // Baggage
            new ExtraOption { Id = 1, Category = ExtraCategory.Baggage,    Title = "No extra baggage",    Description = "Travel with your standard baggage allowance.", Price = 0   },
            new ExtraOption { Id = 2, Category = ExtraCategory.Baggage,    Title = "20 kg Checked Bag",   Description = "One additional checked baggage.",              Price = 35  },
            new ExtraOption { Id = 3, Category = ExtraCategory.Baggage,    Title = "32 kg Checked Bag",   Description = "Maximum baggage allowance.",                   Price = 60  },
            // Meals
            new ExtraOption { Id = 4, Category = ExtraCategory.Meal,       Title = "Standard Meal",       Description = "Included with your ticket.",                  Price = 0   },
            new ExtraOption { Id = 5, Category = ExtraCategory.Meal,       Title = "Vegetarian Meal",     Description = "Fresh vegetarian menu.",                      Price = 12  },
            new ExtraOption { Id = 6, Category = ExtraCategory.Meal,       Title = "Premium Meal",        Description = "Chef's special selection.",                   Price = 25  },
            // Assistance
            new ExtraOption { Id = 7, Category = ExtraCategory.Assistance, Title = "No assistance",       Description = "No additional service.",                      Price = 0   },
            new ExtraOption { Id = 8, Category = ExtraCategory.Assistance, Title = "Wheelchair Assistance",Description = "Airport wheelchair support.",                Price = 0   },
            new ExtraOption { Id = 9, Category = ExtraCategory.Assistance, Title = "Medical Assistance",  Description = "Additional airport assistance.",              Price = 0   }
        );
    }

    // ── SystemSettings (default cancellation/refund rules and system defaults) ───
    private static void SeedSystemSettings(ModelBuilder mb)
    {
        mb.Entity<SystemSettings>().HasData(
            new SystemSettings
            {
                Id = 1,
                // Refund percentages
                RefundOver7Days = 100,
                Refund24hTo7d = 80,
                Refund3hTo24h = 50,
                // Cancellation policies
                AllowCancellationUnder3h = false,
                AllowCancellationAfterCheckin = false,
                // System defaults
                DefaultLanguage = "en",
                DefaultCurrency = "USD",
                DefaultTimezone = "UTC",
                // Timestamps
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }

    // ── Seat Type Pricing ────────────────────────────────────────────────
    private static void SeedSeatTypePricing(ModelBuilder mb)
    {
        mb.Entity<SeatTypePricing>().HasData(
            new SeatTypePricing
            {
                Id = 1,
                SeatType = SeatType.Window,
                Price = 15.00m,
                Currency = "USD",
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new SeatTypePricing
            {
                Id = 2,
                SeatType = SeatType.Middle,
                Price = 0.00m, // Free by default
                Currency = "USD",
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new SeatTypePricing
            {
                Id = 3,
                SeatType = SeatType.Aisle,
                Price = 10.00m,
                Currency = "USD",
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}
