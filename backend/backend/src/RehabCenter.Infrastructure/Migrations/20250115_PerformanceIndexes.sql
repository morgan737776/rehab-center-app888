-- Миграция для создания индексов производительности
-- Дата: 2025-01-15
-- Описание: Индексы для оптимизации частых запросов

-- Индекс для поиска пациентов по ФИО
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Patients_LastName_FirstName_MiddleName" 
ON "Patients" ("LastName", "FirstName", "MiddleName") 
WHERE NOT "IsDeleted";

-- Индекс для поиска пациентов по телефону
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Patients_Phone" 
ON "Patients" ("Phone") 
WHERE NOT "IsDeleted" AND "Phone" IS NOT NULL;

-- Индекс для поиска пациентов по SNILS
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Patients_SNILS" 
ON "Patients" ("SNILS") 
WHERE NOT "IsDeleted" AND "SNILS" IS NOT NULL;

-- Индекс для поиска пациентов по полису
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Patients_MedicalPolicy" 
ON "Patients" ("MedicalPolicy") 
WHERE NOT "IsDeleted" AND "MedicalPolicy" IS NOT NULL;

-- Индекс для назначений по дате (уже может существовать, но проверяем)
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Appointments_ScheduledDateTime" 
ON "Appointments" ("ScheduledDateTime") 
WHERE NOT "IsDeleted";

-- Индекс для назначений по статусу и дате
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Appointments_Status_ScheduledDateTime" 
ON "Appointments" ("Status", "ScheduledDateTime") 
WHERE NOT "IsDeleted";

-- Индекс для назначений по сотруднику и дате
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Appointments_StaffId_ScheduledDateTime" 
ON "Appointments" ("StaffId", "ScheduledDateTime") 
WHERE NOT "IsDeleted";

-- Индекс для записей звонков по дате
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CallRecords_CallDateTime_Optimized" 
ON "CallRecords" ("CallDateTime" DESC) 
WHERE NOT "IsDeleted";

-- Индекс для записей звонков по статусу и дате
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CallRecords_Status_CallDateTime" 
ON "CallRecords" ("Status", "CallDateTime" DESC) 
WHERE NOT "IsDeleted";

-- Индекс для записей звонков по оператору
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CallRecords_OperatorId" 
ON "CallRecords" ("OperatorId") 
WHERE NOT "IsDeleted" AND "OperatorId" IS NOT NULL;

-- Индекс для комиссий по дате
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CommitteeAppointments_ScheduledDateTime_Optimized" 
ON "CommitteeAppointments" ("ScheduledDateTime") 
WHERE NOT "IsDeleted";

-- Индекс для курсов реабилитации по статусу
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RehabilitationCourses_Status" 
ON "RehabilitationCourses" ("Status") 
WHERE NOT "IsDeleted";

-- Индекс для курсов реабилитации по пациенту и статусу
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RehabilitationCourses_PatientId_Status" 
ON "RehabilitationCourses" ("PatientId", "Status") 
WHERE NOT "IsDeleted";

-- Индекс для сообщений по беседе и дате отправки
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Messages_ConversationId_SentAt" 
ON "Messages" ("ConversationId", "SentAt" DESC) 
WHERE NOT "IsDeleted";

-- Индекс для счетов по дате и статусу
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Invoices_IssueDate_Status" 
ON "Invoices" ("IssueDate", "Status") 
WHERE NOT "IsDeleted";

-- Индекс для кроватей по статусу
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Beds_Status" 
ON "Beds" ("Status") 
WHERE NOT "IsDeleted";

-- Комментарии к индексам
COMMENT ON INDEX "IX_Patients_LastName_FirstName_MiddleName" IS 'Индекс для оптимизации поиска пациентов по ФИО';
COMMENT ON INDEX "IX_Appointments_ScheduledDateTime" IS 'Индекс для оптимизации запросов назначений по дате';
COMMENT ON INDEX "IX_CallRecords_CallDateTime_Optimized" IS 'Индекс для оптимизации запросов записей звонков по дате';
COMMENT ON INDEX "IX_CommitteeAppointments_ScheduledDateTime_Optimized" IS 'Индекс для оптимизации запросов комиссий по дате';

