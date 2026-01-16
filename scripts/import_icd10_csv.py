#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Скрипт для импорта справочника МКБ-10 из CSV файла в PostgreSQL
Формат CSV: Код диагноза;Название диагноза;Код родителя
Первые 4 строки - заголовки (пропускаются)
"""

import csv
import sys
import os
from datetime import datetime

def parse_csv_to_sql(csv_file_path, sql_file_path=None):
    """
    Парсит CSV файл и генерирует SQL скрипт для импорта в PostgreSQL
    
    Args:
        csv_file_path: Путь к CSV файлу
        sql_file_path: Путь к выходному SQL файлу (опционально)
    
    Returns:
        Список словарей с данными: [{"code": "...", "description": "..."}, ...]
    """
    print(f"Начинаем парсинг CSV файла: {csv_file_path}")
    
    icd10_codes = []
    skipped_rows = 0
    total_rows = 0
    
    try:
        with open(csv_file_path, 'r', encoding='utf-8') as f:
            # Читаем CSV с разделителем ';'
            reader = csv.reader(f, delimiter=';')
            
            # Пропускаем первые 4 строки (заголовки)
            for i in range(4):
                try:
                    next(reader)
                except StopIteration:
                    break
            
            # Читаем данные
            for row_num, row in enumerate(reader, start=5):
                total_rows += 1
                
                # Проверяем, что в строке есть хотя бы код
                if len(row) < 1 or not row[0] or not row[0].strip():
                    skipped_rows += 1
                    continue
                
                code = row[0].strip()
                description = row[1].strip() if len(row) > 1 and row[1] else ''
                parent_code = row[2].strip() if len(row) > 2 and row[2] else ''
                
                # Пропускаем заголовки (если они остались)
                if code.startswith('Международная') or code.startswith('Сайт:') or code.startswith('Код диагноза'):
                    skipped_rows += 1
                    continue
                
                # Пропускаем пустые коды
                if not code or code == '':
                    skipped_rows += 1
                    continue
                
                # Валидация длины кода
                if len(code) > 20:
                    print(f"Предупреждение: Код слишком длинный (строка {row_num}): {code[:30]}...")
                    skipped_rows += 1
                    continue
                
                # Валидация описания
                if not description or description == '':
                    print(f"Предупреждение: Пустое описание (строка {row_num}, код: {code})")
                    # Не пропускаем, но используем код как описание
                    description = code
                
                # Экранируем одинарные кавычки в описании
                description = description.replace("'", "''")
                
                icd10_codes.append({
                    'code': code,
                    'description': description,
                    'parent_code': parent_code
                })
        
        print(f"Обработано строк: {total_rows}")
        print(f"Валидных записей: {len(icd10_codes)}")
        print(f"Пропущено строк: {skipped_rows}")
        
        # Генерируем SQL скрипт
        if sql_file_path:
            generate_sql_file(icd10_codes, sql_file_path)
            print(f"SQL скрипт создан: {sql_file_path}")
        
        return icd10_codes
        
    except FileNotFoundError:
        print(f"Ошибка: Файл не найден: {csv_file_path}")
        sys.exit(1)
    except Exception as e:
        print(f"Ошибка при чтении CSV: {e}")
        sys.exit(1)


def generate_sql_file(icd10_codes, sql_file_path):
    """
    Генерирует SQL файл для импорта данных в PostgreSQL
    """
    sql_content = []
    
    sql_content.append("-- ============================================")
    sql_content.append("-- ИМПОРТ МКБ-10 ИЗ CSV ФАЙЛА")
    sql_content.append(f"-- Сгенерировано: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    sql_content.append(f"-- Количество записей: {len(icd10_codes)}")
    sql_content.append("-- ============================================")
    sql_content.append("")
    sql_content.append("-- Очищаем существующие данные (опционально)")
    sql_content.append("-- UPDATE \"ICD10Codes\" SET \"IsDeleted\" = true, \"DeletedAt\" = NOW() WHERE \"IsDeleted\" = false;")
    sql_content.append("")
    sql_content.append("-- Или удаляем все:")
    sql_content.append("-- TRUNCATE TABLE \"ICD10Codes\";")
    sql_content.append("")
    sql_content.append("-- Вставляем новые данные")
    sql_content.append("INSERT INTO \"ICD10Codes\" (\"Id\", \"Code\", \"Description\", \"CreatedAt\", \"IsDeleted\") VALUES")
    
    # Генерируем VALUES для каждого кода
    values = []
    for idx, item in enumerate(icd10_codes):
        comma = ',' if idx < len(icd10_codes) - 1 else ';'
        values.append(f"    (gen_random_uuid(), '{item['code']}', '{item['description']}', NOW(), false){comma}")
    
    sql_content.extend(values)
    sql_content.append("")
    sql_content.append("-- Обновляем существующие записи (если нужно)")
    sql_content.append("-- UPDATE \"ICD10Codes\" AS icd")
    sql_content.append("-- SET \"Description\" = imp.\"Description\", \"UpdatedAt\" = NOW(), \"IsDeleted\" = false, \"DeletedAt\" = NULL")
    sql_content.append("-- FROM (VALUES")
    sql_content.append("--     ('код1', 'описание1'),")
    sql_content.append("--     ('код2', 'описание2')")
    sql_content.append("-- ) AS imp(\"Code\", \"Description\")")
    sql_content.append("-- WHERE icd.\"Code\" = imp.\"Code\" AND icd.\"Description\" != imp.\"Description\";")
    sql_content.append("")
    sql_content.append("-- Статистика")
    sql_content.append(f"SELECT COUNT(*) AS total_codes FROM \"ICD10Codes\" WHERE \"IsDeleted\" = false;")
    sql_content.append("")
    
    # Записываем в файл
    with open(sql_file_path, 'w', encoding='utf-8') as f:
        f.write('\n'.join(sql_content))


def generate_batch_insert_sql(icd10_codes, sql_file_path, batch_size=1000):
    """
    Генерирует SQL файл с батч-вставкой (для оптимизации больших объемов)
    """
    sql_content = []
    
    sql_content.append("-- ============================================")
    sql_content.append("-- ИМПОРТ МКБ-10 ИЗ CSV ФАЙЛА (БАТЧ-ВСТАВКА)")
    sql_content.append(f"-- Сгенерировано: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    sql_content.append(f"-- Количество записей: {len(icd10_codes)}")
    sql_content.append(f"-- Размер батча: {batch_size}")
    sql_content.append("-- ============================================")
    sql_content.append("")
    sql_content.append("-- Очищаем существующие данные (опционально)")
    sql_content.append("-- UPDATE \"ICD10Codes\" SET \"IsDeleted\" = true, \"DeletedAt\" = NOW() WHERE \"IsDeleted\" = false;")
    sql_content.append("")
    sql_content.append("-- Или удаляем все:")
    sql_content.append("-- TRUNCATE TABLE \"ICD10Codes\";")
    sql_content.append("")
    
    # Генерируем батчи
    for batch_idx in range(0, len(icd10_codes), batch_size):
        batch = icd10_codes[batch_idx:batch_idx + batch_size]
        
        sql_content.append(f"-- Батч {batch_idx // batch_size + 1} (записи {batch_idx + 1}-{min(batch_idx + batch_size, len(icd10_codes))})")
        sql_content.append("INSERT INTO \"ICD10Codes\" (\"Id\", \"Code\", \"Description\", \"CreatedAt\", \"IsDeleted\") VALUES")
        
        values = []
        for idx, item in enumerate(batch):
            comma = ',' if idx < len(batch) - 1 else ';'
            values.append(f"    (gen_random_uuid(), '{item['code']}', '{item['description']}', NOW(), false){comma}")
        
        sql_content.extend(values)
        sql_content.append("")
    
    sql_content.append("-- Статистика")
    sql_content.append(f"SELECT COUNT(*) AS total_codes FROM \"ICD10Codes\" WHERE \"IsDeleted\" = false;")
    sql_content.append("")
    
    # Записываем в файл
    with open(sql_file_path, 'w', encoding='utf-8') as f:
        f.write('\n'.join(sql_content))


if __name__ == '__main__':
    if len(sys.argv) < 2:
        print("Использование: python import_icd10_csv.py <путь_к_csv_файлу> [путь_к_sql_файлу]")
        print("Пример: python import_icd10_csv.py mkb10.csv ImportICD10.sql")
        sys.exit(1)
    
    csv_file = sys.argv[1]
    sql_file = sys.argv[2] if len(sys.argv) > 2 else 'ImportICD10.sql'
    
    # Проверяем существование CSV файла
    if not os.path.exists(csv_file):
        print(f"❌ Ошибка: Файл не найден: {csv_file}")
        sys.exit(1)
    
    # Парсим CSV
    icd10_codes = parse_csv_to_sql(csv_file, sql_file)
    
    # Также создаем версию с батч-вставкой
    batch_sql_file = sql_file.replace('.sql', '_batch.sql')
    generate_batch_insert_sql(icd10_codes, batch_sql_file, batch_size=500)
    print(f"SQL скрипт с батч-вставкой создан: {batch_sql_file}")
    
    print("\nИмпорт завершен успешно!")
    print(f"Статистика:")
    print(f"   - Всего записей: {len(icd10_codes)}")
    print(f"   - Первая запись: {icd10_codes[0]['code']} - {icd10_codes[0]['description'][:50]}...")
    print(f"   - Последняя запись: {icd10_codes[-1]['code']} - {icd10_codes[-1]['description'][:50]}...")

