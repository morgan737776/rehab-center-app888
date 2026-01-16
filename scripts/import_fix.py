#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Исправляет SQL файл для правильного импорта с обработкой конфликтов
"""

import re
import sys

def fix_sql_file(input_file, output_file):
    """
    Исправляет SQL файл, заменяя ON CONFLICT DO NOTHING на правильную обработку конфликтов
    """
    print(f"Чтение файла: {input_file}")
    
    with open(input_file, 'r', encoding='utf-8') as f:
        content = f.read()
    
    # Заменяем ON CONFLICT DO NOTHING на ON CONFLICT с правильной обработкой
    # Используем подход: INSERT ... ON CONFLICT (Code) DO UPDATE
    # Но сначала нужно проверить, есть ли уникальный индекс на Code
    
    # Заменяем все вхождения
    # Вариант 1: Если есть уникальный индекс на Code
    fixed_content = re.sub(
        r'ON CONFLICT DO NOTHING;',
        """ON CONFLICT ("Code") DO UPDATE SET
    "Description" = EXCLUDED."Description",
    "UpdatedAt" = NOW(),
    "IsDeleted" = false,
    "DeletedAt" = NULL
WHERE "ICD10Codes"."IsDeleted" = true OR "ICD10Codes"."Description" != EXCLUDED."Description";""",
        content
    )
    
    print(f"Запись исправленного файла: {output_file}")
    
    with open(output_file, 'w', encoding='utf-8') as f:
        f.write(fixed_content)
    
    print("Файл исправлен!")
    print("\nПримечание: Этот SQL использует ON CONFLICT с условием на Code.")
    print("Если в таблице нет уникального индекса на Code, может потребоваться другая обработка.")


if __name__ == '__main__':
    if len(sys.argv) < 2:
        print("Использование: python import_fix.py <input_sql_file> [output_sql_file]")
        print("Пример: python import_fix.py temp_import_batch.sql temp_import_batch_fixed.sql")
        sys.exit(1)
    
    input_file = sys.argv[1]
    output_file = sys.argv[2] if len(sys.argv) > 2 else input_file.replace('.sql', '_fixed.sql')
    
    fix_sql_file(input_file, output_file)

