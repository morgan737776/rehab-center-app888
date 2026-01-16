-- create-performance-indexes.sql
-- Создание индексов для оптимизации производительности

-- ============================================
-- 1. Индексы для таблицы AspNetUsers (Users)
-- ============================================
CREATE INDEX IF NOT EXISTS idx_users_email ON "AspNetUsers"(email);
CREATE INDEX IF NOT EXISTS idx_users_isactive ON "AspNetUsers"("IsActive");
CREATE INDEX IF NOT EXISTS idx_users_email_isactive ON "AspNetUsers"(email, "IsActive");

-- ============================================
-- 2. Индексы для таблицы Patients
-- ============================================
CREATE INDEX IF NOT EXISTS idx_patients_createdat ON "Patients"("CreatedAt");
CREATE INDEX IF NOT EXISTS idx_patients_status ON "Patients"("Status");
CREATE INDEX IF NOT EXISTS idx_patients_createdat_status ON "Patients"("CreatedAt", "Status");

-- ============================================
-- 3. Индексы для таблицы Appointments
-- ============================================
CREATE INDEX IF NOT EXISTS idx_appointments_patientid ON "Appointments"("PatientId");
CREATE INDEX IF NOT EXISTS idx_appointments_scheduledat ON "Appointments"("ScheduledAt");
CREATE INDEX IF NOT EXISTS idx_appointments_status ON "Appointments"("Status");
CREATE INDEX IF NOT EXISTS idx_appointments_patientid_scheduledat ON "Appointments"("PatientId", "ScheduledAt");
CREATE INDEX IF NOT EXISTS idx_appointments_scheduledat_status ON "Appointments"("ScheduledAt", "Status");

-- ============================================
-- 4. Индексы для таблицы Staff
-- ============================================
CREATE INDEX IF NOT EXISTS idx_staff_userid ON "Staff"("UserId");
CREATE INDEX IF NOT EXISTS idx_staff_isactive ON "Staff"("IsActive");
CREATE INDEX IF NOT EXISTS idx_staff_userid_isactive ON "Staff"("UserId", "IsActive");

-- ============================================
-- 5. Индексы для таблицы UserActivities (логирование активности)
-- ============================================
CREATE INDEX IF NOT EXISTS idx_useractivities_userid ON "UserActivities"("UserId");
CREATE INDEX IF NOT EXISTS idx_useractivities_action ON "UserActivities"("Action");
CREATE INDEX IF NOT EXISTS idx_useractivities_createdat ON "UserActivities"("CreatedAt");
CREATE INDEX IF NOT EXISTS idx_useractivities_userid_createdat ON "UserActivities"("UserId", "CreatedAt");

-- ============================================
-- 6. Индексы для таблицы AuditLogs (аудит)
-- ============================================
CREATE INDEX IF NOT EXISTS idx_auditlogs_entitytype ON "AuditLogs"("EntityType");
CREATE INDEX IF NOT EXISTS idx_auditlogs_createdat ON "AuditLogs"("CreatedAt");
CREATE INDEX IF NOT EXISTS idx_auditlogs_entitytype_entityid ON "AuditLogs"("EntityType", "EntityId");

-- ============================================
-- 7. Индексы для таблицы SocialMonitoringCalls
-- ============================================
CREATE INDEX IF NOT EXISTS idx_socialmonitoringcalls_createdat ON "SocialMonitoringCalls"("CreatedAt");
CREATE INDEX IF NOT EXISTS idx_socialmonitoringcalls_status ON "SocialMonitoringCalls"("Status");

-- ============================================
-- 8. Индексы для таблицы Messages (мессенджер)
-- ============================================
CREATE INDEX IF NOT EXISTS idx_messages_conversationid ON "Messages"("ConversationId");
CREATE INDEX IF NOT EXISTS idx_messages_createdat ON "Messages"("CreatedAt");
CREATE INDEX IF NOT EXISTS idx_messages_conversationid_createdat ON "Messages"("ConversationId", "CreatedAt");

-- ============================================
-- 9. Индексы для таблицы Notifications
-- ============================================
CREATE INDEX IF NOT EXISTS idx_notifications_userid ON "Notifications"("UserId");
CREATE INDEX IF NOT EXISTS idx_notifications_isread ON "Notifications"("IsRead");
CREATE INDEX IF NOT EXISTS idx_notifications_createdat ON "Notifications"("CreatedAt");
CREATE INDEX IF NOT EXISTS idx_notifications_userid_isread ON "Notifications"("UserId", "IsRead");

-- ============================================
-- 10. Обновление статистики после создания индексов
-- ============================================
ANALYZE;

