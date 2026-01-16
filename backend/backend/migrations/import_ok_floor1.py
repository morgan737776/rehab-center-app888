#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Скрипт для импорта данных из CSV файла "1 этаж ОК.csv" в базу данных
Создает CallRecords и CommitteeAppointments для отборочной комиссии на 1 этаже
"""

import csv
import sys
import psycopg2
from datetime import datetime
import uuid
import re

# Параметры подключения к БД
DB_CONFIG = {
    'host': 'localhost',
    'port': 5432,
    'database': 'rehabcenter',
    'user': 'postgres',
    'password': 'postgres'
}

def parse_date(date_str):
    """Парсинг даты в формате DD.MM.YY"""
    if not date_str or date_str.strip() == '':
        return None
    try:
        # 09.01.25 -> 2025-01-09
        parts = date_str.strip().split('.')
        if len(parts) == 3:
            day, month, year = parts
            year_int = int(year)
            if year_int < 50:
                year_int += 2000
            else:
                year_int += 1900
            return datetime(year_int, int(month), int(day)).date()
    except:
        pass
    return None

def parse_time(time_str):
    """Парсинг времени"""
    if not time_str or time_str.strip() == '' or time_str.strip().lower() == 'заочно':
        return None
    try:
        # 12:20:00 или 12:20
        parts = time_str.strip().split(':')
        if len(parts) >= 2:
            hour = int(parts[0])
            minute = int(parts[1])
            return datetime(1900, 1, 1, hour, minute, 0).time()
    except:
        pass
    return None

def parse_date_of_birth(dob_str):
    """Парсинг даты рождения DD.MM.YYYY"""
    if not dob_str or dob_str.strip() == '':
        return None
    try:
        parts = dob_str.strip().split('.')
        if len(parts) == 3:
            day, month, year = parts
            return datetime(int(year), int(month), int(day)).date()
    except:
        pass
    return None

def parse_name(full_name):
    """Парсинг ФИО"""
    if not full_name or full_name.strip() == '':
        return None, None, None
    
    parts = full_name.strip().split()
    if len(parts) == 0:
        return None, None, None
    elif len(parts) == 1:
        return parts[0], '', None
    elif len(parts) == 2:
        return parts[1], parts[0], None
    else:
        return parts[1], parts[0], parts[2] if len(parts) > 2 else None

def normalize_phone(phone_str):
    """Нормализация номера телефона"""
    if not phone_str:
        return None
    # Убираем все нецифровые символы кроме + в начале
    phone = re.sub(r'[^\d+]', '', phone_str.strip())
    # Если начинается с 8, заменяем на +7
    if phone.startswith('8') and len(phone) == 11:
        phone = '+7' + phone[1:]
    return phone if phone else None

def determine_gender(first_name):
    """Определение пола по имени"""
    if not first_name:
        return 0  # Male by default
    
    first_name_lower = first_name.lower()
    # Окончания женских имен
    female_endings = ['а', 'я', 'ь']
    if any(first_name_lower.endswith(ending) for ending in female_endings):
        return 1  # Female
    return 0  # Male

def main():
    csv_file = '1 этаж ОК.csv'
    
    # Подключение к БД
    try:
        conn = psycopg2.connect(**DB_CONFIG)
        cur = conn.cursor()
        
        # Получаем первого активного сотрудника
        cur.execute('SELECT "Id" FROM "Staff" WHERE "IsActive" = true LIMIT 1')
        staff_result = cur.fetchone()
        if not staff_result:
            print("Ошибка: Не найден активный сотрудник")
            return
        staff_id = staff_result[0]
        
        print(f"Используется оператор: {staff_id}")
        
        # Читаем CSV
        current_date = None
        imported_count = 0
        skipped_count = 0
        error_count = 0
        
        with open(csv_file, 'r', encoding='utf-8') as f:
            reader = csv.reader(f, delimiter=';')
            header = next(reader)  # Пропускаем заголовок
            
            for row_idx, row in enumerate(reader, start=2):
                try:
                    # Пропускаем пустые строки
                    if len(row) < 5 or not any(row[:5]):
                        continue
                    
                    # Извлекаем данные (индексы: 1-дата, 2-время, 3-ФИО, 4-Дата рождения, 5-Инвалидность, 6-Телефон, 7-Адрес, 8-Комментарий, 9-Примечание, 10-Ответственный)
                    record_date_str = row[1].strip() if len(row) > 1 else ''
                    record_time_str = row[2].strip() if len(row) > 2 else ''
                    full_name = row[3].strip() if len(row) > 3 else ''
                    dob_str = row[4].strip() if len(row) > 4 else ''
                    disability = row[5].strip() if len(row) > 5 else ''
                    phone = row[6].strip() if len(row) > 6 else ''
                    address = row[7].strip() if len(row) > 7 else ''
                    comment = row[8].strip() if len(row) > 8 else ''
                    notes = row[9].strip() if len(row) > 9 else ''
                    responsible = row[10].strip() if len(row) > 10 else ''
                    
                    # Пропускаем если нет ФИО
                    if not full_name:
                        skipped_count += 1
                        continue
                    
                    # Обновляем текущую дату если указана
                    if record_date_str:
                        parsed_date = parse_date(record_date_str)
                        if parsed_date:
                            current_date = parsed_date
                    
                    if not current_date:
                        skipped_count += 1
                        continue
                    
                    # Парсим время (может быть "заочно")
                    parsed_time = parse_time(record_time_str)
                    if not parsed_time:
                        # Если "заочно", пропускаем создание записи на комиссию, но создаем CallRecord
                        parsed_time = datetime(1900, 1, 1, 12, 0, 0).time()
                    
                    # Парсим ФИО
                    first_name, last_name, middle_name = parse_name(full_name)
                    if not first_name or not last_name:
                        skipped_count += 1
                        continue
                    
                    # Парсим дату рождения
                    date_of_birth = parse_date_of_birth(dob_str)
                    
                    # Определяем гендер
                    gender = determine_gender(first_name)
                    
                    # Нормализуем телефон
                    phone_normalized = normalize_phone(phone)
                    
                    # Комбинируем дату и время
                    scheduled_datetime = datetime.combine(current_date, parsed_time)
                    
                    # Генерируем CallNumber
                    call_number_prefix = f'CALL-{current_date.strftime("%Y%m%d")}'
                    cur.execute('''
                        SELECT MAX("CallNumber") 
                        FROM "CallRecords" 
                        WHERE "CallNumber" LIKE %s
                    ''', (f'{call_number_prefix}-%',))
                    max_call = cur.fetchone()[0]
                    if max_call:
                        try:
                            last_num = int(max_call.split('-')[-1])
                            call_number = f'{call_number_prefix}-{last_num + 1:04d}'
                        except:
                            call_number = f'{call_number_prefix}-{imported_count + 1:04d}'
                    else:
                        call_number = f'{call_number_prefix}-{imported_count + 1:04d}'
                    
                    # Создаем CallRecord
                    call_record_id = uuid.uuid4()
                    cur.execute('''
                        INSERT INTO "CallRecords" (
                            "Id", "CallNumber", "FirstName", "LastName", "MiddleName",
                            "DateOfBirth", "Gender", "Phone", "Address",
                            "Status", "OperatorId", "Notes", "DisabilityInfo", "DiseaseInfo",
                            "CallDateTime", "CreatedAt", "IsDeleted"
                        ) VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s)
                    ''', (
                        call_record_id,
                        call_number,
                        first_name,
                        last_name,
                        middle_name,
                        date_of_birth,
                        gender,
                        phone_normalized,
                        address if address else None,
                        1,  # ScreeningAssigned
                        staff_id,
                        (comment + (' | ' + notes if notes else '')).strip() if (comment or notes) else None,
                        f'Группа инвалидности: {disability}' if disability and disability.lower() != 'нет' else None,
                        notes if notes else None,
                        scheduled_datetime,
                        datetime.utcnow(),
                        False
                    ))
                    
                    # Создаем CommitteeAppointment (только если время не "заочно")
                    if record_time_str.strip().lower() != 'заочно':
                        appointment_id = uuid.uuid4()
                        cur.execute('''
                            INSERT INTO "CommitteeAppointments" (
                                "Id", "CommitteeType", "Floor", "ScheduledDateTime",
                                "Status", "CallRecordId", "CreatedAt", "IsDeleted"
                            ) VALUES (%s, %s, %s, %s, %s, %s, %s, %s)
                        ''', (
                            appointment_id,
                            0,  # Screening
                            1,  # Floor1
                            scheduled_datetime,
                            0,  # Scheduled
                            call_record_id,
                            datetime.utcnow(),
                            False
                        ))
                    
                    imported_count += 1
                    if imported_count % 50 == 0:
                        print(f"Импортировано записей: {imported_count}")
                        conn.commit()
                
                except Exception as e:
                    error_count += 1
                    print(f"Ошибка в строке {row_idx}: {e}")
                    if error_count > 10:
                        print("Слишком много ошибок, прерываем импорт")
                        break
        
        conn.commit()
        print(f"\nИмпорт завершен:")
        print(f"  Импортировано: {imported_count}")
        print(f"  Пропущено: {skipped_count}")
        print(f"  Ошибок: {error_count}")
        
        cur.close()
        conn.close()
        
    except Exception as e:
        print(f"Критическая ошибка: {e}")
        import traceback
        traceback.print_exc()

if __name__ == '__main__':
    main()





