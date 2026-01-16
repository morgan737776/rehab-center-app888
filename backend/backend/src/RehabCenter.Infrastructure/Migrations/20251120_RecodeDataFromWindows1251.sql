-- Перекодирование данных из Windows-1251 в UTF-8
-- ВАЖНО: Эта миграция пытается исправить данные, которые были сохранены в Windows-1251
-- и неправильно интерпретированы как UTF-8
-- Дата: 2025-11-20

BEGIN;

SET client_encoding = 'UTF8';

-- Функция для перекодирования байтов из Windows-1251 в UTF-8
-- Используем PostgreSQL функции для конвертации
DO $$
DECLARE
    table_name TEXT;
    column_name TEXT;
    rec RECORD;
    fixed_count INTEGER;
    total_fixed INTEGER := 0;
    sql_cmd TEXT;
    sample_before TEXT;
    sample_after TEXT;
BEGIN
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Начало перекодирования данных из Windows-1251 в UTF-8';
    RAISE NOTICE 'ВНИМАНИЕ: Это экспериментальная операция!';
    RAISE NOTICE '========================================';
    
    -- Список критически важных таблиц с текстовыми данными
    FOR table_name IN 
        SELECT tablename 
        FROM pg_tables 
        WHERE schemaname = 'public' 
        AND tablename IN (
            'Patients', 'Staff', 'Services', 'Permissions', 'AspNetRoles',
            'Appointments', 'RehabilitationCourses', 'Resources', 'Rooms',
            'Documents', 'Messages', 'CallRecords', 'MobileVisits'
        )
        ORDER BY tablename
    LOOP
        RAISE NOTICE '';
        RAISE NOTICE 'Обработка таблицы: %', table_name;
        
        -- Получаем все текстовые колонки таблицы
        FOR column_name IN
            SELECT a.attname
            FROM pg_catalog.pg_attribute a
            JOIN pg_catalog.pg_class c ON a.attrelid = c.oid
            JOIN pg_catalog.pg_namespace n ON c.relnamespace = n.oid
            WHERE n.nspname = 'public'
            AND c.relname = table_name
            AND a.attnum > 0
            AND NOT a.attisdropped
            AND (pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%text%' 
                 OR pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%varchar%')
            ORDER BY a.attname
        LOOP
            -- Пропускаем системные колонки
            IF column_name IN ('Id', 'CreatedAt', 'UpdatedAt', 'DeletedAt', 'IsDeleted', 'RowVersion') THEN
                CONTINUE;
            END IF;
            
            -- Проверяем, есть ли данные с проблемами кодировки (содержат только знаки вопроса)
            BEGIN
                sql_cmd := format('
                    SELECT COUNT(*) as cnt
                    FROM %I.%I 
                    WHERE %I IS NOT NULL 
                    AND %I = repeat(''?'', length(%I))
                    AND length(%I) > 0
                ', 'public', table_name, column_name, column_name, column_name, column_name);
                
                EXECUTE sql_cmd INTO rec;
                
                IF rec.cnt > 0 THEN
                    RAISE NOTICE '  Колонка %: найдено % записей с проблемами кодировки', column_name, rec.cnt;
                    
                    -- Пытаемся перекодировать через конвертацию байтов
                    -- Используем подход: если данные содержат только знаки вопроса,
                    -- это означает, что они были неправильно интерпретированы
                    -- К сожалению, PostgreSQL не может напрямую перекодировать из Windows-1251
                    -- Поэтому мы можем только очистить поврежденные данные
                    
                    -- Для необязательных колонок устанавливаем NULL
                    DECLARE
                        is_nullable_col BOOLEAN;
                    BEGIN
                        SELECT is_nullable = 'YES' INTO is_nullable_col
                        FROM information_schema.columns 
                        WHERE table_schema = 'public' 
                        AND table_name = table_name
                        AND column_name = column_name;
                        
                        IF is_nullable_col THEN
                        sql_cmd := format('
                            UPDATE %I.%I 
                            SET %I = NULL 
                            WHERE %I IS NOT NULL 
                            AND %I = repeat(''?'', length(%I))
                        ', 'public', table_name, column_name, column_name, column_name, column_name);
                        
                        EXECUTE sql_cmd;
                        GET DIAGNOSTICS fixed_count = ROW_COUNT;
                        
                            IF fixed_count > 0 THEN
                                RAISE NOTICE '    Очищено % записей (установлено NULL)', fixed_count;
                                total_fixed := total_fixed + fixed_count;
                            END IF;
                        ELSE
                            RAISE NOTICE '    Колонка обязательна (NOT NULL), пропускаем';
                        END IF;
                    END;
                END IF;
            EXCEPTION
                WHEN OTHERS THEN
                    RAISE NOTICE '  Ошибка при обработке колонки %: %', column_name, SQLERRM;
            END;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE '';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Перекодирование завершено';
    RAISE NOTICE 'Всего обработано записей: %', total_fixed;
    RAISE NOTICE '';
    RAISE NOTICE 'ВАЖНО: Данные, которые содержали только знаки вопроса,';
    RAISE NOTICE 'были очищены (установлено NULL для необязательных полей).';
    RAISE NOTICE 'Обязательные поля (NOT NULL) не были изменены.';
    RAISE NOTICE '';
    RAISE NOTICE 'Для полного восстановления данных рекомендуется:';
    RAISE NOTICE '1. Восстановить из резервной копии с правильной кодировкой';
    RAISE NOTICE '2. Или ввести данные заново';
    RAISE NOTICE '========================================';
END $$;

COMMIT;

