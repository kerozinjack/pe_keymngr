using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PeKeyMngr.Models;

namespace PeKeyMngr.Data
{
    public class Seeder
    {
        public static async Task SeedUsersAsync(IServiceProvider services)
        {
            const string DEFAULT_PASSWORD = "1Q2w3e4r.";
            string _adminPassword = Environment.GetEnvironmentVariable("adminPassword") ?? DEFAULT_PASSWORD;
            string _teacherPassword = Environment.GetEnvironmentVariable("teacherPassword") ?? DEFAULT_PASSWORD;
            string _janitorPassword = Environment.GetEnvironmentVariable("janitorPassword") ?? DEFAULT_PASSWORD;
            string _operationsDirectorPassword = Environment.GetEnvironmentVariable("operationsDirectorPassword") ?? DEFAULT_PASSWORD;

            using IServiceScope? scope = services.CreateScope();
            ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await context.Database.MigrateAsync();

            if (await context.Users.AnyAsync())
            {
                return;
            }

            Role adminRole = new Role { RoleName = "admin" };
            Role teacherRole = new Role { RoleName = "teacher" };
            Role janitorRole = new Role { RoleName = "janitor" };
            Role opDirectorRole = new Role { RoleName = "Operations Director" };
            context.CustomRoles.AddRange(adminRole, teacherRole, janitorRole, opDirectorRole);

            ApplicationUser admin = new ApplicationUser { Email = "admin@example.com", EmailConfirmed = true, UserName = "admin@example.com" };
            admin.Roles.Add(adminRole);

            ApplicationUser teacher = new ApplicationUser { Email = "teacher@example.com", EmailConfirmed = true, UserName = "teacher@example.com" };
            teacher.Roles.Add(teacherRole);

            ApplicationUser teacher2 = new ApplicationUser { Email = "teacher2@example.com", EmailConfirmed = true, UserName = "teacher2@example.com" };
            teacher2.Roles.Add(teacherRole);

            ApplicationUser janitor = new ApplicationUser { Email = "janitor@example.com", EmailConfirmed = true, UserName = "janitor@example.com" };
            janitor.Roles.Add(janitorRole);

            ApplicationUser opDir = new ApplicationUser { Email = "director@example.com", EmailConfirmed = true, UserName = "director@example.com" };
            opDir.Roles.Add(opDirectorRole);

            await userManager.CreateAsync(admin, _adminPassword);
            await userManager.CreateAsync(teacher, _teacherPassword);
            await userManager.CreateAsync(teacher2, _teacherPassword);
            await userManager.CreateAsync(janitor, _janitorPassword);
            await userManager.CreateAsync(opDir, _operationsDirectorPassword);
        }

