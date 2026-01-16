#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Простой скрипт для импорта МКБ-10 из CSV в PostgreSQL через прямой SQL
"""

import csv
import subprocess
import sys
import os
from datetime import datetime

def generate_insert_statements(csv_file_path):
    """
    Генерирует SQL INSERT команды для импорта
    """
    print(f"Парсинг CSV файла: {csv_file_path}")
    
    inserts = []
    skipped = 0
    total = 0
    
    with open(csv_file_path, 'r', encoding='utf-8') as f:
        reader = csv.reader(f, delimiter=';')
        
        # Пропускаем первые 4 строки
        for i in range(4):
            try:
                next(reader)
            except StopIteration:
                break
        
        # Читаем данные
        batch_size = 500
        batch = []
        
        for row in reader:
            total += 1
            
            if len(row) < 2 or not row[0] or not row[0].strip():
                skipped += 1
                continue
            
            code = row[0].strip()
            description = row[1].strip() if len(row) > 1 and row[1] else code
            
            # Пропускаем заголовки
            if (code.startswith('Международная') or 
                code.startswith('Сайт:') or 
                code.startswith('Код диагноза') or
                not code):
                skipped += 1
                continue
            
            # Валидация
            if len(code) > 20:
                skipped += 1
                continue
            
            # Экранируем одинарные кавычки
            description = description.replace("'", "''")
            
            batch.append(f"(gen_random_uuid(), '{code}', '{description}', NOW(), false)")
            
            # Сохраняем батч
            if len(batch) >= batch_size:
                inserts.append(f"INSERT INTO \"ICD10Codes\" (\"Id\", \"Code\", \"Description\", \"CreatedAt\", \"IsDeleted\") VALUES\n    {',\n    '.join(batch)}\nON CONFLICT DO NOTHING;")
                batch = []
        
        # Последний батч
        if batch:
            inserts.append(f"INSERT INTO \"ICD10Codes\" (\"Id\", \"Code\", \"Description\", \"CreatedAt\", \"IsDeleted\") VALUES\n    {',\n    '.join(batch)}\nON CONFLICT DO NOTHING;")
    
    print(f"Обработано строк: {total}")
    print(f"Валидных записей: {total - skipped}")
    print(f"Пропущено: {skipped}")
    print(f"Батчей: {len(inserts)}")
    
    return inserts


def import_to_database(sql_statements, docker_container='rehabcenter-db'):
    """
    Выполняет SQL команды в PostgreSQL через docker exec
    """
    print(f"\nИмпорт в базу данных (контейнер: {docker_container})...")
    
    total_imported = 0
    
    for idx, sql in enumerate(sql_statements):
        print(f"Выполнение батча {idx + 1}/{len(sql_statements)}...", end=' ')
        
        # Подготавливаем SQL с проверкой существования
        full_sql = f"""
DO $$
DECLARE
    inserted_count INTEGER;
BEGIN
    {sql}
    GET DIAGNOSTICS inserted_count = ROW_COUNT;
    RAISE NOTICE 'Импортировано строк: %', inserted_count;
END $$;
"""
        
        try:
            result = subprocess.run(
                ['docker', 'exec', '-i', docker_container, 
                 'psql', '-U', 'postgres', '-d', 'rehabcenter'],
                input=full_sql.encode('utf-8'),
                capture_output=True,
                text=True,
                check=False
            )
            
            if result.returncode == 0:
                # Извлекаем количество вставленных строк из вывода
                output = result.stdout
                if 'Импортировано строк:' in output:
                    imported = output.split('Импортировано строк:')[1].split('\n')[0].strip()
                    print(f"OK (вставлено строк из вывода)")
                else:
                    print("OK")
            else:
                print(f"Ошибка: {result.stderr[:200]}")
        except Exception as e:
            print(f"Исключение: {e}")
    
    # Получаем итоговую статистику
    print("\nПолучение статистики...")
    result = subprocess.run(
        ['docker', 'exec', docker_container,
         'psql', '-U', 'postgres', '-d', 'rehabcenter', '-t', '-c',
         'SELECT COUNT(*) FROM "ICD10Codes" WHERE "IsDeleted" = false;'],
        capture_output=True,
        text=True,
        check=False
    )
    
    if result.returncode == 0:
        count = result.stdout.strip()
        print(f"Всего активных кодов МКБ-10 в базе: {count}")
    
    print("\nИмпорт завершен!")


if __name__ == '__main__':
    if len(sys.argv) < 2:
        print("Использование: python import_icd10_simple.py <путь_к_csv_файлу> [docker_container]")
        print("Пример: python import_icd10_simple.py mkb10.csv rehabcenter-db")
        sys.exit(1)
    
    csv_file = sys.argv[1]
    docker_container = sys.argv[2] if len(sys.argv) > 2 else 'rehabcenter-db'
    
    if not os.path.exists(csv_file):
        print(f"Ошибка: Файл не найден: {csv_file}")
        sys.exit(1)
    
    # Генерируем SQL команды
    sql_statements = generate_insert_statements(csv_file)
    
    if not sql_statements:
        print("Нет данных для импорта!")
        sys.exit(1)
    
    # Импортируем в базу данных
    import_to_database(sql_statements, docker_container)

