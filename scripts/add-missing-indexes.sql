-- add-missing-indexes.sql
-- Добавление недостающих индексов для оптимизации медленных запросов

-- ============================================
-- 1. Индексы для таблицы AspNetUsers (99.89% Seq Scan)
-- ============================================
-- Индекс для поиска по email (используется в аутентификации)
CREATE INDEX IF NOT EXISTS idx_aspnetusers_email ON "AspNetUsers"(email) WHERE email IS NOT NULL;

-- Индекс для фильтрации активных пользователей
CREATE INDEX IF NOT EXISTS idx_aspnetusers_isactive ON "AspNetUsers"("IsActive");

-- Индекс для поиска по NormalizedEmail (используется Identity)
CREATE INDEX IF NOT EXISTS idx_aspnetusers_normalizedemail ON "AspNetUsers"("NormalizedEmail") WHERE "NormalizedEmail" IS NOT NULL;

-- Индекс для поиска по NormalizedUserName (используется Identity)
CREATE INDEX IF NOT EXISTS idx_aspnetusers_normalizedusername ON "AspNetUsers"("NormalizedUserName") WHERE "NormalizedUserName" IS NOT NULL;

-- ============================================
-- 2. Индексы для таблицы Patients (99.76% Seq Scan)
-- ============================================
-- Индекс для фильтрации не удаленных пациентов (используется везде)
CREATE INDEX IF NOT EXISTS idx_patients_isdeleted ON "Patients"("IsDeleted") WHERE "IsDeleted" = false;

-- Индекс для фильтрации по статусу
CREATE INDEX IF NOT EXISTS idx_patients_status ON "Patients"("Status");

-- Индекс для сортировки по дате создания
CREATE INDEX IF NOT EXISTS idx_patients_createdat ON "Patients"("CreatedAt");

-- Составной индекс для частых запросов
CREATE INDEX IF NOT EXISTS idx_patients_isdeleted_status ON "Patients"("IsDeleted", "Status") WHERE "IsDeleted" = false;

-- ============================================
-- 3. Индексы для таблицы Appointments (медленные запросы)
-- ============================================
-- Индекс для фильтрации по дате (используется в dashboard и сегодняшних назначениях)
CREATE INDEX IF NOT EXISTS idx_appointments_scheduleddatetime ON "Appointments"("ScheduledDateTime");

-- Индекс для фильтрации не удаленных назначений
CREATE INDEX IF NOT EXISTS idx_appointments_isdeleted ON "Appointments"("IsDeleted") WHERE "IsDeleted" = false;

-- Индекс для фильтрации по статусу
CREATE INDEX IF NOT EXISTS idx_appointments_status ON "Appointments"("Status");

-- Составной индекс для сегодняшних назначений (частый запрос)
CREATE INDEX IF NOT EXISTS idx_appointments_today ON "Appointments"("ScheduledDateTime", "IsDeleted", "Status") 
  WHERE "IsDeleted" = false AND "Status" != 'Cancelled';

-- Индекс для связи с пациентами
CREATE INDEX IF NOT EXISTS idx_appointments_patientid ON "Appointments"("PatientId");

-- Индекс для связи со сотрудниками
CREATE INDEX IF NOT EXISTS idx_appointments_staffid ON "Appointments"("StaffId");

-- Составной индекс для фильтрации по дате и статусу
CREATE INDEX IF NOT EXISTS idx_appointments_scheduleddatetime_status ON "Appointments"("ScheduledDateTime", "Status") 
  WHERE "IsDeleted" = false;

-- ============================================
-- 4. Индексы для таблицы Staff (99.50% Seq Scan)
-- ============================================
-- Индекс для фильтрации активных сотрудников
CREATE INDEX IF NOT EXISTS idx_staff_isactive ON "Staff"("IsActive");

-- Индекс для фильтрации не удаленных сотрудников
CREATE INDEX IF NOT EXISTS idx_staff_isdeleted ON "Staff"("IsDeleted") WHERE "IsDeleted" = false;

-- Составной индекс для частых запросов
CREATE INDEX IF NOT EXISTS idx_staff_isdeleted_isactive ON "Staff"("IsDeleted", "IsActive") 
  WHERE "IsDeleted" = false AND "IsActive" = true;

-- ============================================
-- 5. Индексы для таблицы RehabilitationCourses (100% Seq Scan)
-- ============================================
-- Индекс для фильтрации по статусу
CREATE INDEX IF NOT EXISTS idx_rehabilitationcourses_status ON "RehabilitationCourses"("Status");

-- Индекс для фильтрации не удаленных курсов
CREATE INDEX IF NOT EXISTS idx_rehabilitationcourses_isdeleted ON "RehabilitationCourses"("IsDeleted") WHERE "IsDeleted" = false;

-- Составной индекс для активных курсов
CREATE INDEX IF NOT EXISTS idx_rehabilitationcourses_active ON "RehabilitationCourses"("Status", "IsDeleted") 
  WHERE "IsDeleted" = false AND "Status" = 0; -- CourseStatus.Active = 0

-- Индекс для связи с пациентами
CREATE INDEX IF NOT EXISTS idx_rehabilitationcourses_patientid ON "RehabilitationCourses"("PatientId");

-- ============================================
-- 6. Индексы для таблицы AspNetRoles (100% Seq Scan)
-- ============================================
-- Индекс для поиска по NormalizedRoleName (используется Identity)
CREATE INDEX IF NOT EXISTS idx_aspnetroles_normalizedrolename ON "AspNetRoles"("NormalizedName") WHERE "NormalizedName" IS NOT NULL;

