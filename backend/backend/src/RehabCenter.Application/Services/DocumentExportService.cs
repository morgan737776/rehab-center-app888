using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QDoc = QuestPDF.Fluent;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для экспорта документов в различные форматы
/// </summary>
public class DocumentExportService : IDocumentExportService
{
    private readonly ILogger<DocumentExportService> _logger;

    public DocumentExportService(ILogger<DocumentExportService> logger)
    {
        _logger = logger;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(htmlContent))
            {
                _logger.LogWarning("HTML контент пустой");
                htmlContent = "<html><body><p>Документ не содержит данных для экспорта.</p></body></html>";
            }

            // Используем более надежный метод извлечения текста
            var plainText = ExtractAllTextFromHtml(htmlContent);
            
            // Если текст все еще пустой, пробуем простой метод
            if (string.IsNullOrWhiteSpace(plainText) || plainText.Trim().Length < 10)
            {
                plainText = StripHtmlTags(htmlContent);
            }
            
            // Если и это не помогло, используем структурированный метод
            if (string.IsNullOrWhiteSpace(plainText) || plainText.Trim().Length < 10)
            {
                plainText = ExtractTextFromHtml(htmlContent);
            }
            
            if (string.IsNullOrWhiteSpace(plainText) || plainText.Trim().Length < 10)
            {
                _logger.LogWarning("Не удалось извлечь текст из HTML. Размер HTML: {HtmlLength}, первые 500 символов HTML: {HtmlPreview}", 
                    htmlContent?.Length ?? 0, 
                    htmlContent?.Length > 500 ? htmlContent.Substring(0, 500) : htmlContent);
                plainText = "Документ не содержит данных для экспорта.";
            }
            
            var document = QDoc.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(20);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Times New Roman"));

