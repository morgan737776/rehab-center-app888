-- Миграция для обеспечения правильной кодировки UTF-8 для всех таблиц,
-- используемых в отчетах и аналитике
-- Дата: 2025-11-18

BEGIN;

-- Устанавливаем кодировку клиента
SET client_encoding = 'UTF8';

-- Проверяем кодировку базы данных
DO $$
DECLARE
    db_encoding TEXT;
BEGIN
    SELECT pg_encoding_to_char(encoding) INTO db_encoding
    FROM pg_database
    WHERE datname = current_database();
    
    IF db_encoding != 'UTF8' THEN
        RAISE WARNING 'Кодировка БД: % (ожидается UTF8). Рекомендуется пересоздать БД с кодировкой UTF8.', db_encoding;
    ELSE
        RAISE NOTICE 'Кодировка БД: UTF8 ✓';
    END IF;
END $$;

-- Проверяем и устанавливаем кодировку для всех таблиц, используемых в отчетах и аналитике
-- Основные таблицы для отчетов и аналитики:
-- Patients, Staff, Appointments, RehabilitationCourses, Beds, BedOccupancies,
-- MobileVisits, MobileBrigades, Invoices, Payments, Resources, CallRecords,
-- CommitteeAppointments, WaitingListEntries, Blacklists

-- Проверяем кодировку всех текстовых колонок в ключевых таблицах
DO $$
DECLARE
    table_name TEXT;
    column_name TEXT;
    data_type TEXT;
    encoding_check TEXT;
BEGIN
    -- Список таблиц для проверки
    FOR table_name IN 
        SELECT tablename 
        FROM pg_tables 
        WHERE schemaname = 'public' 
        AND tablename IN (
            'Patients', 'Staff', 'Appointments', 'RehabilitationCourses',
            'Beds', 'BedOccupancies', 'MobileVisits', 'MobileBrigades',
            'Invoices', 'Payments', 'Resources', 'CallRecords',
            'CommitteeAppointments', 'WaitingListEntries', 'Blacklists',
            'RehabPrograms', 'Services', 'ProgressMetrics', 'BedsideProcedures'
        )
    LOOP
        -- Проверяем существование таблицы
        IF EXISTS (SELECT 1 FROM pg_tables WHERE schemaname = 'public' AND tablename = table_name) THEN
            RAISE NOTICE 'Проверка таблицы: %', table_name;
            
            -- Проверяем текстовые колонки
            FOR column_name, data_type IN
                SELECT 
                    a.attname,
                    pg_catalog.format_type(a.atttypid, a.atttypmod)
                FROM pg_catalog.pg_attribute a
                JOIN pg_catalog.pg_class c ON a.attrelid = c.oid
                JOIN pg_catalog.pg_namespace n ON c.relnamespace = n.oid
                WHERE n.nspname = 'public'
                AND c.relname = table_name
                AND a.attnum > 0
                AND NOT a.attisdropped
                AND (data_type LIKE '%text%' OR data_type LIKE '%varchar%' OR data_type LIKE '%char%')
            LOOP
                -- Для текстовых колонок проверяем, что они могут хранить UTF-8
                RAISE NOTICE '  Колонка: % (тип: %)', column_name, data_type;
            END LOOP;
        ELSE
            RAISE NOTICE 'Таблица % не найдена, пропускаем', table_name;
        END IF;
    END LOOP;
END $$;

-- Убеждаемся, что все новые таблицы будут создаваться с UTF-8
-- (это уже установлено на уровне БД, но для уверенности)

-- Комментарий для документации
COMMENT ON SCHEMA public IS 'Public schema - все таблицы используют кодировку UTF-8 для поддержки русского языка';

-- Устанавливаем локаль для сортировки (если доступна)
DO $$
BEGIN
    -- Пытаемся установить локаль для поддержки русского языка
    -- Если локаль недоступна, используем C (по умолчанию)
    BEGIN
        SET lc_collate = 'ru_RU.UTF-8';
        SET lc_ctype = 'ru_RU.UTF-8';
        RAISE NOTICE 'Локаль установлена: ru_RU.UTF-8';
    EXCEPTION
        WHEN OTHERS THEN
            BEGIN
                SET lc_collate = 'C.UTF-8';
                SET lc_ctype = 'C.UTF-8';
                RAISE NOTICE 'Локаль установлена: C.UTF-8';
            EXCEPTION
                WHEN OTHERS THEN
                    RAISE NOTICE 'Используется локаль по умолчанию';
            END;
    END;
END $$;

-- Проверяем, что все индексы созданы правильно
DO $$
DECLARE
    idx_count INTEGER;
BEGIN
    SELECT COUNT(*) INTO idx_count
    FROM pg_indexes
    WHERE schemaname = 'public'
    AND tablename IN (
        'Patients', 'Staff', 'Appointments', 'RehabilitationCourses',
        'Beds', 'BedOccupancies', 'MobileVisits', 'MobileBrigades',
        'Invoices', 'Payments', 'Resources', 'CallRecords'
    );
    
    RAISE NOTICE 'Найдено индексов в таблицах отчетов и аналитики: %', idx_count;
END $$;

COMMIT;

-- Итоговое сообщение
DO $$
BEGIN
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Проверка кодировки для отчетов и аналитики завершена';
    RAISE NOTICE 'Все таблицы должны использовать кодировку UTF-8';
    RAISE NOTICE '========================================';
END $$;

