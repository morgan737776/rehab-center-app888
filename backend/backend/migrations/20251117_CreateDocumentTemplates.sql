-- Миграция: Создание шаблонов документов для реабилитационного центра согласно законам РФ
-- Дата: 2025-11-17

-- Устанавливаем кодировку UTF-8
SET client_encoding = 'UTF8';

BEGIN;

-- 1. Справка о прохождении реабилитации
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Справка о прохождении реабилитации',
    'Справка',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 14pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .content { text-align: justify; margin-bottom: 20px; }
        .signature { margin-top: 40px; display: flex; justify-content: space-between; }
        .signature-left { width: 45%; }
        .signature-right { width: 45%; text-align: right; }
        .stamp { margin-top: 20px; text-align: center; }
    </style>
</head>
<body>
    <div class="header">
        <h2>СПРАВКА</h2>
        <p>о прохождении реабилитации</p>
    </div>
    <div class="content">
        <p>Настоящая справка выдана <strong>{{PatientName}}</strong>, {{PatientBirthDate}} года рождения, 
        СНИЛС: {{PatientSNILS}}, о том, что он(а) проходил(а) курс реабилитации в период 
        с {{CourseStartDate}} по {{CourseEndDate}}.</p>
        
        <p>Программа реабилитации: <strong>{{ProgramName}}</strong></p>
        
        <p>Вид реабилитации: {{RehabilitationType}}</p>
        
        <p>Количество проведенных процедур: {{TotalProcedures}}</p>
        
        <p>Результаты реабилитации: {{RehabilitationResults}}</p>
        
        <p>Рекомендации: {{Recommendations}}</p>
        
        <p>Справка выдана для предъявления по месту требования.</p>
    </div>
    <div class="signature">
        <div class="signature-left">
            <p>Врач-реабилитолог</p>
            <p>_________________ {{DoctorName}}</p>
        </div>
        <div class="signature-right">
            <p>Дата выдачи: {{GeneratedDate}}</p>
        </div>
    </div>
    <div class="stamp">
        <p>М.П.</p>
    </div>
