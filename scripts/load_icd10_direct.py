#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Прямой импорт МКБ-10 через SQL файл в PostgreSQL
"""

import subprocess
import sys
import os

def load_sql_file(sql_file, docker_container='rehabcenter-db', db_name='rehabcenter', db_user='postgres'):
    """
    Загружает SQL файл в PostgreSQL через docker exec
    """
    print(f"Загрузка SQL файла: {sql_file}")
    print(f"Контейнер: {docker_container}")
    print(f"База данных: {db_name}")
    
    if not os.path.exists(sql_file):
        print(f"Ошибка: Файл не найден: {sql_file}")
        sys.exit(1)
    
    try:
        # Читаем SQL файл
        with open(sql_file, 'r', encoding='utf-8') as f:
            sql_content = f.read()
        
        print("Выполнение SQL команды...")
        
        # Выполняем SQL через docker exec
        result = subprocess.run(
            ['docker', 'exec', '-i', docker_container,
             'psql', '-U', db_user, '-d', db_name],
            input=sql_content,
            capture_output=True,
            text=True,
            check=False
        )
        
        if result.returncode == 0:
            print("SQL выполнен успешно!")
            print(result.stdout)
        else:
            print(f"Ошибка выполнения SQL:")
            print(result.stderr)
            sys.exit(1)
        
        # Получаем статистику
        print("\nПолучение статистики...")
        stats_result = subprocess.run(
            ['docker', 'exec', docker_container,
             'psql', '-U', db_user, '-d', db_name, '-t', '-c',
             'SELECT COUNT(*) FROM "ICD10Codes" WHERE "IsDeleted" = false;'],
            capture_output=True,
            text=True,
            check=False
        )
        
        if stats_result.returncode == 0:
            count = stats_result.stdout.strip()
            print(f"Всего активных кодов МКБ-10 в базе: {count}")
        
    except Exception as e:
        print(f"Ошибка: {e}")
        sys.exit(1)


if __name__ == '__main__':
    if len(sys.argv) < 2:
        print("Использование: python load_icd10_direct.py <путь_к_sql_файлу> [docker_container]")
        print("Пример: python load_icd10_direct.py temp_import_batch.sql rehabcenter-db")
        sys.exit(1)
    
    sql_file = sys.argv[1]
    docker_container = sys.argv[2] if len(sys.argv) > 2 else 'rehabcenter-db'
    
    load_sql_file(sql_file, docker_container)