        public static async Task SeedAsync(IServiceProvider services)
        {
            using IServiceScope scope = services.CreateScope();
            ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.MigrateAsync();

            if (await context.Users.AnyAsync())
            {
                return;
            }

            await SeedUsersAsync(services);

            // Eszközök
            Equipment projector = new Equipment { EquipmentName = "Projektor" };
            Equipment interactiveBoard = new Equipment { EquipmentName = "Interaktív tábla" };
            Equipment soundSystem = new Equipment { EquipmentName = "Hangrendszer" };
            Equipment ciscoSwitch = new Equipment { EquipmentName = "Cisco hálózati switch" };
            Equipment routerRack = new Equipment { EquipmentName = "Router rack" };
            Equipment gpuCluster = new Equipment { EquipmentName = "Szerver / GPU klaszter" };
            Equipment robotArm = new Equipment { EquipmentName = "Robotkar" };
            Equipment oscilloscope = new Equipment { EquipmentName = "Oszcilloszkóp" };
            Equipment iotKit = new Equipment { EquipmentName = "IoT szenzorkészlet" };
            Equipment microscope = new Equipment { EquipmentName = "Mikroszkóp" };
            Equipment measuringStation = new Equipment { EquipmentName = "Mérőállomás" };
            Equipment docScanner = new Equipment { EquipmentName = "Dokumentumszkenner" };

            context.Equipments.AddRange(
                projector, interactiveBoard, soundSystem,
                ciscoSwitch, routerRack, gpuCluster,
                robotArm, oscilloscope, iotKit,
                microscope, measuringStation, docScanner
            );

            // Mesterkulcs szerepkör
            Role masterKeyRole = new Role { RoleName = "MasterKey 1" };
            context.CustomRoles.Add(masterKeyRole);

            // Termek
            (string Floor, string Name, int Capacity, Equipment[] Equipments)[] roomSpecs =
            {
                // 0. emelet
                ("0. emelet", "PC0", 30, [projector, soundSystem]),
                ("0. emelet", "I01", 40, [projector, interactiveBoard, soundSystem]),
                ("0. emelet", "I02", 28, [projector]),
                ("0. emelet", "I03", 28, [projector]),

                // 1. emelet
                ("1. emelet", "101", 35, [projector, interactiveBoard]),
                ("1. emelet", "102", 25, [projector]),
                ("1. emelet", "105", 14, [projector]),

                // 2. emelet
                ("2. emelet", "201", 30, [projector, interactiveBoard]),
                ("2. emelet", "204", 45, [projector, soundSystem]),
                ("2. emelet", "208", 12, [projector]),

                // 3. emelet
                ("3. emelet", "318", 28, [projector]),
                ("3. emelet", "317", 20, [projector, ciscoSwitch, routerRack]),
                ("3. emelet", "314", 40, [docScanner]),

                // 4. emelet
                ("4. emelet", "425", 24, [projector, iotKit]),
                ("4. emelet", "421", 36, [projector, interactiveBoard]),
                ("4. emelet", "419", 32, [projector, interactiveBoard]),
                ("4. emelet", "416", 32, [projector]),
                ("4. emelet", "411", 18, [robotArm, oscilloscope]),

                // 5. emelet
                ("5. emelet", "502", 20, [measuringStation]),
                ("5. emelet", "505", 26, [projector]),
                ("5. emelet", "510", 18, [oscilloscope]),

                // 6. emelet
                ("6. emelet", "602", 18, [measuringStation]),
                ("6. emelet", "605", 18, [microscope]),
                ("6. emelet", "606", 18, [measuringStation]),
                ("6. emelet", "609", 18, [microscope]),
                ("6. emelet", "613", 18, [measuringStation]),

                // 7. emelet
                ("7. emelet", "701", 14, [projector]),
                ("7. emelet", "702", 16, [microscope]),
                ("7. emelet", "703", 16, [microscope, projector]),
                ("7. emelet", "705", 16, [measuringStation]),
                ("7. emelet", "706", 16, [measuringStation]),

                // 8. emelet
                ("8. emelet", "802", 18, [measuringStation]),
                ("8. emelet", "805", 18, [measuringStation]),
                ("8. emelet", "806", 18, [oscilloscope]),
                ("8. emelet", "809", 18, [measuringStation]),
                ("8. emelet", "810", 16, [docScanner]),

                // 9. emelet
                ("9. emelet", "906", 12, [projector]),
                ("9. emelet", "910", 12, [projector]),
                ("9. emelet", "923", 14, [projector]),
                ("9. emelet", "924", 40, [projector, interactiveBoard, soundSystem])
            };

            // 13 terem kap 2 saját kulcsot
            HashSet<string> twoKeyRooms = new HashSet<string>
            {
                "PC0", "I01", "I02", "102", "204", "317", "318",
                "411", "421", "505", "602", "703", "924"
            };

            Dictionary<string, Room> roomsByName = new Dictionary<string, Room>();
            Dictionary<string, Key> primaryKeysByRoom = new Dictionary<string, Key>();

            foreach ((string Floor, string Name, int Capacity, Equipment[] Equipments) spec in roomSpecs)
            {
                Room room = new Room
                {
                    Building = "I",
                    Floor = spec.Floor,
                    RoomName = spec.Name,
                    Capacity = spec.Capacity
                };
                room.Equipments.AddRange(spec.Equipments);
                context.Rooms.Add(room);
                roomsByName[spec.Name] = room;

                Key primaryKey = new Key { KeyName = $"{spec.Name} kulcs" };
                primaryKey.AssignedRooms.Add(room);
                context.Keys.Add(primaryKey);
                primaryKeysByRoom[spec.Name] = primaryKey;

                if (twoKeyRooms.Contains(spec.Name))
                {
                    Key spareKey = new Key { KeyName = $"{spec.Name} pótkulcs" };
                    spareKey.AssignedRooms.Add(room);
                    context.Keys.Add(spareKey);
                }
            }

            // Mesterkulcs a földszinti termekhez
            Key masterKey = new Key { KeyName = "M1" };
            masterKey.AssignedRooms.AddRange(
                roomsByName["PC0"], roomsByName["I01"], roomsByName["I02"], roomsByName["I03"]
            );
            masterKey.RequiredRoles.Add(masterKeyRole);
            context.Keys.Add(masterKey);

            // Felhasználók betöltése a foglalásokhoz és kulcstranzakciókhoz
            ApplicationUser teacher = await context.Users.SingleAsync(u => u.Email == "teacher@example.com");
            ApplicationUser teacher2 = await context.Users.SingleAsync(u => u.Email == "teacher2@example.com");
            ApplicationUser janitor = await context.Users.SingleAsync(u => u.Email == "janitor@example.com");

            // Foglalások az utolsó bemutatóhoz
            // teacher@example.com – 8 foglalás (3 múltbeli, 3 aznapi, 2 jövőbeli)
            Reservation t1Past1 = new Reservation
            {
                Room = roomsByName["I01"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 7, 8, 0, 0),
                EndTime = new DateTime(2026, 12, 7, 9, 30, 0),
                IsNoShow = false
            };
            t1Past1.Equipments.Add(projector);

            Reservation t1Past2 = new Reservation
            {
                Room = roomsByName["317"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 8, 10, 0, 0),
                EndTime = new DateTime(2026, 12, 8, 11, 30, 0),
                IsNoShow = false
            };
            t1Past2.Equipments.AddRange(ciscoSwitch, routerRack);

            Reservation t1PastNoShow = new Reservation
            {
                Room = roomsByName["PC0"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 8, 14, 0, 0),
                EndTime = new DateTime(2026, 12, 8, 15, 30, 0),
                IsNoShow = true
            };
            t1PastNoShow.Equipments.Add(projector);

            Reservation t1DemoMorning = new Reservation
            {
                Room = roomsByName["I02"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 9, 10, 0, 0),
                EndTime = new DateTime(2026, 12, 9, 11, 30, 0),
                IsNoShow = false
            };
            t1DemoMorning.Equipments.Add(projector);

            // 14:00-kor pontosan folyamatban lévő foglalás (kint lévő kulccsal)
            Reservation t1DemoActive = new Reservation
            {
                Room = roomsByName["317"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 9, 13, 0, 0),
                EndTime = new DateTime(2026, 12, 9, 14, 30, 0),
                IsNoShow = false
            };
            t1DemoActive.Equipments.Add(ciscoSwitch);

            Reservation t1DemoUpcoming = new Reservation
            {
                Room = roomsByName["411"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 9, 16, 0, 0),
                EndTime = new DateTime(2026, 12, 9, 17, 30, 0),
                IsNoShow = false
            };
            t1DemoUpcoming.Equipments.Add(robotArm);

            Reservation t1Future1 = new Reservation
            {
                Room = roomsByName["425"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 10, 9, 0, 0),
                EndTime = new DateTime(2026, 12, 10, 10, 30, 0),
                IsNoShow = false
            };
            t1Future1.Equipments.Add(projector);

            Reservation t1Future2 = new Reservation
            {
                Room = roomsByName["I01"],
                RequestedBy = teacher,
                StartTime = new DateTime(2026, 12, 11, 11, 0, 0),
                EndTime = new DateTime(2026, 12, 11, 12, 30, 0),
                IsNoShow = false
            };
            t1Future2.Equipments.Add(soundSystem);

            // teacher2@example.com – 4 foglalás (2 múltbeli, 1 aznapi, 1 jövőbeli)
            Reservation t2Past1 = new Reservation
            {
                Room = roomsByName["421"],
                RequestedBy = teacher2,
                StartTime = new DateTime(2026, 12, 7, 13, 0, 0),
                EndTime = new DateTime(2026, 12, 7, 14, 30, 0),
                IsNoShow = false
            };
            t2Past1.Equipments.Add(projector);

            Reservation t2PastNoShow = new Reservation
            {
                Room = roomsByName["I03"],
                RequestedBy = teacher2,
                StartTime = new DateTime(2026, 12, 8, 9, 0, 0),
                EndTime = new DateTime(2026, 12, 8, 9, 45, 0),
                IsNoShow = true
            };

            Reservation t2DemoUpcoming = new Reservation
            {
                Room = roomsByName["318"],
                RequestedBy = teacher2,
                StartTime = new DateTime(2026, 12, 9, 15, 0, 0),
                EndTime = new DateTime(2026, 12, 9, 16, 30, 0),
                IsNoShow = false
            };
            t2DemoUpcoming.Equipments.Add(projector);

            Reservation t2Future1 = new Reservation
            {
                Room = roomsByName["703"],
                RequestedBy = teacher2,
                StartTime = new DateTime(2026, 12, 10, 14, 0, 0),
                EndTime = new DateTime(2026, 12, 10, 15, 30, 0),
                IsNoShow = false
            };
            t2Future1.Equipments.Add(microscope);

            context.Reservations.AddRange(
                t1Past1, t1Past2, t1PastNoShow, t1DemoMorning, t1DemoActive, t1DemoUpcoming, t1Future1, t1Future2,
                t2Past1, t2PastNoShow, t2DemoUpcoming, t2Future1
            );

            // Kulcsmozgások
            static DateTime ToUtc(int year, int month, int day, int hour, int minute) =>
                TimeZoneInfo.ConvertTimeToUtc(new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Local));

