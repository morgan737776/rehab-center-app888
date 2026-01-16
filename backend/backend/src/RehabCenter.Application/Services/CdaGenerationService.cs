using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Xsl;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для генерации CDA R2 документов (HL7 Clinical Document Architecture Release 2)
/// Спецификация HL7 CDA R2 для интеграции с ЕГИСЗ (Российская Федерация)
/// </summary>
public class CdaGenerationService : ICdaGenerationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CdaGenerationService> _logger;
    private readonly Microsoft.Extensions.Configuration.IConfiguration? _configuration;
    private readonly Microsoft.AspNetCore.Hosting.IWebHostEnvironment? _environment;

    // OID справочников Минздрава РФ
    private const string OID_MO = "1.2.643.5.1.13.2.1.1.635"; // Медицинская организация
    private const string OID_DOCTOR = "1.2.643.5.1.13.2.1.1.1"; // Врач
    private const string OID_PATIENT = "1.2.643.100.3"; // Пациент (СНИЛС)
    private const string OID_DIAGNOSIS_ICD10 = "1.2.643.5.1.13.13.11.1005"; // МКБ-10

    public CdaGenerationService(
        RehabCenterDbContext context,
        ILogger<CdaGenerationService> logger,
        Microsoft.Extensions.Configuration.IConfiguration? configuration = null,
        Microsoft.AspNetCore.Hosting.IWebHostEnvironment? environment = null)
    {
        _context = context;
        _logger = logger;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task<string> GenerateCdaR2Async(Guid documentId, CancellationToken cancellationToken = default)
    {
        // Получаем клинический документ со всеми связанными данными
        var document = await _context.ClinicalDocuments
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Patient)
            .Include(d => d.Staff)
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Staff)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && !d.IsDeleted, cancellationToken);

        if (document == null)
        {
            throw new InvalidOperationException($"ClinicalDocument with ID {documentId} not found");
        }

        // Получаем диагнозы для Encounter
        var diagnoses = await _context.EncounterDiagnoses
            .Where(ed => ed.EncounterId == document.EncounterId && !ed.IsDeleted)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        // Загружаем справочник МКБ-10 для диагнозов
        var icd10Codes = diagnoses
            .Select(d => d.ICD10Code)
            .Distinct()
            .ToList();

        var icd10Dictionary = await _context.Set<ICD10Code>()
            .Where(icd => icd10Codes.Contains(icd.Code))
            .AsNoTracking()
            .ToDictionaryAsync(icd => icd.Code, icd => icd, cancellationToken);

        // Парсим StructuredData JSON
        var structuredData = JsonSerializer.Deserialize<Dictionary<string, object>>(
            document.StructuredData ?? "{}",
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new Dictionary<string, object>();

        // Генерируем CDA R2 XML
        var cdaXml = GenerateCdaR2Xml(document, structuredData, diagnoses, icd10Dictionary);

        _logger.LogInformation("CDA R2 документ сгенерирован для ClinicalDocument {DocumentId}", documentId);

        return cdaXml;
    }

    public async Task<CdaValidationResult> ValidateCdaR2Async(string cdaXml, CancellationToken cancellationToken = default)
    {
        var result = new CdaValidationResult { IsValid = true };

        try
        {
            // Загружаем XML для валидации
            var xmlDoc = XDocument.Parse(cdaXml);
            var errors = new List<string>();
            var warnings = new List<string>();

            // 1. Базовая валидация структуры CDA R2
            if (!ValidateCdaR2Structure(xmlDoc, errors))
            {
                result.IsValid = false;
                result.Errors.AddRange(errors);
            }

            // 2. Валидация через XSD схемы Минздрава (если доступны)
            var xsdSchemaPath = _configuration?["CDA:XsdSchemaPath"];
            if (!string.IsNullOrEmpty(xsdSchemaPath))
            {
                // Получаем полный путь к схеме (относительно ContentRootPath или абсолютный)
                if (!Path.IsPathRooted(xsdSchemaPath))
                {
                    // Если путь относительный, ищем относительно ContentRootPath или AppContext.BaseDirectory
                    var basePath = _environment?.ContentRootPath ?? AppContext.BaseDirectory;
                    var fullPath = Path.Combine(basePath, xsdSchemaPath);
                    if (File.Exists(fullPath))
                    {
                        xsdSchemaPath = fullPath;
                    }
                    else
                    {
                        // Пробуем относительно AppContext.BaseDirectory
                        var altPath = Path.Combine(AppContext.BaseDirectory, xsdSchemaPath);
                        if (File.Exists(altPath))
                        {
                            xsdSchemaPath = altPath;
                        }
                    }
                }
            }
            
            if (!string.IsNullOrEmpty(xsdSchemaPath) && File.Exists(xsdSchemaPath))
            {
                try
                {
                    var xsdValidationErrors = ValidateAgainstXsdSchema(xmlDoc, xsdSchemaPath);
                    if (xsdValidationErrors.Any())
                    {
                        result.IsValid = false;
                        result.Errors.AddRange(xsdValidationErrors);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Не удалось загрузить XSD схему из {XsdSchemaPath}", xsdSchemaPath);
                    warnings.Add($"XSD схема недоступна: {ex.Message}");
                }
            }
            else if (!string.IsNullOrEmpty(xsdSchemaPath))
            {
                warnings.Add($"XSD схема не найдена по пути: {xsdSchemaPath}");
            }

            // 3. Бизнес-логика валидации (Schematron-подобные правила)
            var businessRuleErrors = ValidateBusinessRules(xmlDoc);
            if (businessRuleErrors.Any())
            {
                result.IsValid = false;
                result.Errors.AddRange(businessRuleErrors);
            }

            // 4. TODO: Полная Schematron валидация (логические правила Минздрава)
            // Требует библиотеку Schematron (например, SchematronSharp) или ручную реализацию
            // Например: "Если диагноз Z, то поле X не может быть пустым"

            result.Warnings.AddRange(warnings);
        }
        catch (XmlException ex)
        {
            result.IsValid = false;
            result.Errors.Add($"Ошибка парсинга XML: {ex.Message}");
        }
        catch (Exception ex)
        {
            result.IsValid = false;
            result.Errors.Add($"Ошибка валидации: {ex.Message}");
            _logger.LogError(ex, "Ошибка валидации CDA R2");
        }

        return result;
    }

    public async Task<string> GenerateCdaR2HtmlAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        // Сначала генерируем XML
        var cdaXml = await GenerateCdaR2Async(documentId, cancellationToken);

        try
        {
            // Загружаем XSLT стиль-лист
            var xsltPath = GetXsltPath();
            
            if (string.IsNullOrEmpty(xsltPath) || !File.Exists(xsltPath))
            {
                _logger.LogWarning("XSLT файл не найден по пути: {Path}. Используется базовый HTML шаблон.", xsltPath);
                return GenerateBasicHtmlFromCda(cdaXml);
            }

            // Выполняем XSLT трансформацию
            var xslt = new XslCompiledTransform();
            xslt.Load(xsltPath, new XsltSettings(true, true), new XmlUrlResolver());

            using var xmlReader = XmlReader.Create(new StringReader(cdaXml));
            using var stringWriter = new StringWriter();
            using var xmlWriter = XmlWriter.Create(stringWriter, new XmlWriterSettings
            {
                ConformanceLevel = ConformanceLevel.Auto,
                Indent = true,
                OmitXmlDeclaration = true
            });

            xslt.Transform(xmlReader, xmlWriter);
            var html = stringWriter.ToString();

            _logger.LogInformation("CDA R2 HTML успешно сгенерирован для документа {DocumentId}", documentId);
            return html;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при XSLT трансформации CDA R2 для документа {DocumentId}. Используется базовый шаблон.", documentId);
            return GenerateBasicHtmlFromCda(cdaXml);
        }
    }

    /// <summary>
    /// Получить путь к XSLT файлу
    /// </summary>
    private string? GetXsltPath()
    {
        // Пытаемся найти XSLT файл в нескольких местах
        var possiblePaths = new List<string>();

        if (_environment != null)
        {
            // В корне проекта API
            possiblePaths.Add(Path.Combine(_environment.ContentRootPath, "Resources", "XSLT", "cda.xsl"));
            possiblePaths.Add(Path.Combine(_environment.ContentRootPath, "Resources", "XSLT", "cda-r2.xsl"));
            // В wwwroot
            possiblePaths.Add(Path.Combine(_environment.WebRootPath ?? "", "xslt", "cda.xsl"));
        }

        // Из конфигурации
        if (_configuration != null)
        {
            var configPath = _configuration["CDA:XsltPath"];
            if (!string.IsNullOrEmpty(configPath))
            {
                possiblePaths.Insert(0, configPath);
                if (!Path.IsPathRooted(configPath) && _environment != null)
                {
                    possiblePaths.Insert(0, Path.Combine(_environment.ContentRootPath, configPath));
                }
            }
        }

        return possiblePaths.FirstOrDefault(File.Exists);
    }

    /// <summary>
    /// Генерация базового HTML из CDA XML (fallback, если XSLT недоступен)
    /// </summary>
    private string GenerateBasicHtmlFromCda(string cdaXml)
    {
        try
        {
            var xmlDoc = XDocument.Parse(cdaXml);
            var html = new StringBuilder();
            
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html lang='ru'>");
            html.AppendLine("<head>");
            html.AppendLine("<meta charset='UTF-8'>");
            html.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'>");
            html.AppendLine("<title>Клинический документ CDA R2</title>");
            html.AppendLine("<style>");
            html.AppendLine("body { font-family: 'Times New Roman', serif; padding: 20px; line-height: 1.6; max-width: 210mm; margin: 0 auto; }");
            html.AppendLine("h1 { color: #000; border-bottom: 2px solid #000; padding-bottom: 10px; text-align: center; }");
            html.AppendLine("h2 { color: #000; margin-top: 25px; margin-bottom: 15px; border-bottom: 1px solid #ccc; }");
            html.AppendLine(".section { margin: 20px 0; }");
            html.AppendLine(".field { margin: 10px 0; }");
            html.AppendLine(".label { font-weight: bold; }");
            html.AppendLine("pre { background: #f5f5f5; padding: 10px; border: 1px solid #ddd; overflow-x: auto; }");
            html.AppendLine("</style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");
            
            html.AppendLine("<h1>Клинический документ (HL7 CDA R2)</h1>");
            
            // Извлекаем основные элементы из CDA
            var clinicalDocument = xmlDoc.Root;
            if (clinicalDocument != null)
            {
                var title = clinicalDocument.Element("{urn:hl7-org:v3}title")?.Value ?? "Клинический документ";
                html.AppendLine($"<h2>{System.Security.SecurityElement.Escape(title)}</h2>");
                
                // Пациент
                var recordTarget = clinicalDocument.Element("{urn:hl7-org:v3}recordTarget");
                if (recordTarget != null)
                {
                    html.AppendLine("<div class='section'>");
                    html.AppendLine("<h3>Пациент</h3>");
                    var patient = recordTarget.Element("{urn:hl7-org:v3}patientRole")?.Element("{urn:hl7-org:v3}patient");
                    if (patient != null)
                    {
                        var name = patient.Element("{urn:hl7-org:v3}name");
                        if (name != null)
                        {
                            var family = name.Element("{urn:hl7-org:v3}family")?.Value ?? "";
                            var given = name.Elements("{urn:hl7-org:v3}given").Select(g => g.Value).ToArray();
                            html.AppendLine($"<div class='field'><span class='label'>ФИО:</span> {System.Security.SecurityElement.Escape($"{family} {string.Join(" ", given)}")}</div>");
                        }
                    }
                    html.AppendLine("</div>");
                }
                
                // Тело документа
                var component = clinicalDocument.Element("{urn:hl7-org:v3}component");
                if (component != null)
                {
                    html.AppendLine("<div class='section'>");
                    html.AppendLine("<h3>Содержание документа</h3>");
                    html.AppendLine("<pre>");
                    html.AppendLine(System.Security.SecurityElement.Escape(component.ToString()));
                    html.AppendLine("</pre>");
                    html.AppendLine("</div>");
                }
            }
            
            html.AppendLine("</body>");
            html.AppendLine("</html>");
            
            return html.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при генерации базового HTML из CDA XML");
            // Возвращаем минимальный HTML с XML в CDATA
            return $"<!DOCTYPE html><html><head><meta charset='UTF-8'><title>CDA R2 Document</title></head><body><h1>Клинический документ CDA R2</h1><pre><code>{System.Security.SecurityElement.Escape(cdaXml)}</code></pre></body></html>";
        }
    }

    /// <summary>
    /// Генерация CDA R2 XML документа
    /// </summary>
    private string GenerateCdaR2Xml(
        ClinicalDocument document,
        Dictionary<string, object> structuredData,
        List<EncounterDiagnosis> diagnoses,
        Dictionary<string, ICD10Code> icd10Dictionary)
    {
        var patient = document.Encounter.Patient;
        var staff = document.Staff;

        // Получаем OID для медицинской организации и врача
        var moOid = GetMedicalOrganizationOid();
        var doctorOid = GetStaffOid(staff);

        var clinicalDocument = new XElement("{urn:hl7-org:v3}ClinicalDocument",
            new XAttribute(XNamespace.Xmlns + "xsi", "http://www.w3.org/2001/XMLSchema-instance"),
            new XAttribute(XNamespace.Xmlns + "xmlns", "urn:hl7-org:v3"),
            new XAttribute("classCode", "DOCCLIN"),
            new XAttribute("moodCode", "EVN"));

        // Добавляем элементы заголовка напрямую в ClinicalDocument
        var headerElements = GenerateCdaHeaderElements(document, staff, moOid, doctorOid);
        foreach (var headerElement in headerElements)
        {
            clinicalDocument.Add(headerElement);
        }

        // Добавляем тело документа
        var bodyElement = GenerateCdaBody(document, structuredData, diagnoses, patient, icd10Dictionary);
        clinicalDocument.Add(bodyElement);

        var xmlDoc = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            clinicalDocument
        );

        return xmlDoc.ToString();
    }

    /// <summary>
    /// Генерация элементов заголовка CDA R2 (Header)
    /// </summary>
    private List<XElement> GenerateCdaHeaderElements(
        ClinicalDocument document,
        Staff staff,
        string moOid,
        string? doctorOid)
    {
        return new List<XElement>
        {
            new XElement("{urn:hl7-org:v3}realmCode",
                new XAttribute("code", "RU")
            ),
            new XElement("{urn:hl7-org:v3}typeId",
                new XAttribute("root", "2.16.840.1.113883.1.3"),
                new XAttribute("extension", "POCD_HD000040")
            ),
            new XElement("{urn:hl7-org:v3}templateId",
                new XAttribute("root", "1.2.643.5.1.13.13.11.1520") // Шаблон осмотра врача (Минздрав РФ)
            ),
            new XElement("{urn:hl7-org:v3}id",
                new XAttribute("root", Guid.NewGuid().ToString()),
                new XAttribute("extension", document.Id.ToString())
            ),
            new XElement("{urn:hl7-org:v3}code",
                new XAttribute("code", GetDocumentTypeCode(document.DocumentType)),
                new XAttribute("codeSystem", "1.2.643.5.1.13.13.99.2.241"),
                new XAttribute("codeSystemName", "Классификатор типов документов ЕГИСЗ"),
                new XElement("{urn:hl7-org:v3}displayName", GetDocumentTypeDisplayName(document.DocumentType))
            ),
            new XElement("{urn:hl7-org:v3}title", document.Title),
            new XElement("{urn:hl7-org:v3}effectiveTime",
                new XAttribute("value", document.ExaminationDate.ToString("yyyyMMddHHmmss"))
            ),
            new XElement("{urn:hl7-org:v3}confidentialityCode",
                new XAttribute("code", "N"), // Normal (обычная конфиденциальность)
                new XAttribute("codeSystem", "2.16.840.1.113883.5.25")
            ),
            new XElement("{urn:hl7-org:v3}languageCode",
                new XAttribute("code", "ru-RU")
            ),
            new XElement("{urn:hl7-org:v3}setId",
                new XAttribute("root", document.Id.ToString())
            ),
            new XElement("{urn:hl7-org:v3}versionNumber",
                new XAttribute("value", document.VersionNumber.ToString())
            ),
            // Автор документа (author)
            new XElement("{urn:hl7-org:v3}author",
                new XElement("{urn:hl7-org:v3}time",
                    new XAttribute("value", document.CreatedAt.ToString("yyyyMMddHHmmss"))
                ),
                new XElement("{urn:hl7-org:v3}assignedAuthor",
                    new XElement("{urn:hl7-org:v3}id",
                        new XAttribute("root", OID_DOCTOR),
                        new XAttribute("extension", doctorOid ?? staff.Id.ToString())
                    ),
                    new XElement("{urn:hl7-org:v3}code",
                        new XAttribute("code", GetStaffPositionCode(staff.Position)),
                        new XAttribute("codeSystem", "1.2.643.5.1.13.13.11.1002"),
                        new XAttribute("codeSystemName", "Классификатор должностей медицинских работников"),
                        new XElement("{urn:hl7-org:v3}displayName", staff.Position)
                    ),
                    new XElement("{urn:hl7-org:v3}assignedPerson",
                        new XElement("{urn:hl7-org:v3}name",
                            new XElement("{urn:hl7-org:v3}family", staff.LastName),
                            new XElement("{urn:hl7-org:v3}given", staff.FirstName),
                            !string.IsNullOrEmpty(staff.MiddleName)
                                ? new XElement("{urn:hl7-org:v3}given", staff.MiddleName)
                                : null
                        )
                    ),
                    new XElement("{urn:hl7-org:v3}representedOrganization",
                        new XElement("{urn:hl7-org:v3}id",
                            new XAttribute("root", OID_MO),
                            new XAttribute("extension", moOid)
                        ),
                        new XElement("{urn:hl7-org:v3}name", GetMedicalOrganizationName())
                    )
                )
            ),
            // Хранитель документа (custodian)
            new XElement("{urn:hl7-org:v3}custodian",
                new XElement("{urn:hl7-org:v3}assignedCustodian",
                    new XElement("{urn:hl7-org:v3}representedCustodianOrganization",
                        new XElement("{urn:hl7-org:v3}id",
                            new XAttribute("root", OID_MO),
                            new XAttribute("extension", moOid)
                        ),
                        new XElement("{urn:hl7-org:v3}name", GetMedicalOrganizationName())
                    )
                )
            ),
            // Пациент (recordTarget)
            GenerateCdaRecordTarget(document.Encounter.Patient)
        };
    }

    /// <summary>
    /// Генерация тела CDA R2 (Body) с клиническими данными
    /// </summary>
    private XElement GenerateCdaBody(
        ClinicalDocument document,
        Dictionary<string, object> structuredData,
        List<EncounterDiagnosis> diagnoses,
        Patient patient,
        Dictionary<string, ICD10Code> icd10Dictionary)
    {
        return new XElement("{urn:hl7-org:v3}component",
            new XElement("{urn:hl7-org:v3}structuredBody",

                // Секция: Жалобы и анамнез (Subjective)
                GenerateSubjectiveSection(structuredData, patient),

                // Секция: Объективный осмотр (Objective)
                GenerateObjectiveSection(structuredData, document),

                // Секция: Диагнозы (Assessment)
                GenerateAssessmentSection(diagnoses, document, icd10Dictionary),

                // Секция: План ведения (Plan)
                GeneratePlanSection(structuredData)

            )
        );
    }

    /// <summary>
    /// Генерация секции RecordTarget (пациент)
    /// </summary>
    private XElement GenerateCdaRecordTarget(Patient patient)
    {
        return new XElement("{urn:hl7-org:v3}recordTarget",
            new XElement("{urn:hl7-org:v3}patientRole",
                new XElement("{urn:hl7-org:v3}id",
                    new XAttribute("root", OID_PATIENT),
                    new XAttribute("extension", patient.SNILS ?? patient.Id.ToString())
                ),
                new XElement("{urn:hl7-org:v3}patient",
                    new XElement("{urn:hl7-org:v3}name",
                        new XElement("{urn:hl7-org:v3}family", patient.LastName),
                        new XElement("{urn:hl7-org:v3}given", patient.FirstName),
                        !string.IsNullOrEmpty(patient.MiddleName)
                            ? new XElement("{urn:hl7-org:v3}given", patient.MiddleName)
                            : null
                    ),
                    new XElement("{urn:hl7-org:v3}administrativeGenderCode",
                        new XAttribute("code", patient.Gender == Core.Enums.Gender.Male ? "M" : "F"),
                        new XAttribute("codeSystem", "2.16.840.1.113883.5.1")
                    ),
                    new XElement("{urn:hl7-org:v3}birthTime",
                        new XAttribute("value", patient.DateOfBirth.ToString("yyyyMMdd"))
                    )
                )
            )
        );
    }

    /// <summary>
    /// Генерация секции Subjective (жалобы и анамнез)
    /// </summary>
    private XElement GenerateSubjectiveSection(Dictionary<string, object> structuredData, Patient patient)
    {
        var subjective = structuredData.TryGetValue("subjective", out var subj) 
            ? JsonSerializer.Deserialize<Dictionary<string, object>>(subj?.ToString() ?? "{}") 
            : new Dictionary<string, object>();

        var complaints = subjective.TryGetValue("complaints", out var comp) ? comp?.ToString() : null;
        var anamnesis = subjective.TryGetValue("anamnesis", out var anam) 
            ? JsonSerializer.Deserialize<Dictionary<string, object>>(anam?.ToString() ?? "{}") 
            : new Dictionary<string, object>();

        var anamnesisMorbi = anamnesis.TryGetValue("morbi", out var morbi) ? morbi?.ToString() : null;
        var anamnesisVitae = anamnesis.TryGetValue("vitae", out var vitae) ? vitae?.ToString() : null;

        return new XElement("{urn:hl7-org:v3}component",
            new XElement("{urn:hl7-org:v3}section",
                new XElement("{urn:hl7-org:v3}code",
                    new XAttribute("code", "10154-3"),
                    new XAttribute("codeSystem", "2.16.840.1.113883.6.1"),
                    new XAttribute("codeSystemName", "LOINC"),
                    new XElement("{urn:hl7-org:v3}displayName", "Жалобы и анамнез")
                ),
                new XElement("{urn:hl7-org:v3}title", "Жалобы и анамнез"),
                new XElement("{urn:hl7-org:v3}text",
                    new XElement("{urn:hl7-org:v3}paragraph",
                        !string.IsNullOrEmpty(complaints)
                            ? new XElement("{urn:hl7-org:v3}content", $"Жалобы: {complaints}")
                            : null,
                        !string.IsNullOrEmpty(anamnesisMorbi)
                            ? new XElement("{urn:hl7-org:v3}content", $"Анамнез заболевания: {anamnesisMorbi}")
                            : null,
                        !string.IsNullOrEmpty(anamnesisVitae)
                            ? new XElement("{urn:hl7-org:v3}content", $"Анамнез жизни: {anamnesisVitae}")
                            : null,
                        !string.IsNullOrEmpty(patient.Allergies)
                            ? new XElement("{urn:hl7-org:v3}content", $"Аллергоанамнез: {patient.Allergies}")
                            : null,
                        !string.IsNullOrEmpty(patient.ChronicDiseases)
                            ? new XElement("{urn:hl7-org:v3}content", $"Хронические заболевания: {patient.ChronicDiseases}")
                            : null
                    )
                )
            )
        );
    }

    /// <summary>
    /// Генерация секции Objective (объективный осмотр)
    /// </summary>
    private XElement GenerateObjectiveSection(Dictionary<string, object> structuredData, ClinicalDocument document)
    {
        var objective = structuredData.TryGetValue("objective", out var obj) 
            ? JsonSerializer.Deserialize<Dictionary<string, object>>(obj?.ToString() ?? "{}") 
            : new Dictionary<string, object>();

        var examination = objective.TryGetValue("examination", out var exam) 
            ? JsonSerializer.Deserialize<Dictionary<string, object>>(exam?.ToString() ?? "{}") 
            : new Dictionary<string, object>();

        // Формируем текст осмотра
        var examinationText = new StringBuilder();
        
        if (document.BloodPressureSystolic.HasValue && document.BloodPressureDiastolic.HasValue)
        {
            examinationText.AppendLine($"АД: {document.BloodPressureSystolic}/{document.BloodPressureDiastolic} мм рт.ст. ");
        }
        if (document.HeartRate.HasValue)
        {
            examinationText.AppendLine($"ЧСС: {document.HeartRate} уд/мин. ");
        }
        if (document.Temperature.HasValue)
        {
            examinationText.AppendLine($"Температура: {document.Temperature}°C. ");
        }
        if (document.RespiratoryRate.HasValue)
        {
            examinationText.AppendLine($"ЧДД: {document.RespiratoryRate} в минуту. ");
        }
        if (document.SpO2.HasValue)
        {
            examinationText.AppendLine($"SpO2: {document.SpO2}%. ");
        }

        // Добавляем данные из examination объекта
        foreach (var kvp in examination)
        {
            if (!string.IsNullOrEmpty(kvp.Value?.ToString()))
            {
                examinationText.AppendLine($"{kvp.Key}: {kvp.Value}. ");
            }
        }

        return new XElement("{urn:hl7-org:v3}component",
            new XElement("{urn:hl7-org:v3}section",
                new XElement("{urn:hl7-org:v3}code",
                    new XAttribute("code", "29545-1"),
                    new XAttribute("codeSystem", "2.16.840.1.113883.6.1"),
                    new XAttribute("codeSystemName", "LOINC"),
                    new XElement("{urn:hl7-org:v3}displayName", "Физикальное обследование")
                ),
                new XElement("{urn:hl7-org:v3}title", "Объективный осмотр"),
                new XElement("{urn:hl7-org:v3}text",
                    new XElement("{urn:hl7-org:v3}paragraph",
                        new XElement("{urn:hl7-org:v3}content", examinationText.ToString())
                    )
                )
            )
        );
    }

    /// <summary>
    /// Генерация секции Assessment (диагнозы)
    /// </summary>
    private XElement GenerateAssessmentSection(
        List<EncounterDiagnosis> diagnoses, 
        ClinicalDocument document,
        Dictionary<string, ICD10Code> icd10Dictionary)
    {
        var diagnosisEntries = new List<XElement>();

        // Основной диагноз
        if (!string.IsNullOrEmpty(document.PrimaryDiagnosisICD10))
        {
            diagnosisEntries.Add(
                new XElement("{urn:hl7-org:v3}entry",
                    new XElement("{urn:hl7-org:v3}observation",
                        new XElement("{urn:hl7-org:v3}code",
                            new XAttribute("code", "ASSERTION"),
                            new XAttribute("codeSystem", "2.16.840.1.113883.5.4")
                        ),
                        new XElement("{urn:hl7-org:v3}value",
                            new XAttribute("xsi:type", "CD"),
                            new XAttribute("code", document.PrimaryDiagnosisICD10),
                            new XAttribute("codeSystem", OID_DIAGNOSIS_ICD10),
                            new XAttribute("codeSystemName", "МКБ-10"),
                            new XAttribute("displayName", document.PrimaryDiagnosisDescription ?? document.PrimaryDiagnosisICD10)
                        )
                    )
                )
            );
        }

        // Дополнительные диагнозы
        foreach (var diagnosis in diagnoses)
        {
            var icd10Code = icd10Dictionary.TryGetValue(diagnosis.ICD10Code, out var icd) ? icd : null;
            var description = !string.IsNullOrEmpty(diagnosis.Description) 
                ? diagnosis.Description 
                : (icd10Code?.Description ?? diagnosis.ICD10Code);

            diagnosisEntries.Add(
                new XElement("{urn:hl7-org:v3}entry",
                    new XElement("{urn:hl7-org:v3}observation",
                        new XElement("{urn:hl7-org:v3}code",
                            new XAttribute("code", "ASSERTION"),
                            new XAttribute("codeSystem", "2.16.840.1.113883.5.4")
                        ),
                        new XElement("{urn:hl7-org:v3}value",
                            new XAttribute("xsi:type", "CD"),
                            new XAttribute("code", diagnosis.ICD10Code),
                            new XAttribute("codeSystem", OID_DIAGNOSIS_ICD10),
                            new XAttribute("codeSystemName", "МКБ-10"),
                            new XAttribute("displayName", description)
                        )
                    )
                )
            );
        }

        return new XElement("{urn:hl7-org:v3}component",
            new XElement("{urn:hl7-org:v3}section",
                new XElement("{urn:hl7-org:v3}code",
                    new XAttribute("code", "51848-0"),
                    new XAttribute("codeSystem", "2.16.840.1.113883.6.1"),
                    new XAttribute("codeSystemName", "LOINC"),
                    new XElement("{urn:hl7-org:v3}displayName", "Диагнозы")
                ),
                new XElement("{urn:hl7-org:v3}title", "Диагнозы"),
                new XElement("{urn:hl7-org:v3}text",
                    new XElement("{urn:hl7-org:v3}paragraph",
                        diagnoses.Select(d =>
                        {
                            var icd10Code = icd10Dictionary.TryGetValue(d.ICD10Code, out var icd) ? icd : null;
                            var description = !string.IsNullOrEmpty(d.Description) 
                                ? d.Description 
                                : (icd10Code?.Description ?? d.ICD10Code);
                            return new XElement("{urn:hl7-org:v3}content", 
                                $"{d.ICD10Code}: {description}");
                        })
                    )
                ),
                diagnosisEntries.Count > 0 ? diagnosisEntries.ToArray() : null
            )
        );
    }

    /// <summary>
    /// Генерация секции Plan (план ведения)
    /// </summary>
    private XElement GeneratePlanSection(Dictionary<string, object> structuredData)
    {
        var plan = structuredData.TryGetValue("plan", out var planObj) 
            ? JsonSerializer.Deserialize<Dictionary<string, object>>(planObj?.ToString() ?? "{}") 
            : new Dictionary<string, object>();

        var medications = plan.TryGetValue("medications", out var meds) 
            ? JsonSerializer.Deserialize<List<object>>(meds?.ToString() ?? "[]") 
            : new List<object>();

        var planText = new StringBuilder();
        
        if (medications.Any())
        {
            planText.AppendLine("Назначения:");
            foreach (var med in medications)
            {
                if (med is JsonElement medElement)
                {
                    var drugName = medElement.TryGetProperty("drugName", out var name) ? name.GetString() : null;
                    var dose = medElement.TryGetProperty("dose", out var d) ? d.GetString() : null;
                    var frequency = medElement.TryGetProperty("frequency", out var f) ? f.GetString() : null;
                    
                    if (!string.IsNullOrEmpty(drugName))
                    {
                        planText.AppendLine($"- {drugName}" + 
                            (!string.IsNullOrEmpty(dose) ? $" {dose}" : "") +
                            (!string.IsNullOrEmpty(frequency) ? $" {frequency}" : ""));
                    }
                }
            }
        }

        var followUp = plan.TryGetValue("follow_up", out var follow) ? follow?.ToString() : null;
        if (!string.IsNullOrEmpty(followUp))
        {
            planText.AppendLine($"Рекомендации: {followUp}");
        }

        return new XElement("{urn:hl7-org:v3}component",
            new XElement("{urn:hl7-org:v3}section",
                new XElement("{urn:hl7-org:v3}code",
                    new XAttribute("code", "18776-5"),
                    new XAttribute("codeSystem", "2.16.840.1.113883.6.1"),
                    new XAttribute("codeSystemName", "LOINC"),
                    new XElement("{urn:hl7-org:v3}displayName", "План ведения")
                ),
                new XElement("{urn:hl7-org:v3}title", "План ведения"),
                new XElement("{urn:hl7-org:v3}text",
                    new XElement("{urn:hl7-org:v3}paragraph",
                        new XElement("{urn:hl7-org:v3}content", planText.ToString())
                    )
                )
            )
        );
    }

    /// <summary>
    /// Валидация структуры CDA R2
    /// </summary>
    private bool ValidateCdaR2Structure(XDocument xmlDoc, List<string> errors)
    {
        var isValid = true;

        // Проверяем наличие обязательных элементов
        var root = xmlDoc.Root;
        if (root == null || root.Name != "{urn:hl7-org:v3}ClinicalDocument")
        {
            errors.Add("Отсутствует корневой элемент ClinicalDocument");
            isValid = false;
            return isValid;
        }

        // Проверяем наличие обязательных секций Header
        var requiredHeaderElements = new[] { "realmCode", "typeId", "code", "title", "effectiveTime", "author", "custodian", "recordTarget" };
        foreach (var elementName in requiredHeaderElements)
        {
            var element = root.Element($"{{urn:hl7-org:v3}}{elementName}");
            if (element == null)
            {
                errors.Add($"Отсутствует обязательный элемент Header: {elementName}");
                isValid = false;
            }
        }

        // Проверяем наличие компонента Body
        var component = root.Element("{urn:hl7-org:v3}component");
        if (component == null)
        {
            errors.Add("Отсутствует обязательный компонент Body");
            isValid = false;
        }
        else
        {
            var structuredBody = component.Element("{urn:hl7-org:v3}structuredBody");
            if (structuredBody == null)
            {
                errors.Add("Отсутствует обязательный элемент structuredBody");
                isValid = false;
            }
        }

        return isValid;
    }

    /// <summary>
    /// Валидация XML через XSD схему
    /// </summary>
    private List<string> ValidateAgainstXsdSchema(XDocument xmlDoc, string xsdSchemaPath)
    {
        var errors = new List<string>();

        try
        {
            var schemaSet = new XmlSchemaSet();
            
            // Загружаем XSD схему
            using (var reader = XmlReader.Create(xsdSchemaPath))
            {
                var schema = XmlSchema.Read(reader, (sender, args) =>
                {
                    errors.Add($"Ошибка чтения XSD схемы: {args.Message}");
                });

                if (schema != null)
                {
                    schemaSet.Add(schema);
                    schemaSet.Compile();
                }
            }

            // Валидируем XML документ
            xmlDoc.Validate(schemaSet, (sender, args) =>
            {
                errors.Add($"XSD валидация: {args.Message} (Severity: {args.Severity}, Line: {args.Exception?.LineNumber ?? 0})");
            });
        }
        catch (Exception ex)
        {
            errors.Add($"Ошибка при валидации через XSD схему: {ex.Message}");
        }

        return errors;
    }

    /// <summary>
    /// Валидация бизнес-правил (Schematron-подобные правила Минздрава)
    /// </summary>
    private List<string> ValidateBusinessRules(XDocument xmlDoc)
    {
        var errors = new List<string>();
        var root = xmlDoc.Root;

        if (root == null)
            return errors;

        // Правило 1: Если указан диагноз, должен быть заполнен PrimaryDiagnosisICD10
        var assessmentSection = root.Descendants("{urn:hl7-org:v3}section")
            .FirstOrDefault(s => s.Element("{urn:hl7-org:v3}code")?.Attribute("code")?.Value == "51848-0");

        if (assessmentSection != null)
        {
            var hasDiagnosisEntry = assessmentSection.Descendants("{urn:hl7-org:v3}entry").Any();
            if (hasDiagnosisEntry)
            {
                var primaryDiagnosis = root.Element("{urn:hl7-org:v3}code")?.Element("{urn:hl7-org:v3}displayName");
                if (primaryDiagnosis == null || string.IsNullOrWhiteSpace(primaryDiagnosis.Value))
                {
                    errors.Add("Если указан диагноз в секции Assessment, должен быть заполнен основной диагноз");
                }
            }
        }

        // Правило 2: Автор документа должен иметь OID
        var author = root.Element("{urn:hl7-org:v3}author")?.Element("{urn:hl7-org:v3}assignedAuthor");
        if (author != null)
        {
            var authorId = author.Element("{urn:hl7-org:v3}id");
            if (authorId != null)
            {
                var extension = authorId.Attribute("extension")?.Value;
                if (string.IsNullOrWhiteSpace(extension) || extension == Guid.Empty.ToString())
                {
                    errors.Add("Автор документа должен иметь валидный OID (extension)");
                }
            }
        }

        // Правило 3: Пациент должен иметь СНИЛС или другой идентификатор
        var patientRole = root.Element("{urn:hl7-org:v3}recordTarget")?.Element("{urn:hl7-org:v3}patientRole");
        if (patientRole != null)
        {
            var patientId = patientRole.Element("{urn:hl7-org:v3}id");
            if (patientId != null)
            {
                var extension = patientId.Attribute("extension")?.Value;
                if (string.IsNullOrWhiteSpace(extension) || extension == Guid.Empty.ToString())
                {
                    errors.Add("Пациент должен иметь валидный идентификатор (СНИЛС или другой)");
                }
            }
        }

        // Правило 4: Дата осмотра должна быть в разумных пределах (не в будущем, не старше 5 лет)
        var effectiveTime = root.Element("{urn:hl7-org:v3}effectiveTime");
        if (effectiveTime != null)
        {
            var valueAttr = effectiveTime.Attribute("value")?.Value;
            if (!string.IsNullOrWhiteSpace(valueAttr))
            {
                // Формат: yyyyMMddHHmmss
                if (DateTime.TryParseExact(valueAttr, "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out var examDate))
                {
                    var now = DateTime.UtcNow;
                    if (examDate > now)
                    {
                        errors.Add($"Дата осмотра не может быть в будущем: {examDate:yyyy-MM-dd HH:mm:ss}");
                    }
                    if (examDate < now.AddYears(-5))
                    {
                        errors.Add($"Дата осмотра слишком старая (старше 5 лет): {examDate:yyyy-MM-dd HH:mm:ss}");
                    }
                }
            }
        }

        return errors;
    }

    /// <summary>
    /// Получить код типа документа для CDA R2
    /// </summary>
    private string GetDocumentTypeCode(Core.Enums.ClinicalDocumentType documentType)
    {
        return documentType switch
        {
            Core.Enums.ClinicalDocumentType.SOAPNote => "1", // Протокол осмотра врача (SOAP)
            Core.Enums.ClinicalDocumentType.ProgressNote => "2", // Дневниковая запись
            Core.Enums.ClinicalDocumentType.DischargeSummary => "3", // Выписной эпикриз
            Core.Enums.ClinicalDocumentType.ConsultationNote => "4", // Консультативное заключение
            Core.Enums.ClinicalDocumentType.ProcedureNote => "5", // Протокол процедуры
            Core.Enums.ClinicalDocumentType.LabResult => "6", // Результат лабораторного исследования
            Core.Enums.ClinicalDocumentType.ImagingResult => "7", // Результат инструментального исследования
            _ => "1"
        };
    }

    /// <summary>
    /// Получить отображаемое название типа документа
    /// </summary>
    private string GetDocumentTypeDisplayName(Core.Enums.ClinicalDocumentType documentType)
    {
        return documentType switch
        {
            Core.Enums.ClinicalDocumentType.SOAPNote => "Протокол осмотра врача (SOAP)",
            Core.Enums.ClinicalDocumentType.ProgressNote => "Дневниковая запись",
            Core.Enums.ClinicalDocumentType.DischargeSummary => "Выписной эпикриз",
            Core.Enums.ClinicalDocumentType.ConsultationNote => "Консультативное заключение",
            Core.Enums.ClinicalDocumentType.ProcedureNote => "Протокол процедуры",
            Core.Enums.ClinicalDocumentType.LabResult => "Результат лабораторного исследования",
            Core.Enums.ClinicalDocumentType.ImagingResult => "Результат инструментального исследования",
            _ => "Протокол осмотра врача"
        };
    }

    /// <summary>
    /// Получить код должности для CDA R2
    /// </summary>
    private string GetStaffPositionCode(string? position)
    {
        if (string.IsNullOrEmpty(position))
            return "1"; // Врач

        return position.ToLower() switch
        {
            var p when p.Contains("терапевт") || p.Contains("терапевт") => "1",
            var p when p.Contains("невролог") => "2",
            var p when p.Contains("хирург") => "3",
            var p when p.Contains("реабилитолог") => "4",
            _ => "1"
        };
    }

    /// <summary>
    /// Получить OID медицинской организации из конфигурации
    /// </summary>
    private string GetMedicalOrganizationOid()
    {
        return _configuration?["CDA:MedicalOrganizationOID"] ?? "1.2.643.5.1.13.2.1.1.635";
    }

    /// <summary>
    /// Получить OID врача из Staff entity или конфигурации
    /// </summary>
    private string? GetStaffOid(Staff staff)
    {
        // Приоритет: OID из Staff.FrmrOid > конфигурация > StaffId
        if (!string.IsNullOrEmpty(staff.FrmrOid))
            return staff.FrmrOid;
        
        return _configuration?[$"CDA:Staff:{staff.Id}:OID"] ?? staff.Id.ToString();
    }

    /// <summary>
    /// Получить название медицинской организации из конфигурации
    /// </summary>
    private string GetMedicalOrganizationName()
    {
        return _configuration?["CDA:MedicalOrganizationName"] ?? "Реабилитационный центр";
    }
}

