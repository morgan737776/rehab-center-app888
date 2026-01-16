#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Финальный скрипт для импорта МКБ-10 из CSV в PostgreSQL
"""

import csv
import subprocess
import sys
import os

def import_to_database(csv_file_path, docker_container='rehabcenter-db', batch_size=500):
    """
    Импортирует данные из CSV в PostgreSQL
    """
    print(f"Импорт МКБ-10 из CSV: {csv_file_path}")
    print(f"Контейнер: {docker_container}")
    print(f"Размер батча: {batch_size}")
    
    if not os.path.exists(csv_file_path):
        print(f"Ошибка: Файл не найден: {csv_file_path}")
        sys.exit(1)
    
    total_imported = 0
    total_updated = 0
    total_skipped = 0
    
    with open(csv_file_path, 'r', encoding='utf-8') as f:
        reader = csv.reader(f, delimiter=';')
        
        # Пропускаем первые 4 строки
        for i in range(4):
            try:
                next(reader)
            except StopIteration:
                break
        
        batch = []
        batch_num = 0
        
        for row_num, row in enumerate(reader, start=5):
            if len(row) < 2 or not row[0] or not row[0].strip():
                total_skipped += 1
                continue
            
            code = row[0].strip()
            description = row[1].strip() if len(row) > 1 and row[1] else code
            
            # Пропускаем заголовки
            if (code.startswith('Международная') or 
                code.startswith('Сайт:') or 
                code.startswith('Код диагноза') or
                not code or len(code) > 20):
                total_skipped += 1
                continue
            
            # Экранируем одинарные кавычки для SQL
            code_sql = code.replace("'", "''")
            description_sql = description.replace("'", "''")
            
            # Используем INSERT с NOT EXISTS вместо ON CONFLICT
            sql = f"""INSERT INTO "ICD10Codes" ("Id", "Code", "Description", "CreatedAt", "IsDeleted")
SELECT gen_random_uuid(), '{code_sql}', '{description_sql}', NOW(), false
WHERE NOT EXISTS (
    SELECT 1 FROM "ICD10Codes" 
    WHERE "Code" = '{code_sql}' AND "IsDeleted" = false
);"""
            
            batch.append(sql)
            
            # Выполняем батч
            if len(batch) >= batch_size:
                batch_num += 1
                print(f"Обработка батча {batch_num} ({len(batch)} записей)...", end=' ')
                
                sql_batch = '\n'.join(batch)
                result = subprocess.run(
                    ['docker', 'exec', '-i', docker_container,
                     'psql', '-U', 'postgres', '-d', 'rehabcenter'],
                    input=sql_batch,
                    capture_output=True,
                    text=True,
                    check=False,
                    encoding='utf-8'
                )
                
                if result.returncode == 0:
                    # Подсчитываем количество вставленных строк (INSERT возвращает количество)
                    # В PostgreSQL можно использовать GET DIAGNOSTICS, но проще посчитать отдельно
                    print(f"OK")
                    total_imported += len(batch)
                else:
                    print(f"Ошибка: {result.stderr[:200]}")
                    # Пробуем вставлять по одной
                    for sql_item in batch:
                        single_result = subprocess.run(
                            ['docker', 'exec', '-i', docker_container,
                             'psql', '-U', 'postgres', '-d', 'rehabcenter'],
                            input=sql_item,
                            capture_output=True,
                            text=True,
                            check=False,
                            encoding='utf-8'
                        )
                        if single_result.returncode == 0:
                            total_imported += 1
                        else:
                            total_skipped += 1
                
                batch = []
        
        # Последний батч
        if batch:
            batch_num += 1
            print(f"Обработка батча {batch_num} ({len(batch)} записей)...", end=' ')
            
            sql_batch = '\n'.join(batch)
            result = subprocess.run(
                ['docker', 'exec', '-i', docker_container,
                 'psql', '-U', 'postgres', '-d', 'rehabcenter'],
                input=sql_batch,
                capture_output=True,
                text=True,
                check=False,
                encoding='utf-8'
            )
            
            if result.returncode == 0:
                print(f"OK")
                total_imported += len(batch)
            else:
                print(f"Ошибка: {result.stderr[:200]}")
    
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
        print(f"\nИмпорт завершен!")
        print(f"Обработано батчей: {batch_num}")
        print(f"Всего активных кодов МКБ-10 в базе: {count}")
        print(f"Пропущено строк: {total_skipped}")
    else:
        print(f"\nИмпорт завершен!")
        print(f"Обработано батчей: {batch_num}")
        print(f"Пропущено строк: {total_skipped}")


if __name__ == '__main__':
    if len(sys.argv) < 2:
        print("Использование: python import_icd10_final.py <путь_к_csv_файлу> [docker_container] [batch_size]")
        print("Пример: python import_icd10_final.py mkb10.csv rehabcenter-db 500")
        sys.exit(1)
    
    csv_file = sys.argv[1]
    docker_container = sys.argv[2] if len(sys.argv) > 2 else 'rehabcenter-db'
    batch_size = int(sys.argv[3]) if len(sys.argv) > 3 else 500
    
    import_to_database(csv_file, docker_container, batch_size)

