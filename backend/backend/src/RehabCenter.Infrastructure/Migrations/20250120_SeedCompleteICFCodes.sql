-- Миграция: Полный список МКФ кодов (Международная классификация функционирования)
-- Дата: 2025-01-20
-- Источник: ВОЗ, МКФ-2001, адаптировано для РФ
-- Добавляет полный перечень категорий МКФ

-- ============================================
-- РАЗДЕЛ 1: ФУНКЦИИ ОРГАНИЗМА (b)
-- ============================================

-- b1: Психические функции
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b110', 'Функции сознания', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b114', 'Функции ориентации', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b117', 'Интеллектуальные функции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b122', 'Глобальные психосоциальные функции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b126', 'Темперамент и личностные функции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b130', 'Функции энергетики и побуждений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b134', 'Функции сна', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b139', 'Психические функции, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- b2: Сенсорные функции и боль
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b210', 'Функции зрения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b215', 'Функции структур, прилегающих к глазу', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b220', 'Функции ощущений, связанных с глазом', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b230', 'Функции слуха', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b235', 'Функции вестибулярного аппарата', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b240', 'Функции ощущений, связанных со слухом и вестибулярной функцией', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b250', 'Функция вкуса', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b255', 'Функция обоняния', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b260', 'Проприоцептивная функция', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b265', 'Функция осязания', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b270', 'Сенсорные функции, связанные с температурой и другими раздражителями', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b280', 'Ощущение боли', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b289', 'Сенсорные функции и боль, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- b3: Функции голоса и речи
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b310', 'Функции голоса', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b320', 'Функции артикуляции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b330', 'Функции беглости и ритма речи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b340', 'Альтернативные голосовые функции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b399', 'Функции голоса и речи, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- b4: Функции сердечно-сосудистой, гематологической, иммунологической и дыхательной систем
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b410', 'Функции сердца', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b415', 'Функции кровеносных сосудов', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b420', 'Функции крови', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b429', 'Функции сердечно-сосудистой и дыхательной систем, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b430', 'Функции иммунной системы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b435', 'Функции эндокринных желез', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b440', 'Функции дыхания', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b445', 'Функции дыхательных мышц', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b449', 'Функции сердечно-сосудистой, гематологической, иммунологической и дыхательной систем, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- b5: Функции пищеварительной, метаболической и эндокринной систем
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b510', 'Функции приема пищи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b515', 'Функции пищеварения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b520', 'Функции дефекации', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b525', 'Функции мочеиспускания', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b530', 'Функции поддержания массы тела', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b535', 'Функции ощущений, связанных с пищеварительной системой', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b540', 'Общие метаболические функции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b545', 'Функции водного, минерального и электролитного баланса', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b550', 'Функции терморегуляции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b555', 'Функции эндокринных желез', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b559', 'Функции пищеварительной, метаболической и эндокринной систем, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- b6: Урогенитальные и репродуктивные функции
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b610', 'Функции мочеиспускания', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b620', 'Функции мочевыделения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b630', 'Ощущения, связанные с функциями мочевыделения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b640', 'Сексуальные функции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b650', 'Менструальные функции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b660', 'Функции воспроизведения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b669', 'Урогенитальные и репродуктивные функции, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- b7: Нейромышечные, скелетные и связанные с движением функции
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b710', 'Функции подвижности суставов', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b715', 'Функции стабильности суставов', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b720', 'Функции подвижности костей', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b730', 'Функции мышечной силы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b735', 'Функции мышечного тонуса', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b740', 'Функции мышечной выносливости', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b750', 'Функции моторных рефлексов', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b755', 'Функции непроизвольных двигательных реакций', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b760', 'Функции произвольного контроля движений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b765', 'Функции непроизвольных движений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b770', 'Функции походки', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b780', 'Ощущения, связанные с мышцами и двигательными функциями', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b789', 'Нейромышечные, скелетные и связанные с движением функции, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- b8: Функции кожи и связанных структур
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b810', 'Функции защиты кожи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b820', 'Функции восстановления кожи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b830', 'Другие функции кожи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b840', 'Функции волос и ногтей', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b849', 'Функции кожи и связанных структур, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- ============================================
-- РАЗДЕЛ 2: СТРУКТУРЫ ОРГАНИЗМА (s)
-- ============================================

