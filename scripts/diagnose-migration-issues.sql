-- Диагностика проблем миграции
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- Проверка Appointments: сколько записей с валидными PatientId и StaffId
SELECT 'Appointments in old DB: ' || COUNT(*)::text
FROM dblink('old_db', 'SELECT COUNT(*) FROM public."Appointments" WHERE "PatientId" IS NOT NULL AND "StaffId" IS NOT NULL') 
AS t(cnt bigint);

-- Проверка: сколько PatientId из Appointments есть в новой БД
SELECT 'Appointments with valid PatientId: ' || COUNT(*)::text
FROM dblink('old_db', 
    'SELECT DISTINCT "PatientId" FROM public."Appointments" WHERE "PatientId" IS NOT NULL')
AS t("PatientId" uuid)
WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId");

-- Проверка: сколько StaffId из Appointments есть в новой БД
SELECT 'Appointments with valid StaffId: ' || COUNT(*)::text
FROM dblink('old_db',
    'SELECT DISTINCT "StaffId" FROM public."Appointments" WHERE "StaffId" IS NOT NULL')
AS t("StaffId" uuid)
WHERE EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId");

-- Проверка: сколько ServiceId из Appointments есть в новой БД
SELECT 'Appointments with valid ServiceId: ' || COUNT(*)::text
FROM dblink('old_db',
    'SELECT DISTINCT "ServiceId" FROM public."Appointments" WHERE "ServiceId" IS NOT NULL')
AS t("ServiceId" uuid)
WHERE EXISTS (SELECT 1 FROM public.service sv WHERE sv.id = t."ServiceId");

-- Тестовая миграция одной записи Appointment
INSERT INTO scheduling.appointment (
    id, patient_id, service_id, staff_id, form_type, scheduled_date_time, duration_minutes, status,
    created_at, is_deleted, row_version
)
SELECT 
    "Id",
    "PatientId",
    "ServiceId",
    "StaffId",
    0,
    "ScheduledDateTime",
    30,
    0,
    NOW(),
    false,
    '\x00'::bytea
FROM dblink('old_db',
    'SELECT "Id", "PatientId", "ServiceId", "StaffId", "ScheduledDateTime"
     FROM public."Appointments"
     WHERE "PatientId" IS NOT NULL AND "StaffId" IS NOT NULL
     LIMIT 1')
AS t("Id" uuid, "PatientId" uuid, "ServiceId" uuid, "StaffId" uuid, "ScheduledDateTime" timestamptz)
WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
  AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId")
  AND (t."ServiceId" IS NULL OR EXISTS (SELECT 1 FROM public.service sv WHERE sv.id = t."ServiceId"))
ON CONFLICT (id) DO NOTHING;

SELECT 'Test appointment inserted: ' || COUNT(*)::text FROM scheduling.appointment;

SELECT dblink_disconnect('old_db');

