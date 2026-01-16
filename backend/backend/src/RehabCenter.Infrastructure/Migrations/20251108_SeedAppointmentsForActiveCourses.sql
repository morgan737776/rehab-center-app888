-- Create test schedule (appointments) for patients with active rehabilitation courses
-- Generates a series of future appointments for each active course

WITH active_courses AS (
  SELECT c."Id"            AS course_id,
         c."PatientId"     AS patient_id,
         c."FormType"      AS form_type,
         c."AssignedMobileBrigadeId" AS mobile_brigade_id
  FROM "RehabilitationCourses" c
  WHERE NOT c."IsDeleted" AND c."Status" = 1
),
service_pick AS (
  SELECT s."Id" AS service_id, s."DurationMinutes" AS duration_minutes
  FROM "Services" s
  WHERE s."IsActive" = true
  ORDER BY s."Name" NULLS LAST
  LIMIT 1
),
staff_pick AS (
  SELECT st."Id" AS staff_id
  FROM "Staff" st
  WHERE st."IsActive" = true
  ORDER BY st."CreatedAt" NULLS LAST
  LIMIT 1
),
series AS (
  -- 6 appointments every 2 days starting tomorrow at 10:00
  SELECT ac.course_id,
         ac.patient_id,
         ac.form_type,
         ac.mobile_brigade_id,
         (now()::date + (gs.n * 2) * interval '1 day') + time '10:00' AS scheduled_at
  FROM active_courses ac
  CROSS JOIN generate_series(1, 6) AS gs(n)
)
INSERT INTO "Appointments" (
  "Id", "PatientId", "CourseId", "ServiceId", "StaffId", "ResourceId",
  "FormType", "ScheduledDateTime", "DurationMinutes",
  "Status", "MobileBrigadeId", "LocationAddress", "CreatedAt", "IsDeleted"
) 
SELECT 
  gen_random_uuid(),
  s.patient_id,
  s.course_id,
  sp.service_id,
  tp.staff_id,
  NULL::uuid,
  s.form_type,
  s.scheduled_at,
  COALESCE(sp.duration_minutes, 60),
  0, -- Scheduled
  CASE WHEN s.form_type = 2 THEN s.mobile_brigade_id ELSE NULL END,
  CASE WHEN s.form_type = 2 THEN p."ActualAddress" ELSE NULL END,
  now() AT TIME ZONE 'utc',
  false
FROM series s
JOIN service_pick sp ON true
JOIN staff_pick tp   ON true
JOIN "Patients" p    ON p."Id" = s.patient_id
LEFT JOIN "Appointments" a
  ON a."CourseId" = s.course_id
 AND a."ScheduledDateTime"::date = s.scheduled_at::date
 AND NOT a."IsDeleted"
WHERE a."Id" IS NULL;