-- s1: Структуры нервной системы
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's110', 'Структура головного мозга', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's120', 'Спинной мозг и связанные структуры', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's130', 'Структуры оболочек мозга', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's140', 'Структуры симпатической нервной системы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's150', 'Структуры парасимпатической нервной системы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's199', 'Структуры нервной системы, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- s2: Глаз, ухо и связанные структуры
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's210', 'Структура глазницы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's220', 'Структура глазного яблока', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's230', 'Структуры вокруг глаза', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's240', 'Структура наружного уха', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's250', 'Структура среднего уха', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's260', 'Структура внутреннего уха', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's299', 'Глаз, ухо и связанные структуры, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- s3: Структуры, участвующие в голосообразовании и речи
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's310', 'Структура носа', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's320', 'Структура рта', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's330', 'Структура глотки', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's340', 'Структура гортани', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's399', 'Структуры, участвующие в голосообразовании и речи, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- s4: Структуры сердечно-сосудистой, иммунологической и дыхательной систем
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's410', 'Структура сердца', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's420', 'Структуры кровеносных сосудов', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's430', 'Структуры иммунной системы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's440', 'Структуры дыхательной системы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's499', 'Структуры сердечно-сосудистой, иммунологической и дыхательной систем, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- s5: Структуры, относящиеся к пищеварительной, метаболической и эндокринной системам
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's510', 'Структуры слюнных желез', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's520', 'Структуры пищевода', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's530', 'Структуры желудка', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's540', 'Структуры кишечника', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's550', 'Структуры поджелудочной железы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's560', 'Структуры печени', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's570', 'Структуры желчного пузыря и протоков', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's580', 'Структуры эндокринных желез', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's599', 'Структуры, относящиеся к пищеварительной, метаболической и эндокринной системам, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- s6: Структуры урогенитальной и репродуктивной систем
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's610', 'Структуры мочевыделительной системы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's620', 'Структуры таза', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's630', 'Структуры репродуктивной системы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's699', 'Структуры урогенитальной и репродуктивной систем, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- s7: Структуры, связанные с движением
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's710', 'Структура головы и области шеи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's720', 'Структура области плечевого пояса', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's730', 'Структура верхней конечности', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's740', 'Структура области таза', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's750', 'Структура нижней конечности', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's760', 'Структура туловища', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's770', 'Дополнительные структуры, связанные с движением', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's799', 'Структуры, связанные с движением, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- s8: Кожа и связанные структуры
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 's810', 'Структура участков кожи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's820', 'Структура придатков кожи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 's899', 'Кожа и связанные структуры, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- ============================================
-- РАЗДЕЛ 3: АКТИВНОСТЬ И УЧАСТИЕ (d)
-- ============================================

-- d1: Обучение и применение знаний
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd110', 'Наблюдение', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd115', 'Слушание', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd120', 'Другие целенаправленные ощущения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd130', 'Копирование', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd135', 'Повторение', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd140', 'Изучение чтения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd145', 'Изучение письма', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd150', 'Изучение вычислений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd155', 'Приобретение навыков', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd160', 'Фокус внимания', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd163', 'Мышление', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd166', 'Чтение', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd170', 'Письмо', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd172', 'Вычисление', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd175', 'Решение проблем', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd177', 'Принятие решений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd199', 'Обучение и применение знаний, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d2: Общие задачи и требования
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd210', 'Выполнение простой задачи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd220', 'Выполнение множественных задач', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd230', 'Выполнение ежедневного распорядка', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd240', 'Способность справляться со стрессом и другими психологическими требованиями', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd299', 'Общие задачи и требования, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d3: Коммуникация
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd310', 'Понимание устных сообщений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd315', 'Понимание невербальных сообщений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd320', 'Понимание формальных знаковых сообщений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd325', 'Понимание письменных сообщений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd330', 'Говорение', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd335', 'Производство невербальных сообщений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd340', 'Производство формальных знаковых сообщений', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd345', 'Письменные сообщения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd350', 'Разговор', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd355', 'Дискуссия', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd360', 'Использование средств связи и техники', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd399', 'Коммуникация, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d4: Мобильность
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd410', 'Изменение положения тела', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd415', 'Поддержание положения тела', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd420', 'Перемещение самого себя', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd430', 'Поднимание и переноска предметов', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd435', 'Перемещение предметов с помощью нижних конечностей', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd440', 'Точные движения рук', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd445', 'Движения рук и кистей', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd450', 'Ходьба', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd455', 'Передвижение', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd460', 'Передвижение в разных местах', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd465', 'Передвижение с использованием техники', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd470', 'Использование транспорта', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd475', 'Вождение', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd480', 'Езда на транспортных средствах', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd499', 'Мобильность, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d5: Самообслуживание
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd510', 'Мытье себя', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd520', 'Забота о частях тела', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd530', 'Туалет', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd540', 'Одевание', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd550', 'Еда', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd560', 'Питье', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd570', 'Забота о своем здоровье', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd599', 'Самообслуживание, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d6: Бытовая жизнь
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd610', 'Приобретение жилья', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd620', 'Приобретение товаров и услуг', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd630', 'Подготовка еды', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd640', 'Выполнение работы по дому', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd650', 'Забота о домашнем имуществе и помощь другим', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd660', 'Помощь другим в самообслуживании', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd699', 'Бытовая жизнь, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d7: Межличностные взаимодействия и отношения
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd710', 'Базовые межличностные взаимодействия', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd720', 'Сложные межличностные взаимодействия', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd730', 'Отношения с незнакомыми людьми', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd740', 'Формальные отношения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd750', 'Неформальные социальные отношения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd760', 'Семейные отношения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd770', 'Интимные отношения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd799', 'Межличностные взаимодействия и отношения, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d8: Основные сферы жизни
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd810', 'Неформальное образование', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd815', 'Дошкольное образование', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd820', 'Школьное образование', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd825', 'Профессиональное обучение', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd830', 'Высшее образование', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd839', 'Образование, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd840', 'Ученичество (подготовка к работе)', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd845', 'Получение, сохранение и прекращение работы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd850', 'Оплачиваемая работа', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd855', 'Неоплачиваемая работа', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd859', 'Работа и занятость, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd860', 'Базовые экономические транзакции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd865', 'Сложные экономические транзакции', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd870', 'Экономическая самостоятельность', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd879', 'Экономическая жизнь, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd880', 'Игра', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd885', 'Отдых', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd890', 'Рекреация и досуг', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd899', 'Основные сферы жизни, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- d9: Общественная, общественная и гражданская жизнь
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd910', 'Жизнь в сообществе', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd920', 'Рекреация и досуг', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd930', 'Религия и духовность', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd940', 'Права человека', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd950', 'Политическая жизнь и гражданство', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd999', 'Общественная, общественная и гражданская жизнь, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- ============================================
-- РАЗДЕЛ 4: ФАКТОРЫ ОКРУЖАЮЩЕЙ СРЕДЫ (e)
-- ============================================

