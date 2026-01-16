-- Миграция записей (Appointments)
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- Миграция записей (Appointments)
INSERT INTO scheduling.appointment (
    id, patient_id, course_id, rehabilitation_course_id, rehab_program_service_id,
    service_id, staff_id, resource_id, room_id,
    form_type, scheduled_date_time, duration_minutes,
    actual_start_time, actual_end_time, status,
    mobile_brigade_id, location_address, location_latitude, location_longitude,
    notes, cancellation_reason, recurrence_rule, recurrence_end_date, recurrence_count,
    parent_appointment_id, created_at, is_deleted, row_version
)
SELECT 
    "Id",
    "PatientId",
    "CourseId",
    "RehabilitationCourseId",  -- Для обратной совместимости
    "RehabProgramServiceId",
    "ServiceId",
    "StaffId",
    "ResourceId",
    "RoomId",
    COALESCE("FormType", 0),
    "ScheduledDateTime",
    COALESCE("DurationMinutes", 30),
    "ActualStartTime",
    "ActualEndTime",
    COALESCE("Status", 0),
    "MobileBrigadeId",
    "LocationAddress",
    "LocationLatitude",
    "LocationLongitude",
    "Notes",
    "CancellationReason",
    "RecurrenceRule",
    "RecurrenceEndDate",
    "RecurrenceCount",
    NULL, -- ParentAppointmentId (если нужно, можно добавить позже)
    COALESCE("CreatedAt", NOW()),
    COALESCE("IsDeleted", false),
    COALESCE("RowVersion", '\x00'::bytea)
FROM dblink('old_db',
    'SELECT "Id", "PatientId", "CourseId", "RehabilitationCourseId", "RehabProgramServiceId",
     "ServiceId", "StaffId", "ResourceId", "RoomId",
     "FormType", "ScheduledDateTime", "DurationMinutes", "ActualStartTime", "ActualEndTime",
     "Status", "MobileBrigadeId", "LocationAddress", "LocationLatitude", "LocationLongitude",
     "Notes", "CancellationReason", "RecurrenceRule", "RecurrenceEndDate", "RecurrenceCount",
     "CreatedAt", "IsDeleted", "RowVersion"
     FROM public."Appointments"')
    AS t("Id" uuid, "PatientId" uuid, "CourseId" uuid, "RehabilitationCourseId" uuid, 
         "RehabProgramServiceId" uuid, "ServiceId" uuid, "StaffId" uuid,
         "ResourceId" uuid, "RoomId" uuid, "FormType" int, "ScheduledDateTime" timestamptz,
         "DurationMinutes" int, "ActualStartTime" timestamptz, "ActualEndTime" timestamptz,
         "Status" int, "MobileBrigadeId" uuid, "LocationAddress" text, "LocationLatitude" double precision,
         "LocationLongitude" double precision, "Notes" text, "CancellationReason" text,
         "RecurrenceRule" text, "RecurrenceEndDate" timestamptz, "RecurrenceCount" int,
         "CreatedAt" timestamptz, "IsDeleted" boolean, "RowVersion" bytea)
ON CONFLICT (id) DO NOTHING;

SELECT dblink_disconnect('old_db');

SELECT 'Appointments migrated: ' || COUNT(*)::text FROM scheduling.appointment;

