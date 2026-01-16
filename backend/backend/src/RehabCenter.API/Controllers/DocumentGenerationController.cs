using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;
using System.Text.Json;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/document-generation")]
[Authorize(Policy = "StaffOnly")]
public class DocumentGenerationController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<DocumentGenerationController> _logger;
    private readonly IDocumentExportService _documentExportService;
    private readonly IDigitalSignatureService _digitalSignatureService;

    public DocumentGenerationController(
        RehabCenterDbContext context,
        ILogger<DocumentGenerationController> logger,
        IDocumentExportService documentExportService,
        IDigitalSignatureService digitalSignatureService)
    {
        _context = context;
        _logger = logger;
        _documentExportService = documentExportService;
        _digitalSignatureService = digitalSignatureService;
    }

    [HttpGet("templates")]
    public async Task<IActionResult> GetTemplates([FromQuery] string? category)
    {
        var query = _context.DocumentTemplates
            .Where(t => !t.IsDeleted && t.IsActive)
            .AsQueryable();

        if (!string.IsNullOrEmpty(category))
            query = query.Where(t => t.Category == category);

        var templates = await query
            .OrderBy(t => t.Name)
            .ToListAsync();

        var result = templates.Select(t => new
        {
            t.Id,
            t.Name,
            t.Category,
            t.Description,
            t.TemplateType,
            Version = 1,
            Fields = string.IsNullOrEmpty(t.FieldsJson) 
                ? new List<object>() 
                : JsonSerializer.Deserialize<List<object>>(t.FieldsJson) ?? new List<object>()
        });

        return Ok(result);
    }

    [HttpPost("generate")]
    public async Task<IActionResult> GenerateDocument([FromBody] GenerateDocumentDto dto)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            var template = await _context.DocumentTemplates.FindAsync(dto.TemplateId);
            if (template == null || template.IsDeleted || !template.IsActive)
                return NotFound(new { message = "Шаблон не найден" });

            var patient = dto.PatientId.HasValue 
                ? await _context.Patients.FindAsync(dto.PatientId.Value)
                : null;

            var course = dto.CourseId.HasValue
                ? await _context.RehabilitationCourses
                    .Include(c => c.Patient)
                    .Include(c => c.RehabProgram)
                    .FirstOrDefaultAsync(c => c.Id == dto.CourseId.Value)
                : null;

            // Генерируем содержимое документа
            var generatedContent = await GenerateDocumentContentAsync(template, dto.Data, patient, course);

            // Генерируем номер документа
            var category = template.Category ?? "Документ";
            var documentNumber = await GenerateDocumentNumberAsync(category);

            var generatedDoc = new GeneratedDocument
            {
                TemplateId = template.Id,
                PatientId = dto.PatientId,
                CourseId = dto.CourseId,
                DocumentType = category,
                DocumentNumber = documentNumber,
                DataJson = dto.Data != null ? JsonSerializer.Serialize(dto.Data) : null,
                GeneratedContent = generatedContent,
                IsSigned = false
            };

            _context.GeneratedDocuments.Add(generatedDoc);
            await _context.SaveChangesAsync();

            // Возвращаем созданный документ
            return Ok(new
            {
                id = generatedDoc.Id,
                documentNumber = generatedDoc.DocumentNumber,
                documentType = generatedDoc.DocumentType,
                templateId = generatedDoc.TemplateId,
                patientId = generatedDoc.PatientId,
                courseId = generatedDoc.CourseId,
                isSigned = generatedDoc.IsSigned,
                createdAt = generatedDoc.CreatedAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка генерации документа. TemplateId: {TemplateId}, PatientId: {PatientId}, CourseId: {CourseId}", 
                dto?.TemplateId, dto?.PatientId, dto?.CourseId);
            return StatusCode(500, new { message = "Ошибка при генерации документа", error = ex.Message });
        }
    }

    [HttpGet("generated")]
    public async Task<IActionResult> GetGeneratedDocuments([FromQuery] Guid? patientId, [FromQuery] Guid? courseId)
    {
        try
        {
            var query = _context.GeneratedDocuments
                .Where(gd => !gd.IsDeleted)
                .AsQueryable();

            if (patientId.HasValue)
                query = query.Where(gd => gd.PatientId == patientId.Value);

            if (courseId.HasValue)
                query = query.Where(gd => gd.CourseId == courseId.Value);

            var docs = await query
                .OrderByDescending(gd => gd.CreatedAt)
                .Select(gd => new
                {
                    gd.Id,
                    gd.DocumentNumber,
                    gd.DocumentType,
                    gd.TemplateId,
                    TemplateName = _context.DocumentTemplates
                        .Where(t => t.Id == gd.TemplateId)
                        .Select(t => t.Name)
                        .FirstOrDefault() ?? string.Empty,
                    gd.PatientId,
                    PatientName = gd.PatientId.HasValue 
                        ? _context.Patients
                            .Where(p => p.Id == gd.PatientId)
                            .Select(p => $"{p.LastName} {p.FirstName}".Trim())
                            .FirstOrDefault()
                        : null,
                    gd.CourseId,
                    gd.IsSigned,
                    gd.SignedDate,
                    gd.SignedByStaffId,
                    SignedByStaffName = gd.SignedByStaffId.HasValue
                        ? _context.Staff
                            .Where(s => s.Id == gd.SignedByStaffId)
                            .Select(s => $"{s.LastName} {s.FirstName}".Trim())
                            .FirstOrDefault()
                        : null,
                    gd.CreatedAt
                })
                .ToListAsync();

            var result = docs.Select(d => new
            {
                d.Id,
                d.DocumentNumber,
                d.DocumentType,
                TemplateId = d.TemplateId,
                TemplateName = d.TemplateName,
                PatientId = d.PatientId,
                Patient = d.PatientId.HasValue && !string.IsNullOrEmpty(d.PatientName) 
                    ? new { Id = d.PatientId.Value, Name = d.PatientName } 
                    : null,
                CourseId = d.CourseId,
                d.IsSigned,
                d.SignedDate,
                SignedByStaffId = d.SignedByStaffId,
                SignedByStaff = d.SignedByStaffId.HasValue && !string.IsNullOrEmpty(d.SignedByStaffName)
                    ? new { Id = d.SignedByStaffId.Value, Name = d.SignedByStaffName }
                    : null,
                d.CreatedAt
            });

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении сгенерированных документов", error = ex.Message });
        }
    }

    [HttpGet("generated/{id}")]
    public async Task<IActionResult> GetGeneratedDocument(Guid id)
    {
        var doc = await _context.GeneratedDocuments
            .Include(gd => gd.Template)
            .Include(gd => gd.Patient)
            .Include(gd => gd.SignedByStaff)
            .FirstOrDefaultAsync(gd => gd.Id == id && !gd.IsDeleted);

        if (doc == null)
            return NotFound();

        return Ok(doc);
    }

    [HttpGet("generated/{id}/download")]
    public async Task<IActionResult> DownloadGeneratedDocument(Guid id, [FromQuery] string? format = "html")
    {
        var doc = await _context.GeneratedDocuments
            .Include(gd => gd.Template)
            .Include(gd => gd.Patient)
            .FirstOrDefaultAsync(gd => gd.Id == id && !gd.IsDeleted);

        if (doc == null)
            return NotFound();

        // Если есть связанный файл документа, отдаём его
        if (doc.DocumentFileId.HasValue)
        {
            var documentFile = await _context.Documents.FindAsync(doc.DocumentFileId.Value);
            if (documentFile != null && !documentFile.IsDeleted && System.IO.File.Exists(documentFile.FilePath))
            {
                var fileBytes = await System.IO.File.ReadAllBytesAsync(documentFile.FilePath);
                return File(fileBytes, documentFile.MimeType, documentFile.OriginalFileName ?? $"{doc.DocumentNumber}.pdf");
            }
        }

        // Иначе отдаём сгенерированный HTML контент
        var fileName = $"{doc.DocumentNumber}.html";
        var contentType = format.ToLower() == "pdf" ? "application/pdf" : "text/html";
        
        // Если требуется PDF, можно добавить конвертацию (например, через библиотеку)
        // Конвертируем в PDF если запрошен этот формат
        if (format.ToLower() == "pdf")
        {
            try
            {
                var pdfBytes = await _documentExportService.ConvertHtmlToPdfAsync(doc.GeneratedContent);
                return File(
                    pdfBytes,
                    "application/pdf",
                    fileName.Replace(".html", ".pdf")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка конвертации документа {DocumentId} в PDF", id);
                // В случае ошибки возвращаем HTML
                return File(
                    System.Text.Encoding.UTF8.GetBytes(doc.GeneratedContent),
                    "text/html",
                    fileName
                );
            }
        }

        return File(
            System.Text.Encoding.UTF8.GetBytes(doc.GeneratedContent),
            contentType,
            fileName
        );
    }

    /// <summary>
    /// Обновить содержимое документа (редактирование)
    /// </summary>
    [HttpPut("generated/{id}")]
    public async Task<IActionResult> UpdateDocument(Guid id, [FromBody] UpdateDocumentDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var doc = await _context.GeneratedDocuments.FindAsync(id);
        if (doc == null || doc.IsDeleted)
            return NotFound();

        if (doc.IsSigned)
            return BadRequest(new { message = "Нельзя редактировать подписанный документ. Создайте новую версию." });

        // Сохраняем предыдущую версию для истории
        var previousContent = doc.GeneratedContent;
        var previousDataJson = doc.DataJson;

        // Обновляем содержимое
        if (!string.IsNullOrEmpty(dto.Content))
        {
            doc.GeneratedContent = dto.Content;
        }

        if (dto.Data != null)
        {
            doc.DataJson = JsonSerializer.Serialize(dto.Data);
        }

        doc.UpdatedAt = DateTime.UtcNow;

        // Сохраняем историю изменений (можно создать отдельную таблицу DocumentVersions)
        // Пока сохраняем в комментарии
        await _context.SaveChangesAsync();

        return Ok(doc);
    }

    /// <summary>
    /// Создать новую версию документа на основе существующего
    /// </summary>
    [HttpPost("generated/{id}/version")]
    public async Task<IActionResult> CreateNewVersion(Guid id, [FromBody] CreateVersionDto? dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var originalDoc = await _context.GeneratedDocuments
            .Include(gd => gd.Template)
            .FirstOrDefaultAsync(gd => gd.Id == id && !gd.IsDeleted);

        if (originalDoc == null)
            return NotFound();

        var newDoc = new GeneratedDocument
        {
            TemplateId = originalDoc.TemplateId,
            PatientId = originalDoc.PatientId,
            CourseId = originalDoc.CourseId,
            DocumentType = originalDoc.DocumentType,
            DocumentNumber = await GenerateDocumentNumberAsync(originalDoc.DocumentType),
            DataJson = dto?.Data != null ? JsonSerializer.Serialize(dto.Data) : originalDoc.DataJson,
            GeneratedContent = dto?.Content ?? originalDoc.GeneratedContent,
            IsSigned = false
        };

        _context.GeneratedDocuments.Add(newDoc);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetGeneratedDocument), new { id = newDoc.Id }, newDoc);
    }

    /// <summary>
    /// Получить версии документа
    /// </summary>
    [HttpGet("generated/{id}/versions")]
    public async Task<IActionResult> GetDocumentVersions(Guid id)
    {
        var doc = await _context.GeneratedDocuments
            .Include(gd => gd.Patient)
            .FirstOrDefaultAsync(gd => gd.Id == id && !gd.IsDeleted);

        if (doc == null)
            return NotFound();

        // Ищем все документы того же типа для того же пациента
        var versions = await _context.GeneratedDocuments
            .Where(gd => !gd.IsDeleted && 
                        gd.PatientId == doc.PatientId && 
                        gd.DocumentType == doc.DocumentType &&
                        gd.TemplateId == doc.TemplateId)
            .OrderByDescending(gd => gd.CreatedAt)
            .Select(gd => new
            {
                gd.Id,
                gd.DocumentNumber,
                gd.IsSigned,
                gd.SignedDate,
                gd.CreatedAt,
                gd.UpdatedAt
            })
            .ToListAsync();

        return Ok(versions);
    }

    /// <summary>
    /// Получить предпросмотр документа для печати
    /// </summary>
    [HttpGet("generated/{id}/preview")]
    public async Task<IActionResult> GetDocumentPreview(Guid id)
    {
        var doc = await _context.GeneratedDocuments
            .Include(gd => gd.Template)
            .Include(gd => gd.Patient)
            .Include(gd => gd.Course)
                .ThenInclude(c => c.RehabProgram)
            .FirstOrDefaultAsync(gd => gd.Id == id && !gd.IsDeleted);

        if (doc == null)
            return NotFound();

        // Генерируем HTML для предпросмотра с печатными стилями
        var previewHtml = GeneratePreviewHtml(doc);

        return Content(previewHtml, "text/html");
    }

    /// <summary>
    /// Конвертировать документ в PDF
    /// </summary>
    [HttpGet("generated/{id}/export/pdf")]
    public async Task<IActionResult> ExportToPdf(Guid id)
    {
        var doc = await _context.GeneratedDocuments
            .Include(gd => gd.Template)
            .Include(gd => gd.Patient)
            .FirstOrDefaultAsync(gd => gd.Id == id && !gd.IsDeleted);

        if (doc == null)
            return NotFound();

        try
        {
            // Генерируем PDF из HTML
            var pdfHtml = GeneratePdfHtml(doc);
            var pdfBytes = await _documentExportService.ConvertHtmlToPdfAsync(pdfHtml);
            
            return File(
                pdfBytes,
                "application/pdf",
                $"{doc.DocumentNumber}.pdf"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка экспорта документа {DocumentId} в PDF", id);
            return StatusCode(500, new { error = "Ошибка конвертации документа в PDF" });
        }
    }

    /// <summary>
    /// Конвертировать документ в Word (DOCX)
    /// </summary>
    [HttpGet("generated/{id}/export/docx")]
    public async Task<IActionResult> ExportToDocx(Guid id)
    {
        var doc = await _context.GeneratedDocuments
            .Include(gd => gd.Template)
            .Include(gd => gd.Patient)
            .FirstOrDefaultAsync(gd => gd.Id == id && !gd.IsDeleted);

        if (doc == null)
            return NotFound();

        try
        {
            // Генерируем DOCX из HTML
            var docxBytes = await _documentExportService.ConvertHtmlToDocxAsync(doc.GeneratedContent);
            
            return File(
                docxBytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"{doc.DocumentNumber}.docx"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка экспорта документа {DocumentId} в DOCX", id);
            return StatusCode(500, new { error = "Ошибка конвертации документа в DOCX" });
        }
    }

    /// <summary>
    /// Получить список доступных сертификатов для подписания
    /// </summary>
    [HttpGet("certificates")]
    public async Task<IActionResult> GetCertificates()
    {
        try
        {
            var certificates = await _digitalSignatureService.GetAvailableCertificatesAsync();
            return Ok(certificates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка получения списка сертификатов");
            return StatusCode(500, new { error = "Ошибка получения списка сертификатов" });
        }
    }

    /// <summary>
    /// Проверить подпись документа
    /// </summary>
    [HttpGet("generated/{id}/verify-signature")]
    public async Task<IActionResult> VerifySignature(Guid id)
    {
        var doc = await _context.GeneratedDocuments.FindAsync(id);
        if (doc == null || doc.IsDeleted)
            return NotFound();

        if (!doc.IsSigned || doc.SignedDocumentContent == null)
            return BadRequest(new { message = "Документ не подписан" });

        try
        {
            var verificationResult = await _digitalSignatureService.VerifySignatureAsync(doc.SignedDocumentContent);
            return Ok(verificationResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка проверки подписи документа {DocumentId}", id);
            return StatusCode(500, new { error = "Ошибка проверки подписи" });
        }
    }

    [HttpPost("generated/{id}/sign")]
    public async Task<IActionResult> SignDocument(Guid id, [FromBody] SignDocumentDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId);
        if (staff == null)
            return BadRequest(new { message = "Сотрудник не найден" });

        var doc = await _context.GeneratedDocuments.FindAsync(id);
        if (doc == null || doc.IsDeleted)
            return NotFound();

        if (doc.IsSigned)
            return BadRequest(new { message = "Документ уже подписан" });

        try
        {
            // Получаем сертификат для подписи
            if (string.IsNullOrEmpty(dto.CertificateThumbprint))
            {
                return BadRequest(new { message = "Не указан отпечаток сертификата" });
            }

            // Конвертируем документ в PDF для подписания
            var pdfBytes = await _documentExportService.ConvertHtmlToPdfAsync(doc.GeneratedContent);

            // Подписываем PDF документ
            var signedPdfBytes = await _digitalSignatureService.SignPdfAsync(
                pdfBytes,
                dto.CertificateThumbprint,
                dto.CertificatePassword,
                reason: dto.Reason,
                location: dto.Location);

            // Сохраняем подписанный документ
            doc.IsSigned = true;
            doc.SignedDate = DateTime.UtcNow;
            doc.SignedByStaffId = staff.Id;
            doc.SigningMethod = dto.SigningMethod;
            doc.DigitalSignature = Convert.ToBase64String(signedPdfBytes);
            // Сохраняем подписанный PDF
            doc.SignedDocumentContent = signedPdfBytes;

            await _context.SaveChangesAsync();

            // Проверяем подпись
            var verificationResult = await _digitalSignatureService.VerifySignatureAsync(signedPdfBytes);

            return Ok(new 
            { 
                message = "Документ успешно подписан",
                signedDate = doc.SignedDate,
                signerName = verificationResult.SignerName,
                isValid = verificationResult.IsValid
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подписания документа {DocumentId}", id);
            return StatusCode(500, new { error = $"Ошибка подписания документа: {ex.Message}" });
        }
    }

    private async Task<string> GenerateDocumentContentAsync(
        DocumentTemplate template, 
        Dictionary<string, object>? data, 
        Patient? patient, 
        RehabilitationCourse? course)
    {
        if (template == null)
            throw new ArgumentNullException(nameof(template), "Шаблон не может быть null");
            
        if (string.IsNullOrEmpty(template.TemplateContent))
            throw new ArgumentException("Содержимое шаблона не может быть пустым", nameof(template));

        var content = template.TemplateContent ?? string.Empty;

        // Подстановка стандартных переменных
        if (patient != null)
        {
            var patientName = $"{patient.LastName ?? ""} {patient.FirstName ?? ""} {patient.MiddleName ?? ""}".Trim();
            var birthDate = patient.DateOfBirth != default(DateTime) 
                ? patient.DateOfBirth.ToString("dd.MM.yyyy") 
                : "";
            
            content = content.Replace("{{PatientName}}", patientName);
            content = content.Replace("{{PatientBirthDate}}", birthDate);
            content = content.Replace("{{PatientSNILS}}", patient.SNILS ?? "");
            content = content.Replace("{{PatientPolicy}}", patient.MedicalPolicy ?? "");
        }
        else
        {
            // Заменяем на пустые значения, если пациент не указан
            content = content.Replace("{{PatientName}}", "");
            content = content.Replace("{{PatientBirthDate}}", "");
            content = content.Replace("{{PatientSNILS}}", "");
            content = content.Replace("{{PatientPolicy}}", "");
        }

        if (course != null)
        {
            content = content.Replace("{{CourseStartDate}}", course.StartDate.ToString("dd.MM.yyyy"));
            content = content.Replace("{{CourseEndDate}}", course.EndDate?.ToString("dd.MM.yyyy") ?? "");
            content = content.Replace("{{ProgramName}}", course.RehabProgram?.Name ?? "");
        }
        else
        {
            content = content.Replace("{{CourseStartDate}}", "");
            content = content.Replace("{{CourseEndDate}}", "");
            content = content.Replace("{{ProgramName}}", "");
        }

        // Подстановка кастомных данных
        if (data != null)
        {
            foreach (var item in data)
            {
                var value = item.Value?.ToString() ?? "";
                content = content.Replace($"{{{{{item.Key}}}}}", value);
            }
        }

        // Дата генерации
        content = content.Replace("{{GeneratedDate}}", DateTime.UtcNow.ToString("dd.MM.yyyy"));
        content = content.Replace("{{GeneratedTime}}", DateTime.UtcNow.ToString("dd.MM.yyyy HH:mm"));

        return await Task.FromResult(content);
    }

    private string GenerateDigitalSignature(GeneratedDocument doc, Staff staff, SignDocumentDto dto)
    {
        // TODO: Интеграция с реальным сервисом ЭП (КриптоПро, КриптоАРМ и т.д.)
        // Для демо - простая хеш-подпись
        var signatureData = $"{doc.Id}|{doc.DocumentNumber}|{staff.Id}|{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss}|{dto.SigningMethod}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(signatureData);
        var hash = System.Security.Cryptography.SHA256.HashData(bytes);
        return Convert.ToBase64String(hash);
    }

    private async Task<string> GenerateDocumentNumberAsync(string category)
    {
        var prefix = category switch
        {
            "Справка" => "SPR",
            "Выписка" => "VYP",
            "Отчёт" => "RPT",
            _ => "DOC"
        };

        var year = DateTime.UtcNow.Year;
        var lastDoc = await _context.GeneratedDocuments
            .Where(d => d.DocumentNumber.StartsWith($"{prefix}-{year}-"))
            .OrderByDescending(d => d.DocumentNumber)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastDoc != null)
        {
            var parts = lastDoc.DocumentNumber.Split('-');
            if (parts.Length >= 3 && int.TryParse(parts[2], out var lastNum))
            {
                nextNumber = lastNum + 1;
            }
        }

        return $"{prefix}-{year}-{nextNumber:D6}";
    }

    private string GeneratePreviewHtml(GeneratedDocument doc)
    {
        var html = $@"
<!DOCTYPE html>
<html lang=""ru"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Предпросмотр - {doc.DocumentNumber}</title>
    <style>
        @media print {{
            body {{ margin: 0; padding: 20px; }}
            .no-print {{ display: none !important; }}
        }}
        body {{
            font-family: 'Times New Roman', serif;
            font-size: 12pt;
            line-height: 1.5;
            max-width: 210mm;
            margin: 0 auto;
            padding: 20px;
            background: white;
        }}
        .header {{
            text-align: center;
            margin-bottom: 30px;
            border-bottom: 2px solid #000;
            padding-bottom: 10px;
        }}
        .content {{
            text-align: justify;
        }}
        .footer {{
            margin-top: 40px;
            border-top: 1px solid #000;
            padding-top: 10px;
            display: flex;
            justify-content: space-between;
        }}
        .signature {{
            margin-top: 30px;
            display: flex;
            justify-content: space-between;
        }}
    </style>
</head>
<body>
    <div class=""header"">
        <h2>{doc.DocumentType}</h2>
        <p>Номер: {doc.DocumentNumber}</p>
    </div>
    <div class=""content"">
        {doc.GeneratedContent}
    </div>
    {GenerateSignatureSection(doc)}
    <div class=""footer"">
        <span>Дата: {doc.CreatedAt:dd.MM.yyyy HH:mm}</span>
        {(!string.IsNullOrEmpty(doc.DigitalSignature) ? $"<span>Подпись: {doc.DigitalSignature.Substring(0, Math.Min(16, doc.DigitalSignature.Length))}...</span>" : "")}
    </div>
</body>
</html>";

        return html;
    }

    private string GeneratePdfHtml(GeneratedDocument doc)
    {
        // Аналогично GeneratePreviewHtml, но с оптимизацией для PDF
        return GeneratePreviewHtml(doc);
    }

    private string GenerateSignatureSection(GeneratedDocument doc)
    {
        if (!doc.IsSigned)
            return "";

        var staffName = doc.SignedByStaff != null 
            ? $"{doc.SignedByStaff.LastName} {doc.SignedByStaff.FirstName} {doc.SignedByStaff.MiddleName ?? ""}".Trim()
            : "Не указано";
        var position = doc.SignedByStaff?.Position ?? "";

        return $@"
    <div class=""signature"">
        <div>
            <p>Подпись: _________________</p>
            <p>{staffName}</p>
            {(!string.IsNullOrEmpty(position) ? $"<p>{position}</p>" : "")}
        </div>
        <div>
            <p>Дата подписания: {doc.SignedDate?.ToString("dd.MM.yyyy") ?? ""}</p>
        </div>
    </div>";
    }

    private string ConvertHtmlToDocx(string htmlContent)
    {
        // Простая конвертация HTML в текстовый формат для DOCX
        // TODO: Использовать библиотеку DocumentFormat.OpenXml для создания реального DOCX
        var text = System.Text.RegularExpressions.Regex.Replace(htmlContent, "<.*?>", "");
        return text;
    }
}

public class GenerateDocumentDto
{
    public Guid TemplateId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? CourseId { get; set; }
    public Dictionary<string, object>? Data { get; set; }
}

public class SignDocumentDto
{
    public string SigningMethod { get; set; } = "Digital"; // Digital, Qualified, Enhanced
    public string CertificateThumbprint { get; set; } = string.Empty;
    public string? CertificatePassword { get; set; }
    public string? Reason { get; set; }
    public string? Location { get; set; }
    public string? CertificateInfo { get; set; }
}

public class UpdateDocumentDto
{
    public string? Content { get; set; }
    public Dictionary<string, object>? Data { get; set; }
}

public class CreateVersionDto
{
    public string? Content { get; set; }
    public Dictionary<string, object>? Data { get; set; }
}

