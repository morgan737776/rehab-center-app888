-- Seed EMR-rich patients
INSERT INTO "Patients" (
  "Id","FirstName","LastName","MiddleName","DateOfBirth","Gender",
  "Phone","Email","Address","RegisteredAddress","ActualAddress",
  "PassportSeries","PassportNumber","PassportIssuedBy","PassportIssueDate","PassportSubdivisionCode",
  "SNILS","MedicalPolicy","DisabilityGroup","LegalCapacityStatus",
  "BloodType","Height","Weight","MedicalHistory","Allergies","Contraindications","ChronicDiseases","CurrentMedications",
  "EmergencyContactName","EmergencyContactPhone","EmergencyContactRelation",
  "CreatedAt","IsDeleted"
) VALUES (
  gen_random_uuid(),'Иван','Иванов','Иванович','1985-04-12',1,
  '+7-900-111-22-33','ivanov@example.com','г. Москва, ул. Пушкина, д. 10','г. Москва, ул. Пушкина, д. 10','г. Москва, ул. Лермонтова, д. 5, кв. 12',
  '4509','123456','ОВД г. Москвы','2010-05-20','770-001',
  '123-456-789 12','1234 567890',2,0,
  'O(I)',180,80,'Хронический гастрит','','','','',
  'Петров П.П.','+7-900-222-33-44','брат',
  now() at time zone 'utc',false
)
ON CONFLICT DO NOTHING;

INSERT INTO "Patients" (
  "Id","FirstName","LastName","MiddleName","DateOfBirth","Gender",
  "Phone","Email","Address","RegisteredAddress","ActualAddress",
  "PassportSeries","PassportNumber","PassportIssuedBy","PassportIssueDate","PassportSubdivisionCode",
  "SNILS","MedicalPolicy","DisabilityGroup","LegalCapacityStatus",
  "GuardianFullName","GuardianRelation","GuardianPhone",
  "GuardianPassportSeries","GuardianPassportNumber","GuardianDecisionBasis","GuardianDocumentNumber","GuardianDocumentDate",
  "BloodType","Height","Weight",
  "CreatedAt","IsDeleted"
) VALUES (
  gen_random_uuid(),'Мария','Сидорова','Петровна','1992-11-03',2,
  '+7-900-444-55-66','sidorova@example.com','г. Санкт-Петербург, пр. Невский, д. 25','г. Санкт-Петербург, пр. Невский, д. 25','г. Санкт-Петербург, ул. Восстания, д. 7, кв. 34',
  '4010','987654','ГУ МВД по СПб и ЛО','2012-09-14','780-002',
  '234-567-890 12','4509 123456',1,1,
  'Сидоров Петр Николаевич','отец','+7-900-777-88-99',
  '4010','112233','Решение суда №15-О','15-О','2020-02-10',
  'A(II)',165,55,
  now() at time zone 'utc',false
)
ON CONFLICT DO NOTHING;

INSERT INTO "Patients" (
  "Id","FirstName","LastName","MiddleName","DateOfBirth","Gender",
  "Phone","Email","Address","RegisteredAddress","ActualAddress",
  "PassportSeries","PassportNumber","PassportIssuedBy","PassportIssueDate","PassportSubdivisionCode",
  "SNILS","MedicalPolicy","DisabilityGroup","LegalCapacityStatus",
  "GuardianFullName","GuardianRelation","GuardianPhone","GuardianPassportSeries","GuardianPassportNumber",
  "GuardianDecisionBasis","GuardianDocumentNumber","GuardianDocumentDate",
  "BloodType","Height","Weight",
  "MedicalHistory","Allergies","Contraindications","ChronicDiseases","CurrentMedications",
  "EmergencyContactName","EmergencyContactPhone","EmergencyContactRelation",
  "CreatedAt","IsDeleted","IsEMKSynced"
) VALUES
(
  '00000000-0000-0000-0000-00000000ab01','Иван','Иванов','Иванович','1985-04-12T00:00:00Z', 0,
  '+7-900-111-22-33','ivan@example.com','г. Москва, ул. Пушкина, д. 1','г. Москва, ул. Пушкина, д. 1','г. Москва, ул. Лермонтова, д. 5',
  '4509','123456','ОВД Пресненского района','2009-06-15T00:00:00Z','770-001',
  '123-456-789 00','ОМС 1234567890',2,0,
  NULL,NULL,NULL,NULL,NULL,
  NULL,NULL,NULL,
  'O(I)',180,80,
  'Хронич. тонзиллит','Пыльца','Нет','Гастрит','Ибупрофен',
  'Мария Иванова','+7-900-999-88-77','Жена',
  now(), false, false
),
(
  '00000000-0000-0000-0000-00000000ab02','Пётр','Петров','Сергеевич','1972-11-05T00:00:00Z', 1,
  '+7-900-222-33-44','petr@example.com','г. Казань, ул. Баумана, д. 10','г. Казань, ул. Баумана, д. 10','г. Казань, ул. Тукая, д. 3',
  '9204','654321','ОВД Вахитовского района','2004-03-20T00:00:00Z','160-002',
  '987-654-321 99','ОМС 0987654321',1,1,
  'Сидоров Алексей Иванович','Опекун','+7-900-777-66-55','1604','112233',
  'Решение суда №12-34/2020','№-АБ12345','2020-02-15T00:00:00Z',
  'A(II)',175,70,
  'Постинсультное состояние','Пенициллин','Судимость','Гипертония','Амлодипин',
  'Анна Петрова','+7-900-555-44-33','Сестра',
  now(), false, false
)
ON CONFLICT ("Id") DO NOTHING;