-- ============================================
-- 7. Индексы для таблицы AspNetUserRoles (99.52% Seq Scan)
-- ============================================
-- Индекс для связи пользователей с ролями
CREATE INDEX IF NOT EXISTS idx_aspnetuserroles_userid ON "AspNetUserRoles"("UserId");

CREATE INDEX IF NOT EXISTS idx_aspnetuserroles_roleid ON "AspNetUserRoles"("RoleId");

-- Составной индекс для быстрого поиска ролей пользователя
CREATE INDEX IF NOT EXISTS idx_aspnetuserroles_userid_roleid ON "AspNetUserRoles"("UserId", "RoleId");

-- ============================================
-- 8. Индексы для таблицы CommitteeAppointments (100% Seq Scan)
-- ============================================
-- Индекс для фильтрации по дате
CREATE INDEX IF NOT EXISTS idx_committeeappointments_scheduleddatetime ON "CommitteeAppointments"("ScheduledDateTime");

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_committeeappointments_isdeleted ON "CommitteeAppointments"("IsDeleted") WHERE "IsDeleted" = false;

-- Индекс для сегодняшних записей
CREATE INDEX IF NOT EXISTS idx_committeeappointments_today ON "CommitteeAppointments"("ScheduledDateTime", "IsDeleted") 
  WHERE "IsDeleted" = false;

-- ============================================
-- 9. Индексы для таблицы BedOccupancies (100% Seq Scan)
-- ============================================
-- Индекс для фильтрации активных загруженностей
CREATE INDEX IF NOT EXISTS idx_bedoccupancies_dischargedate ON "BedOccupancies"("DischargeDate") WHERE "DischargeDate" IS NULL;

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_bedoccupancies_isdeleted ON "BedOccupancies"("IsDeleted") WHERE "IsDeleted" = false;

-- ============================================
-- 10. Индексы для таблицы MobileVisits (100% Seq Scan)
-- ============================================
-- Индекс для фильтрации по дате
CREATE INDEX IF NOT EXISTS idx_mobilevisits_scheduleddatetime ON "MobileVisits"("ScheduledDateTime");

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_mobilevisits_isdeleted ON "MobileVisits"("IsDeleted") WHERE "IsDeleted" = false;

-- Индекс для сегодняшних визитов
CREATE INDEX IF NOT EXISTS idx_mobilevisits_today ON "MobileVisits"("ScheduledDateTime", "IsDeleted") 
  WHERE "IsDeleted" = false;

-- ============================================
-- 11. Индексы для таблицы WaitingListEntries (100% Seq Scan)
-- ============================================
-- Индекс для фильтрации активных записей
CREATE INDEX IF NOT EXISTS idx_waitinglistentries_isactive ON "WaitingListEntries"("IsActive");

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_waitinglistentries_isdeleted ON "WaitingListEntries"("IsDeleted") WHERE "IsDeleted" = false;

-- Составной индекс для активных записей
CREATE INDEX IF NOT EXISTS idx_waitinglistentries_active ON "WaitingListEntries"("IsActive", "IsDeleted") 
  WHERE "IsDeleted" = false AND "IsActive" = true;

-- ============================================
-- 12. Индексы для таблицы Resources (100% Seq Scan)
-- ============================================
-- Индекс для фильтрации активных ресурсов
CREATE INDEX IF NOT EXISTS idx_resources_isactive ON "Resources"("IsActive");

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_resources_isdeleted ON "Resources"("IsDeleted") WHERE "IsDeleted" = false;

-- ============================================
-- 13. Индексы для таблицы Services (97.91% Seq Scan)
-- ============================================
-- Индекс для фильтрации активных услуг
CREATE INDEX IF NOT EXISTS idx_services_isactive ON "Services"("IsActive");

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_services_isdeleted ON "Services"("IsDeleted") WHERE "IsDeleted" = false;

-- Составной индекс для активных услуг
CREATE INDEX IF NOT EXISTS idx_services_active ON "Services"("IsActive", "IsDeleted") 
  WHERE "IsDeleted" = false AND "IsActive" = true;

-- ============================================
-- 14. Индексы для таблицы CallRecords (используется в dashboard)
-- ============================================
-- Индекс для фильтрации по дате
CREATE INDEX IF NOT EXISTS idx_callrecords_calldatetime ON "CallRecords"("CallDateTime");

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_callrecords_isdeleted ON "CallRecords"("IsDeleted") WHERE "IsDeleted" = false;

-- Индекс для сегодняшних записей
CREATE INDEX IF NOT EXISTS idx_callrecords_today ON "CallRecords"("CallDateTime", "IsDeleted") 
  WHERE "IsDeleted" = false;

-- ============================================
-- 15. Индексы для таблицы MobileBrigades
-- ============================================
-- Индекс для фильтрации активных бригад
CREATE INDEX IF NOT EXISTS idx_mobilebrigades_isactive ON "MobileBrigades"("IsActive");

-- Индекс для фильтрации не удаленных
CREATE INDEX IF NOT EXISTS idx_mobilebrigades_isdeleted ON "MobileBrigades"("IsDeleted") WHERE "IsDeleted" = false;

-- ============================================
-- 16. Индексы для таблицы Beds (73.39% Seq Scan)
-- ============================================
-- Индекс для фильтрации не удаленных кроватей
CREATE INDEX IF NOT EXISTS idx_beds_isdeleted ON "Beds"("IsDeleted") WHERE "IsDeleted" = false;

-- ============================================
-- 17. Обновление статистики после создания индексов
-- ============================================
ANALYZE;