</body>
</html>',
    'HTML',
    'Справка о прохождении курса реабилитации для предъявления по месту требования',
    true,
    '[
        {"name": "RehabilitationType", "label": "Вид реабилитации", "type": "text"},
        {"name": "TotalProcedures", "label": "Количество процедур", "type": "number"},
        {"name": "RehabilitationResults", "label": "Результаты реабилитации", "type": "textarea"},
        {"name": "Recommendations", "label": "Рекомендации", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 2. Выписка из истории болезни
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Выписка из истории болезни',
    'Выписка',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 12pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .patient-info { margin-bottom: 20px; }
        .patient-info table { width: 100%; border-collapse: collapse; }
        .patient-info td { padding: 5px; border: 1px solid #000; }
        .patient-info td:first-child { font-weight: bold; width: 30%; }
        .content { text-align: justify; margin-bottom: 20px; }
        .diagnosis { margin: 20px 0; padding: 10px; border: 1px solid #000; }
        .signature { margin-top: 40px; display: flex; justify-content: space-between; }
    </style>
</head>
<body>
    <div class="header">
        <h2>ВЫПИСКА</h2>
        <p>из истории болезни</p>
    </div>
    <div class="patient-info">
        <table>
            <tr>
                <td>ФИО пациента:</td>
                <td>{{PatientName}}</td>
            </tr>
            <tr>
                <td>Дата рождения:</td>
                <td>{{PatientBirthDate}}</td>
            </tr>
            <tr>
                <td>СНИЛС:</td>
                <td>{{PatientSNILS}}</td>
            </tr>
            <tr>
                <td>Полис ОМС:</td>
                <td>{{PatientPolicy}}</td>
            </tr>
            <tr>
                <td>Адрес:</td>
                <td>{{PatientAddress}}</td>
            </tr>
        </table>
    </div>
    <div class="content">
        <p><strong>Дата поступления:</strong> {{AdmissionDate}}</p>
        <p><strong>Дата выписки:</strong> {{DischargeDate}}</p>
        
        <div class="diagnosis">
            <p><strong>Основной диагноз:</strong> {{MainDiagnosis}}</p>
            <p><strong>Сопутствующие заболевания:</strong> {{ConcomitantDiseases}}</p>
            <p><strong>Код МКБ-10:</strong> {{ICD10Code}}</p>
        </div>
        
        <p><strong>Анамнез:</strong> {{Anamnesis}}</p>
        
        <p><strong>Проведенное лечение:</strong> {{Treatment}}</p>
        
        <p><strong>Результаты обследований:</strong> {{ExaminationResults}}</p>
        
        <p><strong>Состояние при выписке:</strong> {{DischargeCondition}}</p>
        
        <p><strong>Рекомендации:</strong> {{Recommendations}}</p>
    </div>
    <div class="signature">
        <div>
            <p>Врач: _________________ {{DoctorName}}</p>
            <p>Дата: {{GeneratedDate}}</p>
        </div>
    </div>
</body>
</html>',
    'HTML',
    'Выписка из истории болезни пациента для предоставления в другие медицинские учреждения',
    true,
    '[
        {"name": "AdmissionDate", "label": "Дата поступления", "type": "date"},
        {"name": "DischargeDate", "label": "Дата выписки", "type": "date"},
        {"name": "MainDiagnosis", "label": "Основной диагноз", "type": "text"},
        {"name": "ConcomitantDiseases", "label": "Сопутствующие заболевания", "type": "textarea"},
        {"name": "ICD10Code", "label": "Код МКБ-10", "type": "text"},
        {"name": "Anamnesis", "label": "Анамнез", "type": "textarea"},
        {"name": "Treatment", "label": "Проведенное лечение", "type": "textarea"},
        {"name": "ExaminationResults", "label": "Результаты обследований", "type": "textarea"},
        {"name": "DischargeCondition", "label": "Состояние при выписке", "type": "textarea"},
        {"name": "Recommendations", "label": "Рекомендации", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"},
        {"name": "PatientAddress", "label": "Адрес пациента", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 3. Направление на реабилитацию
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Направление на реабилитацию',
    'Направление',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 14pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .content { text-align: justify; margin-bottom: 20px; }
        .indications { margin: 20px 0; padding: 15px; background-color: #f5f5f5; border-left: 4px solid #1976d2; }
        .signature { margin-top: 40px; }
    </style>
</head>
<body>
    <div class="header">
        <h2>НАПРАВЛЕНИЕ</h2>
        <p>на реабилитацию</p>
    </div>
    <div class="content">
        <p>Пациент: <strong>{{PatientName}}</strong>, {{PatientBirthDate}} года рождения, 
        СНИЛС: {{PatientSNILS}}</p>
        
        <p>Направляется на курс реабилитации в соответствии с рекомендациями врача.</p>
        
        <div class="indications">
            <p><strong>Показания к реабилитации:</strong></p>
            <p>{{Indications}}</p>
        </div>
        
        <p><strong>Рекомендуемая программа:</strong> {{RecommendedProgram}}</p>
        
        <p><strong>Планируемая дата начала:</strong> {{PlannedStartDate}}</p>
        
        <p><strong>Продолжительность курса:</strong> {{CourseDuration}} дней</p>
        
        <p><strong>Особые указания:</strong> {{SpecialInstructions}}</p>
    </div>
    <div class="signature">
        <p>Направление выдал:</p>
        <p>Врач: _________________ {{DoctorName}}</p>
        <p>Должность: {{DoctorPosition}}</p>
        <p>Дата: {{GeneratedDate}}</p>
        <p style="margin-top: 20px;">М.П.</p>
    </div>
</body>
</html>',
    'HTML',
    'Направление пациента на курс реабилитации',
    true,
    '[
        {"name": "Indications", "label": "Показания к реабилитации", "type": "textarea"},
        {"name": "RecommendedProgram", "label": "Рекомендуемая программа", "type": "text"},
        {"name": "PlannedStartDate", "label": "Планируемая дата начала", "type": "date"},
        {"name": "CourseDuration", "label": "Продолжительность курса (дней)", "type": "number"},
        {"name": "SpecialInstructions", "label": "Особые указания", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"},
        {"name": "DoctorPosition", "label": "Должность врача", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 4. Индивидуальная программа реабилитации (ИПРА)
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Индивидуальная программа реабилитации (ИПРА)',
    'ИПРА',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 12pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .section { margin: 20px 0; }
        .section-title { font-weight: bold; font-size: 14pt; margin-bottom: 10px; border-bottom: 1px solid #000; }
        table { width: 100%; border-collapse: collapse; margin: 10px 0; }
        table td, table th { border: 1px solid #000; padding: 8px; text-align: left; }
        table th { background-color: #f0f0f0; font-weight: bold; }
        .signature { margin-top: 40px; }
    </style>
</head>
<body>
    <div class="header">
        <h2>ИНДИВИДУАЛЬНАЯ ПРОГРАММА</h2>
        <p>реабилитации и абилитации инвалида (ИПРА)</p>
    </div>
    
    <div class="section">
        <p><strong>1. Сведения о получателе ИПРА:</strong></p>
        <p>ФИО: {{PatientName}}</p>
        <p>Дата рождения: {{PatientBirthDate}}</p>
        <p>СНИЛС: {{PatientSNILS}}</p>
        <p>Группа инвалидности: {{DisabilityGroup}}</p>
        <p>Срок действия инвалидности: {{DisabilityValidityPeriod}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">2. Медицинская реабилитация</div>
        <table>
            <thead>
                <tr>
                    <th>Вид реабилитации</th>
                    <th>Объем</th>
                    <th>Сроки</th>
                    <th>Исполнитель</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td>Восстановительная терапия</td>
                    <td>{{RestorativeTherapyVolume}}</td>
                    <td>{{RestorativeTherapyTerms}}</td>
                    <td>{{RestorativeTherapyExecutor}}</td>
                </tr>
                <tr>
                    <td>Физиотерапия</td>
                    <td>{{PhysiotherapyVolume}}</td>
                    <td>{{PhysiotherapyTerms}}</td>
                    <td>{{PhysiotherapyExecutor}}</td>
                </tr>
                <tr>
                    <td>Лечебная физкультура</td>
                    <td>{{TherapeuticExerciseVolume}}</td>
                    <td>{{TherapeuticExerciseTerms}}</td>
                    <td>{{TherapeuticExerciseExecutor}}</td>
                </tr>
            </tbody>
        </table>
    </div>
    
    <div class="section">
        <div class="section-title">3. Технические средства реабилитации</div>
        <p>{{TechnicalMeans}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">4. Социальная реабилитация</div>
        <p>{{SocialRehabilitation}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">5. Профессиональная реабилитация</div>
        <p>{{ProfessionalRehabilitation}}</p>
    </div>
    
    <div class="signature">
        <p>Разработал:</p>
        <p>Врач-реабилитолог: _________________ {{DoctorName}}</p>
        <p>Дата разработки: {{GeneratedDate}}</p>
        <p style="margin-top: 20px;">М.П.</p>
    </div>
</body>
</html>',
    'HTML',
    'Индивидуальная программа реабилитации и абилитации инвалида согласно приказу Минтруда России',
    true,
    '[
        {"name": "DisabilityGroup", "label": "Группа инвалидности", "type": "text"},
        {"name": "DisabilityValidityPeriod", "label": "Срок действия инвалидности", "type": "text"},
        {"name": "RestorativeTherapyVolume", "label": "Объем восстановительной терапии", "type": "text"},
        {"name": "RestorativeTherapyTerms", "label": "Сроки восстановительной терапии", "type": "text"},
        {"name": "RestorativeTherapyExecutor", "label": "Исполнитель восстановительной терапии", "type": "text"},
        {"name": "PhysiotherapyVolume", "label": "Объем физиотерапии", "type": "text"},
        {"name": "PhysiotherapyTerms", "label": "Сроки физиотерапии", "type": "text"},
        {"name": "PhysiotherapyExecutor", "label": "Исполнитель физиотерапии", "type": "text"},
        {"name": "TherapeuticExerciseVolume", "label": "Объем ЛФК", "type": "text"},
        {"name": "TherapeuticExerciseTerms", "label": "Сроки ЛФК", "type": "text"},
        {"name": "TherapeuticExerciseExecutor", "label": "Исполнитель ЛФК", "type": "text"},
        {"name": "TechnicalMeans", "label": "Технические средства реабилитации", "type": "textarea"},
        {"name": "SocialRehabilitation", "label": "Социальная реабилитация", "type": "textarea"},
        {"name": "ProfessionalRehabilitation", "label": "Профессиональная реабилитация", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 5. Заключение врача
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Заключение врача',
    'Заключение',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 14pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .content { text-align: justify; margin-bottom: 20px; }
        .conclusion { margin: 20px 0; padding: 15px; background-color: #fff9c4; border: 2px solid #fbc02d; }
        .signature { margin-top: 40px; }
    </style>
</head>
<body>
    <div class="header">
        <h2>ЗАКЛЮЧЕНИЕ</h2>
        <p>врача-реабилитолога</p>
    </div>
    <div class="content">
        <p>Пациент: <strong>{{PatientName}}</strong>, {{PatientBirthDate}} года рождения, 
        СНИЛС: {{PatientSNILS}}</p>
        
        <p><strong>Дата осмотра:</strong> {{ExaminationDate}}</p>
        
        <p><strong>Жалобы:</strong> {{Complaints}}</p>
        
        <p><strong>Объективный статус:</strong> {{ObjectiveStatus}}</p>
        
        <p><strong>Результаты обследований:</strong> {{ExaminationResults}}</p>
        
        <div class="conclusion">
            <p><strong>ЗАКЛЮЧЕНИЕ:</strong></p>
            <p>{{Conclusion}}</p>
        </div>
        
        <p><strong>Рекомендации:</strong> {{Recommendations}}</p>
        
        <p><strong>План дальнейшего лечения:</strong> {{TreatmentPlan}}</p>
    </div>
    <div class="signature">
        <p>Врач-реабилитолог: _________________ {{DoctorName}}</p>
        <p>Должность: {{DoctorPosition}}</p>
        <p>Дата: {{GeneratedDate}}</p>
        <p style="margin-top: 20px;">М.П.</p>
    </div>
</body>
</html>',
    'HTML',
    'Заключение врача-реабилитолога по результатам осмотра и обследования пациента',
    true,
    '[
        {"name": "ExaminationDate", "label": "Дата осмотра", "type": "date"},
        {"name": "Complaints", "label": "Жалобы", "type": "textarea"},
        {"name": "ObjectiveStatus", "label": "Объективный статус", "type": "textarea"},
        {"name": "ExaminationResults", "label": "Результаты обследований", "type": "textarea"},
        {"name": "Conclusion", "label": "Заключение", "type": "textarea"},
        {"name": "Recommendations", "label": "Рекомендации", "type": "textarea"},
        {"name": "TreatmentPlan", "label": "План дальнейшего лечения", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"},
        {"name": "DoctorPosition", "label": "Должность врача", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 6. Акт выполненных работ
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Акт выполненных работ',
    'Акт',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 12pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        table { width: 100%; border-collapse: collapse; margin: 20px 0; }
        table td, table th { border: 1px solid #000; padding: 8px; text-align: left; }
        table th { background-color: #f0f0f0; font-weight: bold; text-align: center; }
        .total { text-align: right; font-weight: bold; font-size: 14pt; margin-top: 20px; }
        .signature { margin-top: 40px; display: flex; justify-content: space-between; }
    </style>
</head>
<body>
    <div class="header">
        <h2>АКТ</h2>
        <p>выполненных работ (оказанных услуг)</p>
        <p>№ {{DocumentNumber}} от {{GeneratedDate}}</p>
    </div>
    
    <p>Исполнитель: {{OrganizationName}}</p>
    <p>Заказчик: {{PatientName}}, СНИЛС: {{PatientSNILS}}</p>
    <p>Договор №: {{ContractNumber}} от {{ContractDate}}</p>
    
    <p>Исполнитель выполнил следующие работы (оказал услуги):</p>
    
    <table>
        <thead>
            <tr>
                <th>№</th>
                <th>Наименование услуги</th>
                <th>Ед. изм.</th>
                <th>Количество</th>
                <th>Цена за ед., руб.</th>
                <th>Сумма, руб.</th>
            </tr>
        </thead>
        <tbody>
            {{ServicesTable}}
        </tbody>
        <tfoot>
            <tr>
                <td colspan="5" style="text-align: right; font-weight: bold;">Итого:</td>
                <td style="font-weight: bold;">{{TotalAmount}} руб.</td>
            </tr>
            <tr>
                <td colspan="5" style="text-align: right;">НДС (20%):</td>
                <td>{{VATAmount}} руб.</td>
            </tr>
            <tr>
                <td colspan="5" style="text-align: right; font-weight: bold;">Всего к оплате:</td>
                <td style="font-weight: bold;">{{TotalWithVAT}} руб.</td>
            </tr>
        </tfoot>
    </table>
    
    <p>Работы выполнены в полном объеме, качественно и в срок. Заказчик претензий не имеет.</p>
    
    <div class="signature">
        <div>
            <p>Исполнитель:</p>
            <p>_________________ {{ExecutorName}}</p>
            <p>{{ExecutorPosition}}</p>
        </div>
        <div>
            <p>Заказчик:</p>
            <p>_________________ {{PatientName}}</p>
            <p>Дата: {{GeneratedDate}}</p>
        </div>
    </div>
</body>
</html>',
    'HTML',
    'Акт выполненных работ (оказанных услуг) для бухгалтерского учета',
    true,
    '[
        {"name": "OrganizationName", "label": "Наименование организации", "type": "text"},
        {"name": "ContractNumber", "label": "Номер договора", "type": "text"},
        {"name": "ContractDate", "label": "Дата договора", "type": "date"},
        {"name": "ServicesTable", "label": "Таблица услуг (HTML)", "type": "textarea"},
        {"name": "TotalAmount", "label": "Общая сумма", "type": "number"},
        {"name": "VATAmount", "label": "Сумма НДС", "type": "number"},
        {"name": "TotalWithVAT", "label": "Всего с НДС", "type": "number"},
        {"name": "ExecutorName", "label": "ФИО исполнителя", "type": "text"},
        {"name": "ExecutorPosition", "label": "Должность исполнителя", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 7. Справка для МСЭ
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Справка для МСЭ',
    'Справка',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 12pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .content { text-align: justify; margin-bottom: 20px; }
        .diagnosis { margin: 20px 0; padding: 10px; border: 1px solid #000; }
        .signature { margin-top: 40px; }
    </style>
</head>
<body>
    <div class="header">
        <h2>СПРАВКА</h2>
        <p>для медико-социальной экспертизы</p>
    </div>
    <div class="content">
        <p>Настоящая справка выдана <strong>{{PatientName}}</strong>, {{PatientBirthDate}} года рождения, 
        СНИЛС: {{PatientSNILS}}, для предоставления в бюро медико-социальной экспертизы.</p>
        
        <div class="diagnosis">
            <p><strong>Диагноз:</strong> {{MainDiagnosis}}</p>
            <p><strong>Код МКБ-10:</strong> {{ICD10Code}}</p>
            <p><strong>Дата установления диагноза:</strong> {{DiagnosisDate}}</p>
        </div>
        
        <p><strong>Краткий анамнез:</strong> {{Anamnesis}}</p>
        
        <p><strong>Проведенное лечение:</strong> {{Treatment}}</p>
        
        <p><strong>Функциональные нарушения:</strong> {{FunctionalDisorders}}</p>
        
        <p><strong>Ограничения жизнедеятельности:</strong> {{LifeActivityLimitations}}</p>
        
        <p><strong>Реабилитационный потенциал:</strong> {{RehabilitationPotential}}</p>
        
        <p><strong>Прогноз:</strong> {{Prognosis}}</p>
        
        <p>Справка выдана на основании медицинской документации пациента.</p>
    </div>
    <div class="signature">
        <p>Врач: _________________ {{DoctorName}}</p>
        <p>Должность: {{DoctorPosition}}</p>
        <p>Дата выдачи: {{GeneratedDate}}</p>
        <p style="margin-top: 20px;">М.П.</p>
    </div>
</body>
</html>',
    'HTML',
    'Справка для предоставления в бюро медико-социальной экспертизы',
    true,
    '[
        {"name": "MainDiagnosis", "label": "Основной диагноз", "type": "text"},
        {"name": "ICD10Code", "label": "Код МКБ-10", "type": "text"},
        {"name": "DiagnosisDate", "label": "Дата установления диагноза", "type": "date"},
        {"name": "Anamnesis", "label": "Краткий анамнез", "type": "textarea"},
        {"name": "Treatment", "label": "Проведенное лечение", "type": "textarea"},
        {"name": "FunctionalDisorders", "label": "Функциональные нарушения", "type": "textarea"},
        {"name": "LifeActivityLimitations", "label": "Ограничения жизнедеятельности", "type": "textarea"},
        {"name": "RehabilitationPotential", "label": "Реабилитационный потенциал", "type": "textarea"},
        {"name": "Prognosis", "label": "Прогноз", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"},
        {"name": "DoctorPosition", "label": "Должность врача", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 8. Справка для соцзащиты
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Справка для органов социальной защиты',
    'Справка',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 14pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .content { text-align: justify; margin-bottom: 20px; }
        .signature { margin-top: 40px; }
    </style>
</head>
<body>
    <div class="header">
        <h2>СПРАВКА</h2>
        <p>для органов социальной защиты населения</p>
    </div>
    <div class="content">
        <p>Настоящая справка выдана <strong>{{PatientName}}</strong>, {{PatientBirthDate}} года рождения, 
        СНИЛС: {{PatientSNILS}}, о том, что он(а) проходит (проходил(а)) курс реабилитации 
        в период с {{CourseStartDate}} по {{CourseEndDate}}.</p>
        
        <p>Вид реабилитации: {{RehabilitationType}}</p>
        
        <p>Группа инвалидности: {{DisabilityGroup}}</p>
        
        <p>Срок действия инвалидности: {{DisabilityValidityPeriod}}</p>
        
        <p>Проведено процедур: {{TotalProcedures}}</p>
        
        <p>Результаты реабилитации: {{RehabilitationResults}}</p>
        
        <p>Справка выдана для предоставления в органы социальной защиты населения 
        по месту жительства.</p>
    </div>
    <div class="signature">
        <p>Врач: _________________ {{DoctorName}}</p>
        <p>Дата выдачи: {{GeneratedDate}}</p>
        <p style="margin-top: 20px;">М.П.</p>
    </div>
</body>
</html>',
    'HTML',
    'Справка для предоставления в органы социальной защиты населения',
    true,
    '[
        {"name": "RehabilitationType", "label": "Вид реабилитации", "type": "text"},
        {"name": "DisabilityGroup", "label": "Группа инвалидности", "type": "text"},
        {"name": "DisabilityValidityPeriod", "label": "Срок действия инвалидности", "type": "text"},
        {"name": "TotalProcedures", "label": "Количество процедур", "type": "number"},
        {"name": "RehabilitationResults", "label": "Результаты реабилитации", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 9. Отчет о результатах реабилитации
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Отчет о результатах реабилитации',
    'Отчёт',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 12pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .section { margin: 20px 0; }
        .section-title { font-weight: bold; font-size: 14pt; margin-bottom: 10px; border-bottom: 1px solid #000; }
        table { width: 100%; border-collapse: collapse; margin: 10px 0; }
        table td, table th { border: 1px solid #000; padding: 8px; text-align: left; }
        table th { background-color: #f0f0f0; font-weight: bold; }
        .signature { margin-top: 40px; }
    </style>
</head>
<body>
    <div class="header">
        <h2>ОТЧЕТ</h2>
        <p>о результатах реабилитации</p>
    </div>
    
    <div class="section">
        <p><strong>Пациент:</strong> {{PatientName}}, {{PatientBirthDate}} года рождения</p>
        <p><strong>Период реабилитации:</strong> с {{CourseStartDate}} по {{CourseEndDate}}</p>
        <p><strong>Программа:</strong> {{ProgramName}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">1. Проведенные процедуры</div>
        <table>
            <thead>
                <tr>
                    <th>Вид процедуры</th>
                    <th>Количество</th>
                    <th>Результат</th>
                </tr>
            </thead>
            <tbody>
                {{ProceduresTable}}
            </tbody>
        </table>
    </div>
    
    <div class="section">
        <div class="section-title">2. Динамика показателей</div>
        <table>
            <thead>
                <tr>
                    <th>Показатель</th>
                    <th>До реабилитации</th>
                    <th>После реабилитации</th>
                    <th>Динамика</th>
                </tr>
            </thead>
            <tbody>
                {{MetricsTable}}
            </tbody>
        </table>
    </div>
    
    <div class="section">
        <div class="section-title">3. Оценка эффективности</div>
        <p><strong>Общая оценка:</strong> {{OverallAssessment}}</p>
        <p><strong>Достигнутые цели:</strong> {{AchievedGoals}}</p>
        <p><strong>Недостигнутые цели:</strong> {{UnachievedGoals}}</p>
        <p><strong>Причины:</strong> {{Reasons}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">4. Рекомендации</div>
        <p>{{Recommendations}}</p>
    </div>
    
    <div class="signature">
        <p>Врач-реабилитолог: _________________ {{DoctorName}}</p>
        <p>Дата составления: {{GeneratedDate}}</p>
        <p style="margin-top: 20px;">М.П.</p>
    </div>
</body>
</html>',
    'HTML',
    'Отчет о результатах проведенной реабилитации с оценкой эффективности',
    true,
    '[
        {"name": "ProceduresTable", "label": "Таблица процедур (HTML)", "type": "textarea"},
        {"name": "MetricsTable", "label": "Таблица показателей (HTML)", "type": "textarea"},
        {"name": "OverallAssessment", "label": "Общая оценка", "type": "textarea"},
        {"name": "AchievedGoals", "label": "Достигнутые цели", "type": "textarea"},
        {"name": "UnachievedGoals", "label": "Недостигнутые цели", "type": "textarea"},
        {"name": "Reasons", "label": "Причины недостижения целей", "type": "textarea"},
        {"name": "Recommendations", "label": "Рекомендации", "type": "textarea"},
        {"name": "DoctorName", "label": "ФИО врача", "type": "text"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

-- 10. Договор на оказание услуг
INSERT INTO "DocumentTemplates" ("Id", "Name", "Category", "TemplateContent", "TemplateType", "Description", "IsActive", "FieldsJson", "AutoGenerate", "TriggerEvent", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES (
    gen_random_uuid(),
    'Договор на оказание реабилитационных услуг',
    'Договор',
    '<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <style>
        body { font-family: "Times New Roman", serif; font-size: 12pt; line-height: 1.5; margin: 40px; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .header h2 { margin: 0; font-size: 16pt; font-weight: bold; text-transform: uppercase; }
        .parties { margin: 20px 0; }
        .section { margin: 20px 0; }
        .section-title { font-weight: bold; font-size: 14pt; margin-bottom: 10px; }
        .signature { margin-top: 40px; display: flex; justify-content: space-between; }
    </style>
</head>
<body>
    <div class="header">
        <h2>ДОГОВОР</h2>
        <p>на оказание реабилитационных услуг</p>
        <p>№ {{ContractNumber}} от {{ContractDate}}</p>
    </div>
    
    <div class="parties">
        <p><strong>Исполнитель:</strong> {{OrganizationName}}</p>
        <p>Адрес: {{OrganizationAddress}}</p>
        <p>ИНН: {{OrganizationINN}}, ОГРН: {{OrganizationOGRN}}</p>
        <p>Руководитель: {{DirectorName}}</p>
        
        <p style="margin-top: 20px;"><strong>Заказчик:</strong> {{PatientName}}, {{PatientBirthDate}} года рождения</p>
        <p>Паспорт: серия {{PassportSeries}} № {{PassportNumber}}, выдан {{PassportIssuedBy}} {{PassportIssueDate}}</p>
        <p>Адрес: {{PatientAddress}}</p>
        <p>Телефон: {{PatientPhone}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">1. ПРЕДМЕТ ДОГОВОРА</div>
        <p>Исполнитель обязуется оказать Заказчику реабилитационные услуги в соответствии 
        с программой реабилитации, а Заказчик обязуется оплатить эти услуги.</p>
    </div>
    
    <div class="section">
        <div class="section-title">2. УСЛУГИ</div>
        <p>{{ServicesDescription}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">3. СТОИМОСТЬ И ПОРЯДОК РАСЧЕТОВ</div>
        <p>Общая стоимость услуг составляет: <strong>{{TotalAmount}} руб.</strong></p>
        <p>Срок оказания услуг: с {{ServiceStartDate}} по {{ServiceEndDate}}</p>
        <p>Порядок оплаты: {{PaymentTerms}}</p>
    </div>
    
    <div class="section">
        <div class="section-title">4. ОБЯЗАТЕЛЬСТВА СТОРОН</div>
        <p><strong>Исполнитель обязуется:</strong></p>
        <ul>
            <li>Оказать услуги в полном объеме и в установленные сроки</li>
            <li>Обеспечить качественное выполнение услуг</li>
            <li>Соблюдать конфиденциальность информации о Заказчике</li>
        </ul>
        <p><strong>Заказчик обязуется:</strong></p>
        <ul>
            <li>Своевременно оплачивать услуги</li>
            <li>Предоставлять достоверную информацию о состоянии здоровья</li>
            <li>Соблюдать рекомендации врачей</li>
        </ul>
    </div>
    
    <div class="signature">
        <div>
            <p>Исполнитель:</p>
            <p>_________________ {{DirectorName}}</p>
            <p>М.П.</p>
        </div>
        <div>
            <p>Заказчик:</p>
            <p>_________________ {{PatientName}}</p>
            <p>Дата: {{ContractDate}}</p>
        </div>
    </div>
</body>
</html>',
    'HTML',
    'Договор на оказание реабилитационных услуг согласно ГК РФ',
    true,
    '[
        {"name": "OrganizationName", "label": "Наименование организации", "type": "text"},
        {"name": "OrganizationAddress", "label": "Адрес организации", "type": "text"},
        {"name": "OrganizationINN", "label": "ИНН организации", "type": "text"},
        {"name": "OrganizationOGRN", "label": "ОГРН организации", "type": "text"},
        {"name": "DirectorName", "label": "ФИО руководителя", "type": "text"},
        {"name": "PassportSeries", "label": "Серия паспорта", "type": "text"},
        {"name": "PassportNumber", "label": "Номер паспорта", "type": "text"},
        {"name": "PassportIssuedBy", "label": "Кем выдан паспорт", "type": "text"},
        {"name": "PassportIssueDate", "label": "Дата выдачи паспорта", "type": "date"},
        {"name": "PatientAddress", "label": "Адрес пациента", "type": "text"},
        {"name": "PatientPhone", "label": "Телефон пациента", "type": "text"},
        {"name": "ServicesDescription", "label": "Описание услуг", "type": "textarea"},
        {"name": "TotalAmount", "label": "Общая стоимость", "type": "number"},
        {"name": "ServiceStartDate", "label": "Дата начала услуг", "type": "date"},
        {"name": "ServiceEndDate", "label": "Дата окончания услуг", "type": "date"},
        {"name": "PaymentTerms", "label": "Условия оплаты", "type": "textarea"}
    ]'::jsonb,
    false,
    null,
    NOW(),
    NOW(),
    false
);

COMMIT;

