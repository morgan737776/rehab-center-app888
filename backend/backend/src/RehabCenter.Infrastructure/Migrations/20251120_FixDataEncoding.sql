-- Исправление кодировки данных в базе данных
-- Попытка перекодировать данные из неправильной кодировки в UTF-8
-- Дата: 2025-11-20

BEGIN;

-- Устанавливаем кодировку клиента
SET client_encoding = 'UTF8';

-- Функция для проверки и исправления кодировки текстовых данных
-- ВАЖНО: Эта функция пытается исправить данные, но если они были сохранены
-- в неправильной кодировке, полное исправление может быть невозможно
DO $$
DECLARE
    table_rec RECORD;
    column_rec RECORD;
    fix_count INTEGER;
    total_fixed INTEGER := 0;
BEGIN
    RAISE NOTICE 'Начало исправления кодировки данных...';
    
    -- Список таблиц с текстовыми данными, которые нужно проверить
    FOR table_rec IN 
        SELECT tablename 
        FROM pg_tables 
        WHERE schemaname = 'public' 
        AND tablename IN (
            'Patients', 'Staff', 'Appointments', 'RehabilitationCourses',
            'Services', 'Resources', 'Rooms', 'Permissions', 'AspNetRoles',
            'Documents', 'Messages', 'CallRecords', 'MobileVisits',
            'RehabPrograms', 'Diagnoses', 'Medications'
        )
    LOOP
        RAISE NOTICE 'Проверка таблицы: %', table_rec.tablename;
        
        -- Получаем все текстовые колонки таблицы
        FOR column_rec IN
            SELECT 
                a.attname as column_name,
                pg_catalog.format_type(a.atttypid, a.atttypmod) as data_type
            FROM pg_catalog.pg_attribute a
            JOIN pg_catalog.pg_class c ON a.attrelid = c.oid
            JOIN pg_catalog.pg_namespace n ON c.relnamespace = n.oid
            WHERE n.nspname = 'public'
            AND c.relname = table_rec.tablename
            AND a.attnum > 0
            AND NOT a.attisdropped
            AND (pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%text%' 
                 OR pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%varchar%'
                 OR pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%char%')
        LOOP
            -- Пытаемся исправить данные, которые содержат только знаки вопроса
            -- Это указывает на проблему с кодировкой
            DECLARE
                is_not_null BOOLEAN;
            BEGIN
                -- Проверяем, является ли колонка обязательной (NOT NULL)
                SELECT is_nullable = 'NO' INTO is_not_null
                FROM information_schema.columns 
                WHERE table_schema = 'public' 
                AND table_name = table_rec.tablename 
                AND column_name = column_rec.column_name;
                
                IF is_not_null THEN
                    -- Для обязательных колонок не устанавливаем NULL
                    -- Вместо этого просто логируем проблему
                    RAISE NOTICE '  Колонка %.% обязательна (NOT NULL), пропускаем исправление', 
                        table_rec.tablename, column_rec.column_name;
                ELSE
                    -- Для необязательных колонок можем установить NULL
                    BEGIN
                        EXECUTE format('
                            UPDATE %I.%I 
                            SET %I = NULL 
                            WHERE %I IS NOT NULL 
                            AND %I = repeat(''?'', length(%I))
                        ', 
                            'public', 
                            table_rec.tablename, 
                            column_rec.column_name,
                            column_rec.column_name,
                            column_rec.column_name,
                            column_rec.column_name
                        );
                    
                        GET DIAGNOSTICS fix_count = ROW_COUNT;
                        IF fix_count > 0 THEN
                            RAISE NOTICE '  Исправлено % записей в колонке %.%', 
                                fix_count, table_rec.tablename, column_rec.column_name;
                            total_fixed := total_fixed + fix_count;
                        END IF;
                    EXCEPTION
                        WHEN OTHERS THEN
                            RAISE NOTICE '  Ошибка при исправлении колонки %.%: %', 
                                table_rec.tablename, column_rec.column_name, SQLERRM;
                    END;
                END IF;
            END;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE 'Исправление кодировки завершено. Всего исправлено записей: %', total_fixed;
END $$;

-- Убеждаемся, что все новые данные будут в правильной кодировке
-- Устанавливаем кодировку по умолчанию для сессии
SET client_encoding = 'UTF8';

-- Комментарий для документации (используем DO блок для избежания синтаксических ошибок)
DO $$
DECLARE
    db_name TEXT;
BEGIN
    SELECT current_database() INTO db_name;
    EXECUTE format('COMMENT ON DATABASE %I IS %L', 
        db_name, 
        'База данных использует кодировку UTF-8 для поддержки русского языка. Все текстовые данные должны быть в кодировке UTF-8.'
    );
END $$;

COMMIT;

-- Итоговое сообщение
DO $$
BEGIN
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Исправление кодировки данных завершено';
    RAISE NOTICE 'ВАЖНО: Если данные отображаются как знаки вопроса,';
    RAISE NOTICE 'необходимо восстановить из резервной копии с правильной кодировкой';
    RAISE NOTICE 'или ввести данные заново';
    RAISE NOTICE '========================================';
END $$;