                    page.Content()
                        .PaddingVertical(10)
                        .Column(column =>
                        {
                            column.Spacing(8);
                            
                            // Разбиваем текст на строки
                            var lines = plainText.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
                            foreach (var line in lines)
                            {
                                var trimmedLine = line.Trim();
                                if (string.IsNullOrWhiteSpace(trimmedLine))
                                {
                                    continue; // Пропускаем пустые строки, spacing уже настроен
                                }
                                
                                // Обрабатываем заголовки
                                if (trimmedLine.StartsWith("# "))
                                {
                                    column.Item()
                                        .Text(trimmedLine.Substring(2).Trim())
                                        .FontSize(18)
                                        .Bold();
                                }
                                else if (trimmedLine.StartsWith("## "))
                                {
                                    column.Item()
                                        .Text(trimmedLine.Substring(3).Trim())
                                        .FontSize(16)
                                        .Bold();
                                }
                                else if (trimmedLine.StartsWith("### "))
                                {
                                    column.Item()
                                        .Text(trimmedLine.Substring(4).Trim())
                                        .FontSize(14)
                                        .Bold();
                                }
                                else
                                {
                                    // Обычный текст
                                    column.Item().Text(trimmedLine);
                                }
                            }
                        });
                });
            });

            var pdfBytes = document.GeneratePdf();
            
            _logger.LogInformation("Успешно конвертирован HTML в PDF, размер PDF: {PdfSize} байт, размер HTML: {HtmlSize} байт, извлечено символов: {CharCount}, первые 200 символов текста: {Preview}", 
                pdfBytes.Length, htmlContent?.Length ?? 0, plainText.Length, plainText.Length > 200 ? plainText.Substring(0, 200) : plainText);
            return await Task.FromResult(pdfBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка конвертации HTML в PDF");
            throw;
        }
    }
    
    /// <summary>
    /// Извлечь структурированный текст из HTML с сохранением структуры
    /// </summary>
    private string ExtractTextFromHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;

        var result = new StringBuilder();
        var lines = html.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        bool inTable = false;
        bool inTableCell = false;
        
        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            
            // Обрабатываем начало таблицы
            if (trimmedLine.Contains("<table"))
            {
                inTable = true;
                continue;
            }
            
            if (trimmedLine.Contains("</table"))
            {
                inTable = false;
                result.AppendLine(); // Разрыв после таблицы
                continue;
            }
            
            // Обрабатываем заголовки
            if (trimmedLine.Contains("<h1>") && trimmedLine.Contains("</h1>"))
            {
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.AppendLine($"# {text}");
                    result.AppendLine();
                }
            }
            else if (trimmedLine.Contains("<h2>") && trimmedLine.Contains("</h2>"))
            {
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.AppendLine($"## {text}");
                    result.AppendLine();
                }
            }
            else if (trimmedLine.Contains("<h3>") && trimmedLine.Contains("</h3>"))
            {
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.AppendLine($"### {text}");
                    result.AppendLine();
                }
            }
            // Обрабатываем таблицы
            else if (inTable && (trimmedLine.Contains("<th>") || trimmedLine.Contains("<td>")))
            {
                inTableCell = true;
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.Append(text.Trim() + " | "); // Разделитель для таблиц
                }
                if (trimmedLine.Contains("</th>") || trimmedLine.Contains("</td>"))
                {
                    inTableCell = false;
                }
            }
            // Обрабатываем div, p, span с классом soap-content или soap-label
            else if (trimmedLine.Contains("soap-content") || trimmedLine.Contains("soap-label"))
            {
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.AppendLine(text);
                }
            }
            // Обрабатываем другие div, p
            else if (trimmedLine.StartsWith("<div") || trimmedLine.StartsWith("<p") || 
                     trimmedLine.StartsWith("</div") || trimmedLine.StartsWith("</p"))
            {
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.AppendLine(text);
                }
            }
            // Обрабатываем обычный текст
            else if (!string.IsNullOrWhiteSpace(trimmedLine) && 
                     !trimmedLine.StartsWith("<") && 
                     !trimmedLine.StartsWith("</") &&
                     !inTableCell)
            {
                result.AppendLine(trimmedLine);
            }
            
            // Если закончилась ячейка таблицы, добавляем перенос строки
            if (inTable && !inTableCell && trimmedLine.Contains("</tr>"))
            {
                result.AppendLine();
            }
        }
        
        return result.ToString();
    }

    /// <summary>
    /// Извлечь весь текст из HTML более агрессивным способом
    /// </summary>
    private string ExtractAllTextFromHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;

        try
        {
            // Удаляем все скрипты и стили
            var cleaned = System.Text.RegularExpressions.Regex.Replace(html, @"<script[^>]*>.*?</script>", "", System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"<style[^>]*>.*?</style>", "", System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            // Заменяем блочные теги на переносы строк перед удалением
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"</(h[1-6]|p|div|li|tr|td|th|table)>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"<(br|hr)[^>]*/?>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            // Заменяем открывающие теги таблиц и строк
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"<(table|tr)[^>]*>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            // Удаляем все остальные HTML теги
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"<[^>]+>", " ", System.Text.RegularExpressions.RegexOptions.Multiline);
            
            // Декодируем HTML entities (важно делать это после удаления тегов)
            cleaned = System.Net.WebUtility.HtmlDecode(cleaned);
            
            // Нормализуем пробелы - сначала множественные пробелы
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"[ \t]+", " ");
            // Затем множественные переносы строк
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\n\s*\n\s*\n+", "\n\n");
            // Убираем пробелы в начале и конце строк
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\n[ \t]+", "\n");
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"[ \t]+\n", "\n");
            
            return cleaned.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при извлечении текста из HTML");
            // Fallback - простое удаление тегов
            return StripHtmlTags(html);
        }
    }

    public async Task<byte[]> ConvertHtmlToDocxAsync(string htmlContent, CancellationToken cancellationToken = default)
    {
        string structuredText = string.Empty;
        try
        {
            // Извлекаем структурированный текст из HTML (до блока using, чтобы использовать в логах)
            structuredText = ExtractTextFromHtml(htmlContent);
            
            if (string.IsNullOrWhiteSpace(structuredText))
            {
                structuredText = StripHtmlTags(htmlContent);
            }
            
            if (string.IsNullOrWhiteSpace(structuredText))
            {
                structuredText = "Документ не содержит данных для экспорта.";
            }

            // Используем DocumentFormat.OpenXml для создания DOCX
            using var stream = new MemoryStream();
            using (var wordDocument = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
            {
                var mainPart = wordDocument.AddMainDocumentPart();
                mainPart.Document = new DocumentFormat.OpenXml.Wordprocessing.Document();

                var body = new Body();
                
                // Разбиваем на строки для сохранения структуры (structuredText уже определен выше)
                var lines = structuredText.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
                
                // Настройка шрифта по умолчанию для поддержки русских символов
                var defaultRunProperties = new RunProperties();
                defaultRunProperties.Append(new RunFonts 
                { 
                    Ascii = "Times New Roman", 
                    HighAnsi = "Times New Roman", 
                    EastAsia = "Times New Roman",
                    ComplexScript = "Times New Roman"
                });
                defaultRunProperties.Append(new FontSize { Val = "24" }); // 12pt
                
                foreach (var line in lines)
                {
                    var trimmedLine = line.Trim();
                    
                    if (string.IsNullOrWhiteSpace(trimmedLine))
                    {
                        body.Append(new Paragraph()); // Пустой параграф для разрыва
                        continue;
                    }
                    
                    var paragraph = new Paragraph();
                    var run = new Run();
                    RunProperties runProps;
                    
                    // Обрабатываем заголовки
                    if (trimmedLine.StartsWith("# "))
                    {
                        runProps = new RunProperties();
                        runProps.Append(new RunFonts 
                        { 
                            Ascii = "Times New Roman", 
                            HighAnsi = "Times New Roman"
                        });
                        runProps.Append(new FontSize { Val = "36" }); // 18pt
                        runProps.Append(new Bold());
                        run.Append(runProps);
                        run.Append(new Text(trimmedLine.Substring(2).Trim()));
                    }
                    else if (trimmedLine.StartsWith("## "))
                    {
                        runProps = new RunProperties();
                        runProps.Append(new RunFonts 
                        { 
                            Ascii = "Times New Roman", 
                            HighAnsi = "Times New Roman"
                        });
                        runProps.Append(new FontSize { Val = "32" }); // 16pt
                        runProps.Append(new Bold());
                        run.Append(runProps);
                        run.Append(new Text(trimmedLine.Substring(3).Trim()));
                    }
                    else if (trimmedLine.StartsWith("### "))
                    {
                        runProps = new RunProperties();
                        runProps.Append(new RunFonts 
                        { 
                            Ascii = "Times New Roman", 
                            HighAnsi = "Times New Roman"
                        });
                        runProps.Append(new FontSize { Val = "28" }); // 14pt
                        runProps.Append(new Bold());
                        run.Append(runProps);
                        run.Append(new Text(trimmedLine.Substring(4).Trim()));
                    }
                    else
                    {
                        // Обычный текст - создаем новый RunProperties с теми же настройками
                        var textRunProps = new RunProperties();
                        textRunProps.Append(new RunFonts 
                        { 
                            Ascii = "Times New Roman", 
                            HighAnsi = "Times New Roman", 
                            EastAsia = "Times New Roman",
                            ComplexScript = "Times New Roman"
                        });
                        textRunProps.Append(new FontSize { Val = "24" }); // 12pt
                        run.Append(textRunProps);
                        run.Append(new Text(trimmedLine));
                    }
                    
                    paragraph.Append(run);
                    body.Append(paragraph);
                }

                mainPart.Document.Append(body);
                mainPart.Document.Save();
            }

            var docxBytes = stream.ToArray();
            _logger.LogInformation("Успешно конвертирован HTML в DOCX, размер: {Size} байт, извлечено символов: {CharCount}", 
                docxBytes.Length, structuredText?.Length ?? 0);

            return await Task.FromResult(docxBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка конвертации HTML в DOCX: {Message}, StackTrace: {StackTrace}", 
                ex.Message, ex.StackTrace);
            throw;
        }
    }

    public async Task<byte[]> ConvertHtmlToRtfAsync(string htmlContent, CancellationToken cancellationToken = default)
    {
        try
        {
            // RTF - простой формат, конвертируем HTML в RTF
            var rtfContent = ConvertHtmlToRtf(htmlContent);
            var rtfBytes = Encoding.UTF8.GetBytes(rtfContent);

            _logger.LogInformation("Успешно конвертирован HTML в RTF, размер: {Size} байт", rtfBytes.Length);

            return await Task.FromResult(rtfBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка конвертации HTML в RTF");
            throw;
        }
    }

    /// <summary>
    /// Удалить HTML теги из текста
    /// </summary>
    private string StripHtmlTags(string html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;

        // Простое удаление HTML тегов
        var result = System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", " ");
        // Декодируем HTML entities
        result = System.Net.WebUtility.HtmlDecode(result);
        result = System.Text.RegularExpressions.Regex.Replace(result, @"\s+", " ");
        
        return result.Trim();
    }
    
    /// <summary>
    /// Извлечь структурированный текст из HTML с сохранением структуры для PDF
    /// </summary>
    private string ExtractStructuredTextForPdf(string html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;

        var result = new StringBuilder();
        var lines = html.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        bool inTable = false;
        
        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            
            // Обрабатываем заголовки
            if (trimmedLine.StartsWith("<h1>") || trimmedLine.Contains("<h1>"))
            {
                var text = StripHtmlTags(trimmedLine);
                result.AppendLine($"\n{text}\n");
                result.AppendLine(new string('=', 50));
            }
            else if (trimmedLine.StartsWith("<h2>") || trimmedLine.Contains("<h2>"))
            {
                var text = StripHtmlTags(trimmedLine);
                result.AppendLine($"\n{text}\n");
                result.AppendLine(new string('-', 50));
            }
            else if (trimmedLine.StartsWith("<h3>") || trimmedLine.Contains("<h3>"))
            {
                var text = StripHtmlTags(trimmedLine);
                result.AppendLine($"\n{text}\n");
            }
            else if (trimmedLine.StartsWith("<table"))
            {
                inTable = true;
            }
            else if (trimmedLine.StartsWith("</table"))
            {
                inTable = false;
                result.AppendLine();
            }
            else if (inTable && (trimmedLine.Contains("<th>") || trimmedLine.Contains("<td>")))
            {
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.AppendLine(text);
                }
            }
            else if (!string.IsNullOrWhiteSpace(trimmedLine) && 
                     (trimmedLine.StartsWith("<div") || trimmedLine.StartsWith("<p") || 
                      trimmedLine.StartsWith("<span") || trimmedLine.StartsWith("</div") || 
                      trimmedLine.StartsWith("</p")))
            {
                var text = StripHtmlTags(trimmedLine);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.AppendLine(text);
                }
            }
            else if (!string.IsNullOrWhiteSpace(trimmedLine) && !trimmedLine.StartsWith("<"))
            {
                result.AppendLine(trimmedLine);
            }
        }
        
        return result.ToString();
    }

    /// <summary>
    /// Конвертировать HTML в RTF формат
    /// </summary>
    private string ConvertHtmlToRtf(string html)
    {
        var plainText = StripHtmlTags(html);
        
        // RTF заголовок
        var rtf = new StringBuilder();
        rtf.AppendLine(@"{\rtf1\ansi\deff0");
        rtf.AppendLine(@"{\fonttbl{\f0 Times New Roman;}}");
        rtf.AppendLine(@"\f0\fs24");

        // Экранируем специальные символы RTF
        plainText = plainText
            .Replace("\\", "\\\\")
            .Replace("{", "\\{")
            .Replace("}", "\\}");

        // Разбиваем на параграфы
        var paragraphs = plainText.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var paragraph in paragraphs)
        {
            if (!string.IsNullOrWhiteSpace(paragraph))
            {
                rtf.AppendLine(paragraph);
                rtf.AppendLine(@"\par");
            }
        }

        rtf.AppendLine("}");

        return rtf.ToString();
    }
}

