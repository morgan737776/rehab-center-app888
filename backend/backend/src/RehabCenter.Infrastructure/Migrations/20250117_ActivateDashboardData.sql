-- Активация данных для dashboard виджетов
-- Устанавливаем все записи как активные, чтобы они отображались в статистике

UPDATE "Patients" SET "IsDeleted" = false WHERE "IsDeleted" = true;
UPDATE "Staff" SET "IsDeleted" = false, "IsActive" = true WHERE "IsDeleted" = true OR "IsActive" = false;
UPDATE "RehabilitationCourses" SET "IsDeleted" = false, "Status" = 1 WHERE "IsDeleted" = true OR ("Status" != 1 AND "Status" IS NOT NULL);
UPDATE "Beds" SET "IsDeleted" = false WHERE "IsDeleted" = true;
UPDATE "BedOccupancies" SET "IsDeleted" = false WHERE "IsDeleted" = true AND "DischargeDate" IS NULL;


