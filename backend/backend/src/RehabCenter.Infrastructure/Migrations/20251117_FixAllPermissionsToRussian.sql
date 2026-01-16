-- Исправление всех разрешений на русский язык
-- Дата: 2025-11-17

-- Обновление разрешений для пациентов (старый формат с английскими именами)
UPDATE "Permissions" 
SET "DisplayName" = 'Просмотр пациентов', 
    "Description" = 'Просмотр списка и информации о пациентах' 
WHERE "Name" = 'ViewPatients' OR "Name" = 'patients.view';

UPDATE "Permissions" 
SET "DisplayName" = 'Создание пациентов', 
    "Description" = 'Создание новых записей пациентов' 
WHERE "Name" = 'CreatePatient' OR "Name" = 'patients.create';

UPDATE "Permissions" 
SET "DisplayName" = 'Редактирование пациентов', 
    "Description" = 'Редактирование информации о пациентах' 
WHERE "Name" = 'EditPatient' OR "Name" = 'patients.edit';

UPDATE "Permissions" 
SET "DisplayName" = 'Удаление пациентов', 
    "Description" = 'Удаление записей пациентов' 
WHERE "Name" = 'DeletePatient' OR "Name" = 'patients.delete';

-- Обновление разрешений для персонала
UPDATE "Permissions" 
SET "DisplayName" = 'Просмотр персонала', 
    "Description" = 'Просмотр списка сотрудников' 
WHERE "Name" = 'ViewStaff' OR "Name" = 'staff.view';

UPDATE "Permissions" 
SET "DisplayName" = 'Управление персоналом', 
    "Description" = 'Полное управление персоналом' 
WHERE "Name" = 'ManageStaff' OR "Name" = 'staff.create' OR "Name" = 'staff.edit' OR "Name" = 'staff.delete';

-- Обновление разрешений для назначений
UPDATE "Permissions" 
SET "DisplayName" = 'Просмотр назначений', 
    "Description" = 'Просмотр списка назначений' 
WHERE "Name" = 'ViewAppointments' OR "Name" = 'appointments.view';

UPDATE "Permissions" 
SET "DisplayName" = 'Управление назначениями', 
    "Description" = 'Создание и редактирование назначений' 
WHERE "Name" = 'ManageAppointments' OR "Name" = 'appointments.create' OR "Name" = 'appointments.edit' OR "Name" = 'appointments.delete';

-- Обновление разрешений для отчетов
UPDATE "Permissions" 
SET "DisplayName" = 'Просмотр отчетов', 
    "Description" = 'Просмотр различных отчетов системы' 
WHERE "Name" = 'ViewReports' OR "Name" = 'reports.view';

UPDATE "Permissions" 
SET "DisplayName" = 'Экспорт отчетов', 
    "Description" = 'Экспорт отчетов в различные форматы' 
WHERE "Name" = 'reports.export';

-- Обновление разрешений для системы
UPDATE "Permissions" 
SET "DisplayName" = 'Управление системой', 
    "Description" = 'Полное управление системой' 
WHERE "Name" = 'ManageSystem';

UPDATE "Permissions" 
SET "DisplayName" = 'Управление ролями', 
    "Description" = 'Управление ролями и разрешениями' 
WHERE "Name" = 'ManageRoles' OR "Name" = 'admin.roles';

-- Обновление разрешений для администрирования
UPDATE "Permissions" 
SET "DisplayName" = 'Управление пользователями', 
    "Description" = 'Полное управление пользователями системы' 
WHERE "Name" = 'admin.users';

UPDATE "Permissions" 
SET "DisplayName" = 'Настройки системы', 
    "Description" = 'Изменение системных настроек' 
WHERE "Name" = 'admin.settings';

-- Обновление разрешений для пациентов (детальные)
UPDATE "Permissions" 
SET "DisplayName" = 'Управление диагнозами', 
    "Description" = 'Добавление и редактирование диагнозов' 
WHERE "Name" = 'patients.diagnoses';

UPDATE "Permissions" 
SET "DisplayName" = 'Управление курсами реабилитации', 
    "Description" = 'Создание и управление курсами реабилитации' 
WHERE "Name" = 'patients.courses';

-- Обновление разрешений для стационара
UPDATE "Permissions" 
SET "DisplayName" = 'Просмотр коек', 
    "Description" = 'Просмотр информации о койках' 
WHERE "Name" = 'beds.view';

UPDATE "Permissions" 
SET "DisplayName" = 'Размещение пациентов', 
    "Description" = 'Размещение пациентов в стационаре' 
WHERE "Name" = 'beds.admit';

UPDATE "Permissions" 
SET "DisplayName" = 'Выписка пациентов', 
    "Description" = 'Выписка пациентов из стационара' 
WHERE "Name" = 'beds.discharge';

UPDATE "Permissions" 
SET "DisplayName" = 'Управление коечным фондом', 
    "Description" = 'Полное управление коечным фондом' 
WHERE "Name" = 'beds.manage';

-- Обновление разрешений для персонала (детальные)
UPDATE "Permissions" 
SET "DisplayName" = 'Создание сотрудников', 
    "Description" = 'Добавление новых сотрудников' 
WHERE "Name" = 'staff.create';

UPDATE "Permissions" 
SET "DisplayName" = 'Редактирование персонала', 
    "Description" = 'Редактирование информации о сотрудниках' 
WHERE "Name" = 'staff.edit';

UPDATE "Permissions" 
SET "DisplayName" = 'Удаление персонала', 
    "Description" = 'Удаление записей сотрудников' 
WHERE "Name" = 'staff.delete';

-- Обновление разрешений для назначений (детальные)
UPDATE "Permissions" 
SET "DisplayName" = 'Создание назначений', 
    "Description" = 'Создание новых назначений' 
WHERE "Name" = 'appointments.create';

UPDATE "Permissions" 
SET "DisplayName" = 'Редактирование назначений', 
    "Description" = 'Редактирование назначений' 
WHERE "Name" = 'appointments.edit';

UPDATE "Permissions" 
SET "DisplayName" = 'Удаление назначений', 
    "Description" = 'Удаление назначений' 
WHERE "Name" = 'appointments.delete';

-- Убеждаемся, что все DisplayName заполнены (если остались пустые, копируем из Name)
UPDATE "Permissions" 
SET "DisplayName" = "Name" 
WHERE "DisplayName" IS NULL OR "DisplayName" = '';

