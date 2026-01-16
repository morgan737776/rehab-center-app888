# Партиционирование таблицы ClinicalDocuments

## Описание

Таблица `ClinicalDocuments` партиционирована по годам на основе поля `ExaminationDate` для оптимизации производительности запросов по времени.

## Преимущества партиционирования

1. **Partition Pruning**: PostgreSQL автоматически пропускает ненужные партиции при запросах по дате
2. **Быстрое удаление старых данных**: Вместо `DELETE` можно просто удалить партицию (`DROP PARTITION`)
3. **Улучшенная производительность**: Запросы работают только с релевантными партициями
4. **Масштабируемость**: Каждая партиция управляется независимо

## Структура партиций

- **ClinicalDocuments_Before2020**: Документы до 2020 года
- **ClinicalDocuments_2020**: Документы за 2020 год
- **ClinicalDocuments_2021**: Документы за 2021 год
- ...
- **ClinicalDocuments_{текущий_год}**: Документы за текущий год
- **ClinicalDocuments_{текущий_год+1}**: Документы на следующий год
- **ClinicalDocuments_Future**: Документы после текущего года + 1

## Миграция

### Шаг 1: Создание партиций

Выполните скрипт для создания партиционированной таблицы и партиций:

```sql
\i PartitionClinicalDocumentsByYear.sql
```

Этот скрипт:
- Создает партиционированную таблицу `ClinicalDocuments_Partitioned`
- Создает партиции для каждого года (2020 - текущий год + 1)
- Создает партиции для старых и будущих данных
- Копирует существующие данные из оригинальной таблицы
- Создает все необходимые индексы
- Создает функции для управления партициями

### Шаг 2: Миграция данных

После успешного создания партиций выполните скрипт для переключения таблиц:

```sql
\i MigrateDataToPartitionedTable.sql
```

Этот скрипт:
- Проверяет целостность данных
- Переименовывает оригинальную таблицу в `ClinicalDocuments_Backup`
- Переименовывает партиционированную таблицу в `ClinicalDocuments`
- Обновляет зависимости и внешние ключи

### Шаг 3: Проверка

Проверьте, что все работает корректно:

```sql
-- Проверка количества записей
SELECT COUNT(*) FROM clinical."ClinicalDocuments";

-- Просмотр статистики по партициям
SELECT * FROM clinical."ClinicalDocuments_Partition_Stats";

-- Просмотр информации о партициях
SELECT * FROM clinical.get_clinical_documents_partition_info();
```

## Управление партициями

### Создание партиции на новый год

Для создания партиции на следующий год используйте функцию:

```sql
-- Создать партицию на 2026 год
SELECT clinical.create_clinical_documents_partition_for_year(2026);

-- Или автоматически создать партиции на несколько лет вперед
SELECT clinical.ensure_clinical_documents_partitions_for_next_years(2);
```

**Рекомендуется**: Настроить автоматический вызов `ensure_clinical_documents_partitions_for_next_years(2)` ежегодно (через cron или scheduled job).

### Миграция данных пакетами

Если нужно мигрировать большое количество данных пакетами:

```sql
SELECT * FROM clinical.migrate_clinical_documents_to_partitioned(1000, 100);
```

Параметры:
- `batch_size` (1000): Размер пакета
- `max_batches` (100): Максимальное количество пакетов

### Удаление старых партиций

Для удаления старых данных (например, старше 10 лет):

```sql
-- Удалить партицию за 2015 год (если она существует)
DROP TABLE IF EXISTS clinical."ClinicalDocuments_2015";
```

**ВАЖНО**: Это удалит все данные в этой партиции безвозвратно!

### Добавление новой партиции вручную

Если нужно создать партицию вручную:

```sql
CREATE TABLE clinical."ClinicalDocuments_2027" 
PARTITION OF clinical."ClinicalDocuments"
FOR VALUES FROM ('2027-01-01') TO ('2028-01-01');
```

## Мониторинг

### Статистика по партициям

```sql
-- Общая статистика
SELECT * FROM clinical."ClinicalDocuments_Partition_Stats";

-- Детальная информация о партициях
SELECT * FROM clinical.get_clinical_documents_partition_info();

-- Размер каждой партиции
SELECT 
    schemaname,
    tablename AS partition_name,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS size
FROM pg_tables
WHERE schemaname = 'clinical'
    AND tablename LIKE 'ClinicalDocuments_%'
ORDER BY tablename;
```

### Проверка распределения данных

```sql
-- Распределение записей по годам
SELECT 
    DATE_TRUNC('year', "ExaminationDate")::date AS year,
    COUNT(*) AS document_count
FROM clinical."ClinicalDocuments"
GROUP BY DATE_TRUNC('year', "ExaminationDate")
ORDER BY year DESC;
```

## EF Core интеграция

EF Core **не поддерживает** партиционирование напрямую, но работает с партиционированными таблицами без изменений. Все запросы работают как обычно, PostgreSQL автоматически применяет partition pruning.

**Важно**: 
- EF Core работает с таблицей `ClinicalDocuments` как обычно
- Партиционирование управляется только через SQL скрипты
- Индексы создаются автоматически на всех партициях
- Внешние ключи работают как обычно

## Откат изменений

Если нужно откатить партиционирование:

```sql
-- 1. Переименовать партиционированную таблицу
ALTER TABLE clinical."ClinicalDocuments" RENAME TO "ClinicalDocuments_Partitioned";

-- 2. Восстановить оригинальную таблицу из backup
ALTER TABLE clinical."ClinicalDocuments_Backup" RENAME TO "ClinicalDocuments";

-- 3. После проверки удалить партиционированную таблицу и партиции
-- DROP TABLE clinical."ClinicalDocuments_Partitioned" CASCADE;
```

## Производительность

### Оптимизация запросов

PostgreSQL автоматически использует partition pruning для запросов с фильтром по `ExaminationDate`:

```sql
-- Этот запрос будет работать только с партицией 2024 года
SELECT * FROM clinical."ClinicalDocuments"
WHERE "ExaminationDate" >= '2024-01-01' 
  AND "ExaminationDate" < '2025-01-01';
```

### Индексы

Все индексы создаются автоматически на каждой партиции. Это означает:
- Меньший размер каждого индекса
- Быстрее обновление индексов
- Лучшая производительность запросов

### VACUUM и ANALYZE

Рекомендуется запускать `VACUUM` и `ANALYZE` на отдельных партициях:

```sql
VACUUM ANALYZE clinical."ClinicalDocuments_2024";
```

## Резервное копирование

При резервном копировании можно исключать старые партиции:

```bash
# Резервное копирование только текущего года и будущих партиций
pg_dump -t 'clinical.ClinicalDocuments_2024' -t 'clinical.ClinicalDocuments_2025' ...
```

## Рекомендации

1. **Автоматическое создание партиций**: Настроить ежегодный запуск `ensure_clinical_documents_partitions_for_next_years(2)`
2. **Мониторинг размера**: Регулярно проверять размер партиций
3. **Архивирование**: Перемещать старые данные в архив перед удалением партиций
4. **Производительность**: Использовать фильтры по `ExaminationDate` в запросах для partition pruning