            context.KeyTransactions.AddRange(
                // teacher – 12.07 I01 (kiadva és visszavéve)
                new KeyTransaction { Key = primaryKeysByRoom["I01"], Participant = teacher, AuthorizedBy = janitor, Direction = TransactionDirection.Out, Timestamp = ToUtc(2026, 12, 7, 7, 55) },
                new KeyTransaction { Key = primaryKeysByRoom["I01"], Participant = teacher, AuthorizedBy = janitor, Direction = TransactionDirection.In, Timestamp = ToUtc(2026, 12, 7, 9, 35) },

                // teacher2 – 12.07 421 (kiadva és visszavéve)
                new KeyTransaction { Key = primaryKeysByRoom["421"], Participant = teacher2, AuthorizedBy = janitor, Direction = TransactionDirection.Out, Timestamp = ToUtc(2026, 12, 7, 12, 55) },
                new KeyTransaction { Key = primaryKeysByRoom["421"], Participant = teacher2, AuthorizedBy = janitor, Direction = TransactionDirection.In, Timestamp = ToUtc(2026, 12, 7, 14, 34) },

                // teacher – 12.08 317 (kiadva és visszavéve)
                new KeyTransaction { Key = primaryKeysByRoom["317"], Participant = teacher, AuthorizedBy = janitor, Direction = TransactionDirection.Out, Timestamp = ToUtc(2026, 12, 8, 9, 52) },
                new KeyTransaction { Key = primaryKeysByRoom["317"], Participant = teacher, AuthorizedBy = janitor, Direction = TransactionDirection.In, Timestamp = ToUtc(2026, 12, 8, 11, 38) },

                // teacher – 12.09 I02 reggeli (kiadva és visszavéve)
                new KeyTransaction { Key = primaryKeysByRoom["I02"], Participant = teacher, AuthorizedBy = janitor, Direction = TransactionDirection.Out, Timestamp = ToUtc(2026, 12, 9, 9, 55) },
                new KeyTransaction { Key = primaryKeysByRoom["I02"], Participant = teacher, AuthorizedBy = janitor, Direction = TransactionDirection.In, Timestamp = ToUtc(2026, 12, 9, 11, 35) },

                // teacher – 12.09 317 aktív foglalás (14:00-kor kint van a kulcs!)
                new KeyTransaction { Key = primaryKeysByRoom["317"], Participant = teacher, AuthorizedBy = janitor, Direction = TransactionDirection.Out, Timestamp = ToUtc(2026, 12, 9, 12, 54) }
            );

            await context.SaveChangesAsync();
        }
    }
}