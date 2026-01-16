using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text;
using System.Text.Json;

namespace RehabCenter.Application.Services;

public interface IReportExportService
{
    Task<byte[]> ExportToExcelAsync(string reportType, object reportData, DateTime? startDate, DateTime? endDate);
    Task<byte[]> ExportToPdfAsync(string reportType, object reportData, DateTime? startDate, DateTime? endDate);
}

public class ReportExportService : IReportExportService
{
    public Task<byte[]> ExportToExcelAsync(string reportType, object reportData, DateTime? startDate, DateTime? endDate)
    {
        using var workbook = new XLWorkbook();
        
        var worksheet = workbook.Worksheets.Add("Отчет");
        
        // Заголовок
        var titleCell = worksheet.Cell(1, 1);
        titleCell.Value = GetReportTitle(reportType);
        titleCell.Style.Font.FontSize = 16;
        titleCell.Style.Font.Bold = true;
        
        var periodCell = worksheet.Cell(2, 1);
        if (startDate.HasValue && endDate.HasValue)
        {
            periodCell.Value = $"Период: {startDate.Value:dd.MM.yyyy} - {endDate.Value:dd.MM.yyyy}";
        }
        else
        {
            periodCell.Value = $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}";
        }
        
        int currentRow = 4;
        
        // Экспорт данных в зависимости от типа отчета
        switch (reportType.ToLower())
        {
            case "inpatient":
                currentRow = ExportInpatientData(worksheet, reportData, currentRow);
                break;
            case "mobile-rehab":
                currentRow = ExportMobileRehabData(worksheet, reportData, currentRow);
                break;
            case "patients":
                currentRow = ExportPatientsData(worksheet, reportData, currentRow);
                break;
            case "staff":
                currentRow = ExportStaffData(worksheet, reportData, currentRow);
                break;
            case "equipment":
                currentRow = ExportEquipmentData(worksheet, reportData, currentRow);
                break;
            default:
                currentRow = ExportGenericData(worksheet, reportData, currentRow);
                break;
        }
        
