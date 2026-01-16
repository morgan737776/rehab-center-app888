using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;

namespace RehabCenter.Infrastructure.Data;

public static class FixEncodingSeeder
{
    public static async Task FixRoomsAndEquipmentEncodingAsync(RehabCenterDbContext context)
    {
        /*
        // Удаляем старые данные
        await context.Database.ExecuteSqlRawAsync(@"DELETE FROM ""staffequipment"" WHERE ""EquipmentId"" IN (SELECT ""Id"" FROM ""Equipment"" WHERE ""SerialNumber"" LIKE 'SN-%');");
        await context.Database.ExecuteSqlRawAsync(@"DELETE FROM ""roomequipment"" WHERE ""EquipmentId"" IN (SELECT ""Id"" FROM ""Equipment"" WHERE ""SerialNumber"" LIKE 'SN-%');");
        await context.Database.ExecuteSqlRawAsync(@"DELETE FROM ""staffrooms"" WHERE ""RoomId"" IN (SELECT ""Id"" FROM ""Rooms"" WHERE ""Number"" IN ('101', '102', '103', '201', '202', '203', '301'));");
        await context.Database.ExecuteSqlRawAsync(@"DELETE FROM ""Equipment"" WHERE ""SerialNumber"" LIKE 'SN-%';");
        await context.Database.ExecuteSqlRawAsync(@"DELETE FROM ""Rooms"" WHERE ""Number"" IN ('101', '102', '103', '201', '202', '203', '301');");

        // Получаем сотрудников
        var staff = await context.Staff
            .Where(s => !s.IsDeleted && s.IsActive)
            .OrderBy(s => s.Id)
            .Take(5)
            .ToListAsync();

        if (staff.Count < 5)
        {
            // Если недостаточно сотрудников, используем тех, что есть, или создаем без привязки к сотрудникам
            if (staff.Count == 0)
            {
                return; // Нет сотрудников вообще
            }
            // Заполняем недостающих сотрудников первым доступным
            while (staff.Count < 5)
            {
                staff.Add(staff[0]);
            }
        }

        // Создаем кабинеты через EF Core (правильная кодировка гарантирована)
        var rooms = new List<Room>
        {
            new Room
            {
                Id = Guid.NewGuid(),
                Name = "Кабинет физиотерапии",
                Number = "101",
                Description = "Кабинет для физиотерапевтических процедур",
                Floor = "1",
                Building = "Главный корпус",
                Location = "Коридор А",
                Capacity = 2,
                Area = 25.5m,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = staff[0].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Room
            {
                Id = Guid.NewGuid(),
                Name = "Кабинет логопеда",
                Number = "102",
                Description = "Кабинет для логопедических занятий",
                Floor = "1",
                Building = "Главный корпус",
                Location = "Коридор А",
                Capacity = 1,
                Area = 18.0m,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = staff[1].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Room
            {
                Id = Guid.NewGuid(),
                Name = "Кабинет электротерапии",
                Number = "103",
                Description = "Кабинет для электротерапевтических процедур",
                Floor = "1",
                Building = "Главный корпус",
                Location = "Коридор А",
                Capacity = 1,
                Area = 20.0m,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = staff[0].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Room
            {
                Id = Guid.NewGuid(),
                Name = "Кабинет массажа",
                Number = "201",
                Description = "Кабинет для лечебного массажа",
                Floor = "2",
                Building = "Главный корпус",
                Location = "Коридор Б",
                Capacity = 2,
                Area = 22.0m,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = staff[2].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Room
            {
                Id = Guid.NewGuid(),
                Name = "Кабинет психолога",
                Number = "202",
                Description = "Кабинет для психологических консультаций",
                Floor = "2",
                Building = "Главный корпус",
                Location = "Коридор Б",
                Capacity = 1,
                Area = 20.0m,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = staff[3].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Room
            {
                Id = Guid.NewGuid(),
                Name = "Кабинет светотерапии",
                Number = "203",
                Description = "Кабинет для светолечения",
                Floor = "2",
                Building = "Главный корпус",
                Location = "Коридор Б",
                Capacity = 1,
                Area = 18.5m,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = staff[0].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Room
            {
                Id = Guid.NewGuid(),
                Name = "Зал ЛФК",
                Number = "301",
                Description = "Зал для лечебной физкультуры",
                Floor = "3",
                Building = "Главный корпус",
                Location = "Коридор В",
                Capacity = 5,
                Area = 45.0m,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = staff[4].Id,
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Rooms.AddRange(rooms);
        await context.SaveChangesAsync();

        // Создаем оборудование через EF Core
        var equipment = new List<Equipment>
        {
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат УВЧ-терапии",
                Model = "УВЧ-30",
                SerialNumber = "SN-001",
                Manufacturer = "Медтехника",
                Description = "Аппарат для ультравысокочастотной терапии",
                PurchaseDate = new DateTime(2023, 1, 15),
                LastMaintenanceDate = new DateTime(2024, 12, 1),
                NextMaintenanceDate = new DateTime(2025, 6, 1),
                WarrantyExpiryDate = new DateTime(2026, 1, 15),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 101",
                RoomId = rooms[0].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат магнитотерапии",
                Model = "АМТ-01",
                SerialNumber = "SN-002",
                Manufacturer = "Медтехника",
                Description = "Аппарат для магнитотерапии",
                PurchaseDate = new DateTime(2023, 2, 20),
                LastMaintenanceDate = new DateTime(2024, 11, 15),
                NextMaintenanceDate = new DateTime(2025, 5, 15),
                WarrantyExpiryDate = new DateTime(2026, 2, 20),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 101",
                RoomId = rooms[0].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат лазерной терапии",
                Model = "ЛТ-10",
                SerialNumber = "SN-003",
                Manufacturer = "Медтехника",
                Description = "Аппарат для лазерной терапии",
                PurchaseDate = new DateTime(2023, 3, 10),
                LastMaintenanceDate = new DateTime(2024, 10, 20),
                NextMaintenanceDate = new DateTime(2025, 4, 20),
                WarrantyExpiryDate = new DateTime(2026, 3, 10),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 203",
                RoomId = rooms[5].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Массажный стол",
                Model = "МС-Профи",
                SerialNumber = "SN-004",
                Manufacturer = "Ортопедия",
                Description = "Профессиональный массажный стол",
                PurchaseDate = new DateTime(2023, 4, 5),
                LastMaintenanceDate = new DateTime(2024, 12, 10),
                NextMaintenanceDate = new DateTime(2025, 6, 10),
                WarrantyExpiryDate = new DateTime(2026, 4, 5),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 201",
                RoomId = rooms[3].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат электростимуляции",
                Model = "ЭС-50",
                SerialNumber = "SN-005",
                Manufacturer = "Медтехника",
                Description = "Аппарат для электростимуляции мышц",
                PurchaseDate = new DateTime(2023, 5, 12),
                LastMaintenanceDate = new DateTime(2024, 11, 25),
                NextMaintenanceDate = new DateTime(2025, 5, 25),
                WarrantyExpiryDate = new DateTime(2026, 5, 12),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 103",
                RoomId = rooms[2].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Тренажер для ЛФК",
                Model = "Тренажер-Универсал",
                SerialNumber = "SN-006",
                Manufacturer = "Фитнес-Про",
                Description = "Многофункциональный тренажер",
                PurchaseDate = new DateTime(2023, 6, 18),
                LastMaintenanceDate = new DateTime(2024, 12, 5),
                NextMaintenanceDate = new DateTime(2025, 6, 5),
                WarrantyExpiryDate = new DateTime(2026, 6, 18),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Зал 301",
                RoomId = rooms[6].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Велотренажер",
                Model = "ВТ-Про",
                SerialNumber = "SN-007",
                Manufacturer = "Фитнес-Про",
                Description = "Велотренажер для реабилитации",
                PurchaseDate = new DateTime(2023, 7, 22),
                LastMaintenanceDate = new DateTime(2024, 10, 30),
                NextMaintenanceDate = new DateTime(2025, 4, 30),
                WarrantyExpiryDate = new DateTime(2026, 7, 22),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Зал 301",
                RoomId = rooms[6].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Беговая дорожка",
                Model = "БД-Рехаб",
                SerialNumber = "SN-008",
                Manufacturer = "Фитнес-Про",
                Description = "Беговая дорожка для реабилитации",
                PurchaseDate = new DateTime(2023, 8, 30),
                LastMaintenanceDate = new DateTime(2024, 11, 10),
                NextMaintenanceDate = new DateTime(2025, 5, 10),
                WarrantyExpiryDate = new DateTime(2026, 8, 30),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Зал 301",
                RoomId = rooms[6].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат ультразвуковой терапии",
                Model = "УЗТ-20",
                SerialNumber = "SN-009",
                Manufacturer = "Медтехника",
                Description = "Аппарат для ультразвуковой терапии",
                PurchaseDate = new DateTime(2023, 9, 15),
                LastMaintenanceDate = new DateTime(2024, 12, 20),
                NextMaintenanceDate = new DateTime(2025, 6, 20),
                WarrantyExpiryDate = new DateTime(2026, 9, 15),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 101",
                RoomId = rooms[0].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат дарсонвализации",
                Model = "Дарсонваль-Про",
                SerialNumber = "SN-010",
                Manufacturer = "Медтехника",
                Description = "Аппарат для дарсонвализации",
                PurchaseDate = new DateTime(2023, 10, 8),
                LastMaintenanceDate = new DateTime(2024, 11, 5),
                NextMaintenanceDate = new DateTime(2025, 5, 5),
                WarrantyExpiryDate = new DateTime(2026, 10, 8),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 103",
                RoomId = rooms[2].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Логопедическое зеркало",
                Model = "Зеркало-Логопед",
                SerialNumber = "SN-011",
                Manufacturer = "Обучающее оборудование",
                Description = "Специальное зеркало для логопедических занятий",
                PurchaseDate = new DateTime(2023, 11, 12),
                NextMaintenanceDate = new DateTime(2025, 11, 12),
                WarrantyExpiryDate = new DateTime(2026, 11, 12),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 102",
                RoomId = rooms[1].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Логопедический набор",
                Model = "Набор-Логопед",
                SerialNumber = "SN-012",
                Manufacturer = "Обучающее оборудование",
                Description = "Набор инструментов для логопедии",
                PurchaseDate = new DateTime(2023, 12, 20),
                NextMaintenanceDate = new DateTime(2025, 12, 20),
                WarrantyExpiryDate = new DateTime(2026, 12, 20),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 102",
                RoomId = rooms[1].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Кушетка для массажа",
                Model = "Кушетка-Про",
                SerialNumber = "SN-013",
                Manufacturer = "Ортопедия",
                Description = "Профессиональная кушетка",
                PurchaseDate = new DateTime(2024, 1, 10),
                LastMaintenanceDate = new DateTime(2024, 12, 15),
                NextMaintenanceDate = new DateTime(2025, 6, 15),
                WarrantyExpiryDate = new DateTime(2027, 1, 10),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 201",
                RoomId = rooms[3].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат светотерапии",
                Model = "Свет-Терапия",
                SerialNumber = "SN-014",
                Manufacturer = "Медтехника",
                Description = "Аппарат для светолечения",
                PurchaseDate = new DateTime(2024, 2, 14),
                LastMaintenanceDate = new DateTime(2024, 11, 20),
                NextMaintenanceDate = new DateTime(2025, 5, 20),
                WarrantyExpiryDate = new DateTime(2027, 2, 14),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 203",
                RoomId = rooms[5].Id,
                CreatedAt = DateTime.UtcNow
            },
            new Equipment
            {
                Id = Guid.NewGuid(),
                Name = "Аппарат инфракрасной терапии",
                Model = "ИК-Терапия",
                SerialNumber = "SN-015",
                Manufacturer = "Медтехника",
                Description = "Аппарат для инфракрасной терапии",
                PurchaseDate = new DateTime(2024, 3, 25),
                LastMaintenanceDate = new DateTime(2024, 12, 1),
                NextMaintenanceDate = new DateTime(2025, 6, 1),
                WarrantyExpiryDate = new DateTime(2027, 3, 25),
                Status = EquipmentStatus.Available,
                IsActive = true,
                Location = "Кабинет 203",
                RoomId = rooms[5].Id,
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Equipment.AddRange(equipment);
        await context.SaveChangesAsync();

        // Создаем связи
        var staffRooms = new List<StaffRoom>
        {
            new StaffRoom { Id = Guid.NewGuid(), StaffId = staff[0].Id, RoomId = rooms[0].Id, IsPrimary = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow },
            new StaffRoom { Id = Guid.NewGuid(), StaffId = staff[1].Id, RoomId = rooms[1].Id, IsPrimary = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow },
            new StaffRoom { Id = Guid.NewGuid(), StaffId = staff[2].Id, RoomId = rooms[3].Id, IsPrimary = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow },
            new StaffRoom { Id = Guid.NewGuid(), StaffId = staff[3].Id, RoomId = rooms[4].Id, IsPrimary = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow },
            new StaffRoom { Id = Guid.NewGuid(), StaffId = staff[4].Id, RoomId = rooms[6].Id, IsPrimary = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow },
            new StaffRoom { Id = Guid.NewGuid(), StaffId = staff[0].Id, RoomId = rooms[2].Id, IsPrimary = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow },
            new StaffRoom { Id = Guid.NewGuid(), StaffId = staff[0].Id, RoomId = rooms[5].Id, IsPrimary = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }
        };

        context.StaffRooms.AddRange(staffRooms);

        var roomEquipments = new List<RoomEquipment>();
        roomEquipments.AddRange(new[] { equipment[0], equipment[1], equipment[8] }.Select(e => new RoomEquipment { Id = Guid.NewGuid(), RoomId = rooms[0].Id, EquipmentId = e.Id, IsPermanent = true, InstalledDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        roomEquipments.AddRange(new[] { equipment[10], equipment[11] }.Select(e => new RoomEquipment { Id = Guid.NewGuid(), RoomId = rooms[1].Id, EquipmentId = e.Id, IsPermanent = true, InstalledDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        roomEquipments.AddRange(new[] { equipment[4], equipment[9] }.Select(e => new RoomEquipment { Id = Guid.NewGuid(), RoomId = rooms[2].Id, EquipmentId = e.Id, IsPermanent = true, InstalledDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        roomEquipments.AddRange(new[] { equipment[3], equipment[12] }.Select(e => new RoomEquipment { Id = Guid.NewGuid(), RoomId = rooms[3].Id, EquipmentId = e.Id, IsPermanent = true, InstalledDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        roomEquipments.AddRange(new[] { equipment[2], equipment[13], equipment[14] }.Select(e => new RoomEquipment { Id = Guid.NewGuid(), RoomId = rooms[5].Id, EquipmentId = e.Id, IsPermanent = true, InstalledDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        roomEquipments.AddRange(new[] { equipment[5], equipment[6], equipment[7] }.Select(e => new RoomEquipment { Id = Guid.NewGuid(), RoomId = rooms[6].Id, EquipmentId = e.Id, IsPermanent = true, InstalledDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));

        context.RoomEquipments.AddRange(roomEquipments);

        var staffEquipments = new List<StaffEquipment>();
        staffEquipments.AddRange(new[] { equipment[0], equipment[1], equipment[2], equipment[4], equipment[8], equipment[9], equipment[13], equipment[14] }.Select(e => new StaffEquipment { Id = Guid.NewGuid(), StaffId = staff[0].Id, EquipmentId = e.Id, IsResponsible = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        staffEquipments.AddRange(new[] { equipment[10], equipment[11] }.Select(e => new StaffEquipment { Id = Guid.NewGuid(), StaffId = staff[1].Id, EquipmentId = e.Id, IsResponsible = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        staffEquipments.AddRange(new[] { equipment[3], equipment[12] }.Select(e => new StaffEquipment { Id = Guid.NewGuid(), StaffId = staff[2].Id, EquipmentId = e.Id, IsResponsible = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));
        staffEquipments.AddRange(new[] { equipment[5], equipment[6], equipment[7] }.Select(e => new StaffEquipment { Id = Guid.NewGuid(), StaffId = staff[4].Id, EquipmentId = e.Id, IsResponsible = true, AssignedDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow }));

        context.StaffEquipments.AddRange(staffEquipments);

        await context.SaveChangesAsync();
        */
        await Task.CompletedTask;
    }
}

