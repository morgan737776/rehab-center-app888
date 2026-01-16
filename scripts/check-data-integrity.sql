-- Проверка целостности данных и связей между таблицами
\echo '========================================'
\echo '  ПРОВЕРКА ЦЕЛОСТНОСТИ ДАННЫХ'
\echo '========================================'

-- Проверка связей Appointments
\echo ''
\echo '1. Проверка связей Appointments:'
SELECT 
    'Appointments без валидного PatientId: ' || COUNT(*)::text
FROM scheduling.appointment a
WHERE NOT EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = a.patient_id)
UNION ALL
SELECT 
    'Appointments без валидного StaffId: ' || COUNT(*)::text
FROM scheduling.appointment a
WHERE NOT EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = a.staff_id)
UNION ALL
SELECT 
    'Appointments без валидного ServiceId: ' || COUNT(*)::text
FROM scheduling.appointment a
WHERE a.service_id IS NOT NULL 
  AND NOT EXISTS (SELECT 1 FROM public.service sv WHERE sv.id = a.service_id)
UNION ALL
SELECT 
    'Appointments с валидной связью CourseId: ' || COUNT(*)::text
FROM scheduling.appointment a
WHERE a.course_id IS NOT NULL
  AND EXISTS (SELECT 1 FROM rehab.rehabilitation_courses rc WHERE rc.id = a.course_id);

-- Проверка связей Encounters
\echo ''
\echo '2. Проверка связей Encounters:'
SELECT 
    'Encounters без валидного PatientId: ' || COUNT(*)::text
FROM clinical.encounters e
WHERE NOT EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = e.patient_id)
UNION ALL
SELECT 
    'Encounters без валидного StaffId: ' || COUNT(*)::text
FROM clinical.encounters e
WHERE e.staff_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = e.staff_id)
UNION ALL
SELECT 
    'Encounters с валидной связью AppointmentId: ' || COUNT(*)::text
FROM clinical.encounters e
WHERE e.appointment_id IS NOT NULL
  AND EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = e.appointment_id);

-- Проверка связей ClinicalDocuments
\echo ''
\echo '3. Проверка связей ClinicalDocuments:'
SELECT 
    'ClinicalDocuments без валидного EncounterId: ' || COUNT(*)::text
FROM clinical.clinical_document cd
WHERE NOT EXISTS (SELECT 1 FROM clinical.encounters e WHERE e.id = cd.encounter_id)
UNION ALL
SELECT 
    'ClinicalDocuments без валидного StaffId: ' || COUNT(*)::text
FROM clinical.clinical_document cd
WHERE NOT EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = cd.staff_id);

-- Проверка связей EncounterDiagnoses
\echo ''
\echo '4. Проверка связей EncounterDiagnoses:'
SELECT 
    'EncounterDiagnoses без валидного EncounterId: ' || COUNT(*)::text
FROM clinical.encounter_diagnosis ed
WHERE NOT EXISTS (SELECT 1 FROM clinical.encounters e WHERE e.id = ed.encounter_id);

-- Проверка связей AppointmentStaff
\echo ''
\echo '5. Проверка связей AppointmentStaff:'
SELECT 
    'AppointmentStaff без валидного AppointmentId: ' || COUNT(*)::text
FROM scheduling.appointment_staff ast
WHERE NOT EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = ast.appointment_id)
UNION ALL
SELECT 
    'AppointmentStaff без валидного StaffId: ' || COUNT(*)::text
FROM scheduling.appointment_staff ast
WHERE NOT EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = ast.staff_id);

-- Проверка связей RehabCourses
\echo ''
\echo '6. Проверка связей RehabCourses:'
SELECT 
    'RehabCourses без валидного PatientId: ' || COUNT(*)::text
FROM rehab.rehabilitation_courses rc
WHERE NOT EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = rc.patient_id);

-- Общая статистика связей
\echo ''
\echo '========================================'
\echo '  СТАТИСТИКА СВЯЗЕЙ'
\echo '========================================'
SELECT 
    'Appointments -> Patients: ' || COUNT(*)::text || ' связей'
FROM scheduling.appointment a
WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = a.patient_id)
UNION ALL
SELECT 
    'Appointments -> Staff: ' || COUNT(*)::text || ' связей'
FROM scheduling.appointment a
WHERE EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = a.staff_id)
UNION ALL
SELECT 
    'Encounters -> Patients: ' || COUNT(*)::text || ' связей'
FROM clinical.encounters e
WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = e.patient_id)
UNION ALL
SELECT 
    'ClinicalDocuments -> Encounters: ' || COUNT(*)::text || ' связей'
FROM clinical.clinical_document cd
WHERE EXISTS (SELECT 1 FROM clinical.encounters e WHERE e.id = cd.encounter_id)
UNION ALL
SELECT 
    'AppointmentStaff -> Appointments: ' || COUNT(*)::text || ' связей'
FROM scheduling.appointment_staff ast
WHERE EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = ast.appointment_id);