        // Автоподгонка ширины столбцов
        worksheet.Columns().AdjustToContents();
        
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return Task.FromResult(stream.ToArray());
    }
    
    public Task<byte[]> ExportToPdfAsync(string reportType, object reportData, DateTime? startDate, DateTime? endDate)
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));
                
                page.Header()
                    .AlignCenter()
                    .Text(GetReportTitle(reportType))
                    .FontSize(16)
                    .Bold();
                
                page.Content()
                    .Column(column =>
                    {
                        column.Item().Text(GetPeriodText(startDate, endDate)).FontSize(10);
                        column.Item().PaddingVertical(10);
                        
                        // Экспорт данных
                        var contentContainer = column.Item();
                        ExportDataToPdf(contentContainer, reportType, reportData);
                    });
                
                page.Footer()
                    .AlignCenter()
                    .Row(row =>
                    {
                        row.AutoItem().Text(text =>
                        {
                            text.Span("Страница ");
                            text.CurrentPageNumber();
                            text.Span(" из ");
                            text.TotalPages();
                            text.Span($" | Сформировано: {DateTime.Now:dd.MM.yyyy HH:mm}");
                        });
                    });
            });
        });
        
        using var stream = new MemoryStream();
        document.GeneratePdf(stream);
        return Task.FromResult(stream.ToArray());
    }
    
    private string GetReportTitle(string reportType)
    {
        return reportType.ToLower() switch
        {
            "inpatient" => "Отчет по стационару",
            "mobile-rehab" => "Отчет по мобильной реабилитации",
            "patients" => "Отчет по пациентам",
            "staff" => "Отчет по сотрудникам",
            "equipment" => "Отчет по оборудованию",
            _ => "Отчет"
        };
    }
    
    private string GetPeriodText(DateTime? startDate, DateTime? endDate)
    {
        if (startDate.HasValue && endDate.HasValue)
        {
            return $"Период: {startDate.Value:dd.MM.yyyy} - {endDate.Value:dd.MM.yyyy}";
        }
        return $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}";
    }
    
    private int ExportInpatientData(IXLWorksheet worksheet, object reportData, int startRow)
    {
        var json = JsonSerializer.Serialize(reportData);
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        
        // Экспорт основной статистики
        int row = startRow;
        worksheet.Cell(row, 1).Value = "Показатель";
        worksheet.Cell(row, 2).Value = "Значение";
        var headerRange = worksheet.Range(row, 1, row, 2);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        row++;
        
        if (data.TryGetProperty("currentOccupancy", out var occupancy))
        {
            worksheet.Cell(row, 1).Value = "Текущая занятость";
            worksheet.Cell(row, 2).Value = occupancy.GetInt32();
            row++;
        }
        
        if (data.TryGetProperty("averageLengthOfStay", out var avgStay))
        {
            worksheet.Cell(row, 1).Value = "Средний срок пребывания (дней)";
            worksheet.Cell(row, 2).Value = avgStay.GetDouble();
            row++;
        }
        
        if (data.TryGetProperty("bedTurnover", out var turnover))
        {
            worksheet.Cell(row, 1).Value = "Оборот коек";
            worksheet.Cell(row, 2).Value = turnover.GetDouble();
            row++;
        }
        
        row++;
        
        // Экспорт статистики по палатам
        if (data.TryGetProperty("byWard", out var byWard))
        {
            worksheet.Cell(row, 1).Value = "Палата";
            worksheet.Cell(row, 2).Value = "Заселения";
            worksheet.Cell(row, 3).Value = "Средний срок пребывания";
            headerRange = worksheet.Range(row, 1, row, 3);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            row++;
            
            foreach (var ward in byWard.EnumerateArray())
            {
                worksheet.Cell(row, 1).Value = ward.GetProperty("wardName").GetString();
                worksheet.Cell(row, 2).Value = ward.GetProperty("totalAdmissions").GetInt32();
                worksheet.Cell(row, 3).Value = ward.GetProperty("averageLengthOfStay").GetDouble();
                row++;
            }
        }
        
        return row;
    }
    
    private int ExportMobileRehabData(IXLWorksheet worksheet, object reportData, int startRow)
    {
        var json = JsonSerializer.Serialize(reportData);
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        
        int row = startRow;
        worksheet.Cell(row, 1).Value = "Показатель";
        worksheet.Cell(row, 2).Value = "Значение";
        var headerRange = worksheet.Range(row, 1, row, 2);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        row++;
        
        if (data.TryGetProperty("totalVisits", out var totalVisits))
        {
            worksheet.Cell(row, 1).Value = "Всего выездов";
            worksheet.Cell(row, 2).Value = totalVisits.GetInt32();
            row++;
        }
        
        if (data.TryGetProperty("completedVisits", out var completedVisits))
        {
            worksheet.Cell(row, 1).Value = "Завершено";
            worksheet.Cell(row, 2).Value = completedVisits.GetInt32();
            row++;
        }
        
        return row;
    }
    
    private int ExportPatientsData(IXLWorksheet worksheet, object reportData, int startRow)
    {
        var json = JsonSerializer.Serialize(reportData);
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        
        int row = startRow;
        worksheet.Cell(row, 1).Value = "Показатель";
        worksheet.Cell(row, 2).Value = "Значение";
        var headerRange = worksheet.Range(row, 1, row, 2);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        row++;
        
        if (data.TryGetProperty("totalPatients", out var totalPatients))
        {
            worksheet.Cell(row, 1).Value = "Всего пациентов";
            worksheet.Cell(row, 2).Value = totalPatients.GetInt32();
            row++;
        }
        
        if (data.TryGetProperty("activeCourses", out var activeCourses))
        {
            worksheet.Cell(row, 1).Value = "Активных курсов";
            worksheet.Cell(row, 2).Value = activeCourses.GetInt32();
            row++;
        }
        
        if (data.TryGetProperty("completedCourses", out var completedCourses))
        {
            worksheet.Cell(row, 1).Value = "Завершенных курсов";
            worksheet.Cell(row, 2).Value = completedCourses.GetInt32();
            row++;
        }
        
        return row;
    }
    
    private int ExportStaffData(IXLWorksheet worksheet, object reportData, int startRow)
    {
        var json = JsonSerializer.Serialize(reportData);
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        
        int row = startRow;
        worksheet.Cell(row, 1).Value = "Показатель";
        worksheet.Cell(row, 2).Value = "Значение";
        var headerRange = worksheet.Range(row, 1, row, 2);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        row++;
        
        // Экспорт данных по сотрудникам
        if (data.TryGetProperty("workload", out var workload))
        {
            worksheet.Cell(row, 1).Value = "Сотрудник";
            worksheet.Cell(row, 2).Value = "Должность";
            worksheet.Cell(row, 3).Value = "Всего назначений";
            worksheet.Cell(row, 4).Value = "Выполнено";
            worksheet.Cell(row, 5).Value = "Отработано часов";
            headerRange = worksheet.Range(row, 1, row, 5);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            row++;
            
            foreach (var staff in workload.EnumerateArray())
            {
                worksheet.Cell(row, 1).Value = staff.GetProperty("staffName").GetString();
                worksheet.Cell(row, 2).Value = staff.GetProperty("position").GetString();
                worksheet.Cell(row, 3).Value = staff.GetProperty("totalAppointments").GetInt32();
                worksheet.Cell(row, 4).Value = staff.GetProperty("completedAppointments").GetInt32();
                worksheet.Cell(row, 5).Value = staff.GetProperty("totalHours").GetDouble();
                row++;
            }
        }
        
        return row;
    }
    
    private int ExportEquipmentData(IXLWorksheet worksheet, object reportData, int startRow)
    {
        var json = JsonSerializer.Serialize(reportData);
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        
        int row = startRow;
        
        // Экспорт использования оборудования
        if (data.TryGetProperty("equipmentUsage", out var usage))
        {
            worksheet.Cell(row, 1).Value = "Оборудование";
            worksheet.Cell(row, 2).Value = "Использований";
            worksheet.Cell(row, 3).Value = "Часов использования";
            worksheet.Cell(row, 4).Value = "Процент использования";
            var headerRange = worksheet.Range(row, 1, row, 4);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            row++;
            
            foreach (var item in usage.EnumerateArray())
            {
                worksheet.Cell(row, 1).Value = item.GetProperty("resourceName").GetString();
                worksheet.Cell(row, 2).Value = item.GetProperty("usageCount").GetInt32();
                worksheet.Cell(row, 3).Value = item.GetProperty("totalHours").GetDouble();
                worksheet.Cell(row, 4).Value = item.GetProperty("usagePercentage").GetDouble();
                row++;
            }
        }
        
        return row;
    }
    
    private int ExportGenericData(IXLWorksheet worksheet, object reportData, int startRow)
    {
        var json = JsonSerializer.Serialize(reportData);
        worksheet.Cell(startRow, 1).Value = "Данные";
        worksheet.Cell(startRow, 2).Value = json;
        return startRow + 1;
    }
    
    private void ExportDataToPdf(IContainer container, string reportType, object reportData)
    {
        var json = JsonSerializer.Serialize(reportData);
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });
            
            table.Header(header =>
            {
                header.Cell().Element(CellStyle).Text("Показатель").Bold();
                header.Cell().Element(CellStyle).Text("Значение").Bold();
            });
            
            // Добавляем данные в зависимости от типа отчета
            switch (reportType.ToLower())
            {
                case "inpatient":
                    AddInpatientPdfRows(table, data);
                    break;
                case "mobile-rehab":
                    AddMobileRehabPdfRows(table, data);
                    break;
                case "patients":
                    AddPatientsPdfRows(table, data);
                    break;
                case "staff":
                    AddStaffPdfRows(table, data);
                    break;
                case "equipment":
                    AddEquipmentPdfRows(table, data);
                    break;
            }
        });
    }
    
    private void AddInpatientPdfRows(TableDescriptor table, JsonElement data)
    {
        if (data.TryGetProperty("currentOccupancy", out var occupancy))
        {
            table.Cell().Element(CellStyle).Text("Текущая занятость");
            table.Cell().Element(CellStyle).Text(occupancy.GetInt32().ToString());
        }
        
        if (data.TryGetProperty("averageLengthOfStay", out var avgStay))
        {
            table.Cell().Element(CellStyle).Text("Средний срок пребывания (дней)");
            table.Cell().Element(CellStyle).Text(avgStay.GetDouble().ToString("F1"));
        }
        
        if (data.TryGetProperty("bedTurnover", out var turnover))
        {
            table.Cell().Element(CellStyle).Text("Оборот коек");
            table.Cell().Element(CellStyle).Text(turnover.GetDouble().ToString("F1"));
        }
    }
    
    private void AddMobileRehabPdfRows(TableDescriptor table, JsonElement data)
    {
        if (data.TryGetProperty("totalVisits", out var totalVisits))
        {
            table.Cell().Element(CellStyle).Text("Всего выездов");
            table.Cell().Element(CellStyle).Text(totalVisits.GetInt32().ToString());
        }
        
        if (data.TryGetProperty("completedVisits", out var completedVisits))
        {
            table.Cell().Element(CellStyle).Text("Завершено");
            table.Cell().Element(CellStyle).Text(completedVisits.GetInt32().ToString());
        }
    }
    
    private void AddPatientsPdfRows(TableDescriptor table, JsonElement data)
    {
        if (data.TryGetProperty("totalPatients", out var totalPatients))
        {
            table.Cell().Element(CellStyle).Text("Всего пациентов");
            table.Cell().Element(CellStyle).Text(totalPatients.GetInt32().ToString());
        }
        
        if (data.TryGetProperty("activeCourses", out var activeCourses))
        {
            table.Cell().Element(CellStyle).Text("Активных курсов");
            table.Cell().Element(CellStyle).Text(activeCourses.GetInt32().ToString());
        }
    }
    
    private void AddStaffPdfRows(TableDescriptor table, JsonElement data)
    {
        if (data.TryGetProperty("workload", out var workload))
        {
            foreach (var staff in workload.EnumerateArray())
            {
                table.Cell().Element(CellStyle).Text(staff.GetProperty("staffName").GetString());
                table.Cell().Element(CellStyle).Text($"{staff.GetProperty("totalAppointments").GetInt32()} назначений");
            }
        }
    }
    
    private void AddEquipmentPdfRows(TableDescriptor table, JsonElement data)
    {
        if (data.TryGetProperty("equipmentUsage", out var usage))
        {
            foreach (var item in usage.EnumerateArray())
            {
                table.Cell().Element(CellStyle).Text(item.GetProperty("resourceName").GetString());
                table.Cell().Element(CellStyle).Text($"{item.GetProperty("usageCount").GetInt32()} использований");
            }
        }
    }
    
    private IContainer CellStyle(IContainer container)
    {
        return container
            .Border(1)
            .Padding(5)
            .AlignMiddle()
            .AlignLeft();
    }
}

