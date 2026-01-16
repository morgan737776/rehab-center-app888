#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Скрипт для импорта справочника МКБ-10 из CSV файла через API
"""

import csv
import sys
import os
import requests
import json

def parse_csv_and_import(csv_file_path, api_url, auth_token=None):
    """
    Парсит CSV файл и импортирует через API
    
    Args:
        csv_file_path: Путь к CSV файлу
        api_url: URL API (например, http://localhost:5000/api/dictionaries/icd10/import-csv)
        auth_token: JWT токен для авторизации (опционально)
    """
    print(f"Начинаем парсинг CSV файла: {csv_file_path}")
    
    try:
        # Открываем CSV файл
        with open(csv_file_path, 'r', encoding='utf-8') as f:
            # Парсим CSV
            reader = csv.reader(f, delimiter=';')
            
            # Пропускаем первые 4 строки (заголовки)
            for i in range(4):
                try:
                    next(reader)
                except StopIteration:
                    break
            
            # Отправляем файл через API
            files = {'file': (os.path.basename(csv_file_path), f, 'text/csv')}
            headers = {}
            if auth_token:
                headers['Authorization'] = f'Bearer {auth_token}'
            
            print(f"Отправка файла в API: {api_url}")
            response = requests.post(api_url, files=files, headers=headers, timeout=300)
            
            if response.status_code == 200:
                result = response.json()
                print(f"Успешно импортировано!")
                print(f"  Импортировано: {result.get('imported', 0)}")
                print(f"  Обновлено: {result.get('updated', 0)}")
                print(f"  Пропущено: {result.get('skipped', 0)}")
                print(f"  Всего: {result.get('total', 0)}")
                if result.get('errors'):
                    print(f"  Ошибки: {len(result.get('errors', []))}")
                    for error in result.get('errors', [])[:10]:
                        print(f"    - {error}")
            else:
                print(f"Ошибка импорта: {response.status_code}")
                print(f"  Ответ: {response.text}")
                sys.exit(1)
        
        print("\nИмпорт завершен успешно!")
        
    except FileNotFoundError:
        print(f"Ошибка: Файл не найден: {csv_file_path}")
        sys.exit(1)
    except Exception as e:
        print(f"Ошибка при импорте: {e}")
        sys.exit(1)


if __name__ == '__main__':
    if len(sys.argv) < 2:
        print("Использование: python import_icd10_via_api.py <путь_к_csv_файлу> [api_url] [auth_token]")
        print("Пример: python import_icd10_via_api.py mkb10.csv http://localhost:5000/api/dictionaries/icd10/import-csv")
        sys.exit(1)
    
    csv_file = sys.argv[1]
    api_url = sys.argv[2] if len(sys.argv) > 2 else 'http://localhost:5000/api/dictionaries/icd10/import-csv'
    auth_token = sys.argv[3] if len(sys.argv) > 3 else None
    
    # Проверяем существование CSV файла
    if not os.path.exists(csv_file):
        print(f"Ошибка: Файл не найден: {csv_file}")
        sys.exit(1)
    
    # Импортируем через API
    parse_csv_and_import(csv_file, api_url, auth_token)