-- e1: Продукты и технологии
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'e110', 'Продукты или вещества для личного потребления', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e115', 'Продукты и технологии для личного использования в повседневной жизни', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e120', 'Продукты и технологии для личной мобильности и транспорта', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e125', 'Продукты и технологии для коммуникации', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e130', 'Продукты и технологии для образования', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e135', 'Продукты и технологии для работы', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e140', 'Продукты и технологии для культуры, отдыха и спорта', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e145', 'Продукты и технологии для практической деятельности', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e150', 'Проектирование, строительство и строительные продукты и технологии зданий для публичного использования', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e155', 'Проектирование, строительство и строительные продукты и технологии зданий для частного использования', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e160', 'Продукты и технологии земли, развитой для различных целей', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e199', 'Продукты и технологии, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- e2: Естественная и измененная человеком среда
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'e210', 'Физическая география', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e215', 'Популяция', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e220', 'Флора и фауна', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e225', 'Климат', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e240', 'Свет', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e250', 'Звук', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e260', 'Качество воздуха', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e299', 'Естественная и измененная человеком среда, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- e3: Поддержка и взаимосвязи
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'e310', 'Ближайшие родственники', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e315', 'Расширенная семья', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e320', 'Друзья', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e325', 'Знакомые, сверстники, коллеги, соседи и члены сообщества', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e330', 'Люди, обладающие властью и авторитетом', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e340', 'Персонал, оказывающий персональную помощь и помощники', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e345', 'Персонал здравоохранения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e350', 'Персонал, оказывающий бытовые услуги', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e355', 'Персонал, оказывающий услуги в области здравоохранения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e360', 'Другие специалисты', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e399', 'Поддержка и взаимосвязи, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- e4: Отношения, установки и ценности
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'e410', 'Индивидуальные установки ближайших родственников', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e415', 'Индивидуальные установки расширенной семьи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e420', 'Индивидуальные установки друзей', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e425', 'Индивидуальные установки знакомых, сверстников, коллег, соседей и членов сообщества', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e430', 'Индивидуальные установки людей, обладающих властью и авторитетом', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e435', 'Индивидуальные установки персонала, оказывающего персональную помощь и помощников', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e440', 'Индивидуальные установки персонала здравоохранения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e445', 'Индивидуальные установки персонала, оказывающего бытовые услуги', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e450', 'Индивидуальные установки персонала, оказывающего услуги в области здравоохранения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e455', 'Индивидуальные установки других специалистов', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e460', 'Общественные установки', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e465', 'Социальные нормы, практики и идеологии', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e499', 'Отношения, установки и ценности, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- e5: Службы, системы и политика
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'e510', 'Службы, системы и политика производства потребительских товаров', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e515', 'Службы, системы и политика архитектуры и строительства', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e520', 'Службы, системы и политика открытых пространств для публичного использования', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e525', 'Службы, системы и политика жилья', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e530', 'Службы, системы и политика коммунальных служб', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e535', 'Службы, системы и политика связи', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e540', 'Службы, системы и политика транспорта', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e545', 'Службы, системы и политика гражданской защиты', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e550', 'Службы, системы и политика правовых служб', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e555', 'Службы, системы и политика ассоциаций и организаций', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e560', 'Службы, системы и политика средств массовой информации', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e565', 'Службы, системы и политика экономики', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e570', 'Службы, системы и политика социального обеспечения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e575', 'Службы, системы и политика общей поддержки', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e580', 'Службы, системы и политика здравоохранения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e585', 'Службы, системы и политика образования и обучения', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e590', 'Службы, системы и политика труда и занятости', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e595', 'Службы, системы и политика политики', CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e599', 'Службы, системы и политика, другие уточненные и не уточненные', CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

COMMENT ON TABLE "ICFCodes" IS 'Международная классификация функционирования, ограничений жизнедеятельности и здоровья (МКФ). Полный перечень категорий. Обновлено: 2025-01-20';

