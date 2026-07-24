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

    // ── Airports (flights.json'da kullanılan 5 havalimanı + diğerleri) ───
    private static void SeedAirports(ModelBuilder mb)
    {
        mb.Entity<Airport>().HasData(
            new Airport { Id = 1,  Code = "GYD", Name = "Heydar Aliyev International Airport", City = "Baku",      Country = "Azerbaijan"            },
            new Airport { Id = 2,  Code = "IST", Name = "Istanbul Airport",                    City = "Istanbul",  Country = "Turkey"                },
            new Airport { Id = 3,  Code = "SAW", Name = "Sabiha Gokcen International Airport", City = "Istanbul",  Country = "Turkey"                },
            new Airport { Id = 4,  Code = "DXB", Name = "Dubai International Airport",         City = "Dubai",     Country = "United Arab Emirates"  },
            new Airport { Id = 5,  Code = "AUH", Name = "Zayed International Airport",         City = "Abu Dhabi", Country = "United Arab Emirates"  },
            new Airport { Id = 6,  Code = "LHR", Name = "Heathrow Airport",                    City = "London",    Country = "United Kingdom"        },
            new Airport { Id = 7,  Code = "CDG", Name = "Charles de Gaulle Airport",           City = "Paris",     Country = "France"                },
            new Airport { Id = 8,  Code = "FRA", Name = "Frankfurt Airport",                   City = "Frankfurt", Country = "Germany"               },
            new Airport { Id = 9,  Code = "JFK", Name = "John F. Kennedy International Airport", City = "New York", Country = "United States"       },
            new Airport { Id = 10, Code = "NRT", Name = "Narita International Airport",        City = "Tokyo",     Country = "Japan"                 }
        );
    }

    // ── Aircrafts ────────────────────────────────────────────────────────
    private static void SeedAircrafts(ModelBuilder mb)
    {
        mb.Entity<Aircraft>().HasData(
            new Aircraft { Id = 1, Model = "Airbus A320"     },
            new Aircraft { Id = 2, Model = "Airbus A321"     },
            new Aircraft { Id = 3, Model = "Airbus A330"     },
            new Aircraft { Id = 4, Model = "Boeing 737-800"  },
            new Aircraft { Id = 5, Model = "Boeing 777-300ER"}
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
                WindowSeatsJson = "[\"A\",\"K\"]", AisleSeatsJson = "[\"D\",\"G\"]", MiddleSeatsJson = "[]" }
        );
    }

    // ── Flights (14 kayıt — frontend flights.json ile birebir) ───────────
    private static void SeedFlights(ModelBuilder mb)
    {
        // Aircraft map: model adı → Id
        // A320=1, A321=2, A330=3, B737-800=4, B777-300ER=5
        // Airport map: GYD=1, IST=2, SAW=3, DXB=4, AUH=5

        static TimeOnly T(string t) => TimeOnly.Parse(t);

        mb.Entity<Flight>().HasData(
            // ── GYD → IST ───────────────────────────────────────────────
            new Flight { Id = 1, Airline="Eiphorus Airlines", FlightNumber="EA201",
                RouteFrom="GYD", RouteTo="IST", DepartureTime=T("07:30"), ArrivalTime=T("09:55"), DurationMinutes=145,
                PriceCurrency="USD", PriceEconomy=179,
                TripType=TripType.RoundTrip, AircraftId=1, DepartureAirportId=1, ArrivalAirportId=2,
                Stops=1, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 2, Airline="Eiphorus Airlines", FlightNumber="EA203",
                RouteFrom="GYD", RouteTo="IST", DepartureTime=T("13:20"), ArrivalTime=T("15:45"), DurationMinutes=155,
                PriceCurrency="USD", PriceEconomy=199,
                TripType=TripType.RoundTrip, AircraftId=2, DepartureAirportId=1, ArrivalAirportId=2,
                Stops=0, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 3, Airline="Eiphorus Airlines", FlightNumber="EA205",
                RouteFrom="GYD", RouteTo="IST", DepartureTime=T("20:15"), ArrivalTime=T("22:40"), DurationMinutes=165,
                PriceCurrency="USD", PriceEconomy=219,
                TripType=TripType.RoundTrip, AircraftId=4, DepartureAirportId=1, ArrivalAirportId=2,
                Stops=2, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            // ── GYD → SAW ───────────────────────────────────────────────
            new Flight { Id = 4, Airline="Eiphorus Airlines", FlightNumber="EA221",
                RouteFrom="GYD", RouteTo="SAW", DepartureTime=T("10:10"), ArrivalTime=T("12:35"), DurationMinutes=175,
                PriceCurrency="USD", PricePremiumEconomy=269,
                TripType=TripType.RoundTrip, AircraftId=2, DepartureAirportId=1, ArrivalAirportId=3,
                Stops=1, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 5, Airline="Eiphorus Airlines", FlightNumber="EA223",
                RouteFrom="GYD", RouteTo="SAW", DepartureTime=T("15:40"), ArrivalTime=T("18:05"), DurationMinutes=180,
                PriceCurrency="USD", PriceFirst=749,
                TripType=TripType.RoundTrip, AircraftId=3, DepartureAirportId=1, ArrivalAirportId=3,
                Stops=0, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 6, Airline="Eiphorus Airlines", FlightNumber="EA225",
                RouteFrom="GYD", RouteTo="SAW", DepartureTime=T("21:20"), ArrivalTime=T("23:45"), DurationMinutes=190,
                PriceCurrency="USD", PriceFirst=899,
                TripType=TripType.RoundTrip, AircraftId=5, DepartureAirportId=1, ArrivalAirportId=3,
                Stops=2, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            // ── GYD → DXB ───────────────────────────────────────────────
            new Flight { Id = 7, Airline="Eiphorus Airlines", FlightNumber="EA301",
                RouteFrom="GYD", RouteTo="DXB", DepartureTime=T("08:30"), ArrivalTime=T("11:45"), DurationMinutes=200,
                PriceCurrency="USD", PricePremiumEconomy=349,
                TripType=TripType.RoundTrip, AircraftId=3, DepartureAirportId=1, ArrivalAirportId=4,
                Stops=1, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 8, Airline="Eiphorus Airlines", FlightNumber="EA303",
                RouteFrom="GYD", RouteTo="DXB", DepartureTime=T("13:10"), ArrivalTime=T("16:25"), DurationMinutes=210,
                PriceCurrency="USD", PricePremiumEconomy=389,
                TripType=TripType.RoundTrip, AircraftId=2, DepartureAirportId=1, ArrivalAirportId=4,
                Stops=0, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 9, Airline="Eiphorus Airlines", FlightNumber="EA305",
                RouteFrom="GYD", RouteTo="DXB", DepartureTime=T("17:00"), ArrivalTime=T("20:15"), DurationMinutes=220,
                PriceCurrency="USD", PriceBusiness=559,
                TripType=TripType.RoundTrip, AircraftId=3, DepartureAirportId=1, ArrivalAirportId=4,
                Stops=2, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 10, Airline="Eiphorus Airlines", FlightNumber="EA307",
                RouteFrom="GYD", RouteTo="DXB", DepartureTime=T("20:40"), ArrivalTime=T("23:55"), DurationMinutes=230,
                PriceCurrency="USD", PriceFirst=999,
                TripType=TripType.RoundTrip, AircraftId=5, DepartureAirportId=1, ArrivalAirportId=4,
                Stops=1, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            new Flight { Id = 11, Airline="Eiphorus Airlines", FlightNumber="EA309",
                RouteFrom="GYD", RouteTo="DXB", DepartureTime=T("23:20"), ArrivalTime=T("02:35"), DurationMinutes=240,
                PriceCurrency="USD", PriceFirst=1149,
                TripType=TripType.RoundTrip, AircraftId=5, DepartureAirportId=1, ArrivalAirportId=4,
                Stops=0, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            // ── GYD → AUH ───────────────────────────────────────────────
            new Flight { Id = 12, Airline="Eiphorus Airlines", FlightNumber="EA410",
                RouteFrom="GYD", RouteTo="AUH", DepartureTime=T("18:30"), ArrivalTime=T("20:40"), DurationMinutes=250,
                PriceCurrency="USD", PriceBusiness=369,
                TripType=TripType.RoundTrip, AircraftId=2, DepartureAirportId=1, ArrivalAirportId=5,
                Stops=2, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            // ── GYD → DXB (one-way) ─────────────────────────────────────
            new Flight { Id = 13, Airline="Eiphorus Airlines", FlightNumber="EA308",
                RouteFrom="GYD", RouteTo="DXB", DepartureTime=T("23:20"), ArrivalTime=T("02:35"), DurationMinutes=260,
                PriceCurrency="USD", PriceFirst=1129,
                TripType=TripType.OneWay, AircraftId=3, DepartureAirportId=1, ArrivalAirportId=4,
                Stops=1, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" },
            // ── GYD → SAW (one-way) ─────────────────────────────────────
            new Flight { Id = 14, Airline="Eiphorus Airlines", FlightNumber="EA227",
                RouteFrom="GYD", RouteTo="SAW", DepartureTime=T("09:20"), ArrivalTime=T("11:45"), DurationMinutes=270,
                PriceCurrency="USD", PriceFirst=789,
                TripType=TripType.OneWay, AircraftId=3, DepartureAirportId=1, ArrivalAirportId=3,
                Stops=0, Status=FlightStatus.Active,
                OperationStartDate=new DateOnly(2026,1,1), OperationEndDate=new DateOnly(2027,12,31), DaysOfWeekJson="[1,2,3,4,5,6,7]" }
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
}
