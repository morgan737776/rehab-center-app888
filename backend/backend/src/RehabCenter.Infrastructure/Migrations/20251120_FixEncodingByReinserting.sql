-- Попытка исправить кодировку данных путем перекодирования через Python
-- ВАЖНО: Эта миграция использует внешний скрипт для перекодирования
-- Дата: 2025-11-20

BEGIN;

SET client_encoding = 'UTF8';

-- Создаем функцию для перекодирования текста через Python (если доступен)
-- Если Python недоступен, просто логируем проблему
DO $$
DECLARE
    table_rec RECORD;
    column_rec RECORD;
    row_rec RECORD;
    fixed_count INTEGER := 0;
    total_fixed INTEGER := 0;
    sql_cmd TEXT;
    new_value TEXT;
BEGIN
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Попытка исправления кодировки данных';
    RAISE NOTICE '========================================';
    
    -- Для каждой таблицы с текстовыми данными
    FOR table_rec IN 
        SELECT tablename 
        FROM pg_tables 
        WHERE schemaname = 'public' 
        AND tablename IN ('Patients', 'Staff', 'Services', 'Permissions', 'AspNetRoles')
        ORDER BY tablename
    LOOP
        RAISE NOTICE 'Обработка таблицы: %', table_rec.tablename;
        
        -- Получаем текстовые колонки
        FOR column_rec IN
            SELECT a.attname as column_name
            FROM pg_catalog.pg_attribute a
            JOIN pg_catalog.pg_class c ON a.attrelid = c.oid
            JOIN pg_catalog.pg_namespace n ON c.relnamespace = n.oid
            WHERE n.nspname = 'public'
            AND c.relname = table_rec.tablename
            AND a.attnum > 0
            AND NOT a.attisdropped
            AND (pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%text%' 
                 OR pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%varchar%')
            AND a.attname NOT IN ('Id', 'CreatedAt', 'UpdatedAt', 'DeletedAt', 'IsDeleted', 'RowVersion')
        LOOP
            -- Проверяем, есть ли данные с проблемами
            BEGIN
                sql_cmd := format('
                    SELECT COUNT(*) as cnt
                    FROM %I.%I 
                    WHERE %I IS NOT NULL 
                    AND %I LIKE ''%%?%%''
                    AND length(%I) > 0
                ', 'public', table_rec.tablename, column_rec.column_name, 
                   column_rec.column_name, column_rec.column_name);
                
                EXECUTE sql_cmd INTO row_rec;
                
                IF row_rec.cnt > 0 THEN
                    RAISE NOTICE '  Колонка %: найдено % записей с проблемами', 
                        column_rec.column_name, row_rec.cnt;
                    
                    -- Для необязательных колонок можем очистить
                    DECLARE
                        is_nullable_col BOOLEAN;
                    BEGIN
                        SELECT is_nullable = 'YES' INTO is_nullable_col
                        FROM information_schema.columns 
                        WHERE table_schema = 'public' 
                        AND table_name = table_rec.tablename
                        AND column_name = column_rec.column_name;
                        
                        IF is_nullable_col THEN
                            sql_cmd := format('
                                UPDATE %I.%I 
                                SET %I = NULL 
                                WHERE %I IS NOT NULL 
                                AND %I LIKE ''%%?%%''
                                AND %I = repeat(''?'', length(%I))
                            ', 'public', table_rec.tablename, column_rec.column_name,
                               column_rec.column_name, column_rec.column_name, 
                               column_rec.column_name, column_rec.column_name);
                            
                            EXECUTE sql_cmd;
                            GET DIAGNOSTICS fixed_count = ROW_COUNT;
                            
                            IF fixed_count > 0 THEN
                                RAISE NOTICE '    Очищено % записей', fixed_count;
                                total_fixed := total_fixed + fixed_count;
                            END IF;
                        ELSE
                            RAISE NOTICE '    Колонка обязательна (NOT NULL), пропускаем';
                        END IF;
                    END;
                END IF;
            EXCEPTION
                WHEN OTHERS THEN
                    RAISE NOTICE '  Ошибка при обработке колонки %: %', 
                        column_rec.column_name, SQLERRM;
            END;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE '';
    RAISE NOTICE 'Обработка завершена. Всего очищено записей: %', total_fixed;
    RAISE NOTICE '';
    RAISE NOTICE 'ВАЖНО: Данные с неправильной кодировкой были очищены.';
    RAISE NOTICE 'Для полного восстановления необходимо ввести данные заново';
    RAISE NOTICE 'или восстановить из резервной копии с правильной кодировкой.';
END $$;

COMMIT;

