using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;
using System.Text;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "StaffOnly")]
public class BillingController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<BillingController> _logger;

    public BillingController(RehabCenterDbContext context, ILogger<BillingController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? courseId,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        var query = _context.Invoices
            .Include(i => i.Patient)
            .Include(i => i.Course)
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .Include(i => i.CreatedByStaff)
            .Where(i => !i.IsDeleted)
            .AsQueryable();

        if (patientId.HasValue)
            query = query.Where(i => i.PatientId == patientId.Value);

        if (courseId.HasValue)
            query = query.Where(i => i.CourseId == courseId.Value);

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        if (startDate.HasValue)
            query = query.Where(i => i.IssueDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(i => i.IssueDate <= endDate.Value);

        var invoices = await query
            .OrderByDescending(i => i.IssueDate)
            .ToListAsync();

        var result = invoices.Select(i => new
        {
            i.Id,
            i.InvoiceNumber,
            PatientId = i.PatientId,
            PatientName = $"{i.Patient.LastName} {i.Patient.FirstName}".Trim(),
            CourseId = i.CourseId,
            CourseName = i.Course != null ? $"Курс от {i.Course.StartDate:dd.MM.yyyy}" : null,
            Status = i.Status.ToString(),
            i.IssueDate,
            i.DueDate,
            i.PaidDate,
            i.SubTotal,
            i.TaxAmount,
            i.DiscountAmount,
            i.TotalAmount,
            i.Currency,
            ItemsCount = i.Items.Count,
            PaidAmount = i.Payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount),
            RemainingAmount = i.TotalAmount - i.Payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount),
            IsOverdue = i.Status == InvoiceStatus.Issued && i.DueDate < DateTime.UtcNow,
            CreatedBy = i.CreatedByStaff != null ? $"{i.CreatedByStaff.LastName} {i.CreatedByStaff.FirstName}" : null
        });

        return Ok(result);
    }

    [HttpGet("invoices/{id}")]
    public async Task<IActionResult> GetInvoice(Guid id)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Patient)
            .Include(i => i.Course)
            .Include(i => i.Items)
                .ThenInclude(ii => ii.Service)
            .Include(i => i.Items)
                .ThenInclude(ii => ii.Appointment)
            .Include(i => i.Payments)
            .Include(i => i.CreatedByStaff)
            .FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted);

        if (invoice == null)
            return NotFound();

        var result = new
        {
            invoice.Id,
            invoice.InvoiceNumber,
            Patient = new
            {
                invoice.Patient.Id,
                Name = $"{invoice.Patient.LastName} {invoice.Patient.FirstName} {invoice.Patient.MiddleName ?? ""}".Trim(),
                invoice.Patient.Phone,
                invoice.Patient.Email,
                invoice.Patient.Address,
                SNILS = invoice.Patient.SNILS,
                MedicalPolicy = invoice.Patient.MedicalPolicy
            },
            Course = invoice.Course != null ? new
            {
                invoice.Course.Id,
                StartDate = invoice.Course.StartDate,
                EndDate = invoice.Course.EndDate
            } : null,
            invoice.Status,
            invoice.IssueDate,
            invoice.DueDate,
            invoice.PaidDate,
            invoice.SubTotal,
            invoice.TaxAmount,
            invoice.DiscountAmount,
            invoice.TotalAmount,
            invoice.Currency,
            invoice.Notes,
            invoice.PaymentTerms,
            invoice.BillingAddress,
            Items = invoice.Items.Select(ii => new
            {
                ii.Id,
                ServiceName = ii.Service?.Name ?? ii.Description,
                ii.Description,
                ii.Quantity,
                ii.UnitPrice,
                ii.DiscountPercentage,
                ii.LineTotal,
                ii.Category
            }),
            Payments = invoice.Payments.Select(p => new
            {
                p.Id,
                p.PaymentNumber,
                p.Status,
                p.PaymentType,
                p.Amount,
                p.PaymentDate,
                p.ProcessedDate,
                p.TransactionId,
                p.Notes
            }),
            CreatedBy = invoice.CreatedByStaff != null ? $"{invoice.CreatedByStaff.LastName} {invoice.CreatedByStaff.FirstName}" : null
        };

        return Ok(result);
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId);
        if (staff == null)
            return BadRequest(new { message = "Сотрудник не найден" });

        var patient = await _context.Patients.FindAsync(dto.PatientId);
        if (patient == null)
            return NotFound(new { message = "Пациент не найден" });

        // Генерируем номер счёта
        var invoiceNumber = await GenerateInvoiceNumberAsync();

        var invoice = new Invoice
        {
            InvoiceNumber = invoiceNumber,
            PatientId = dto.PatientId,
            CourseId = dto.CourseId,
            Status = InvoiceStatus.Draft,
            IssueDate = DateTime.UtcNow,
            DueDate = dto.DueDate ?? DateTime.UtcNow.AddDays(30),
            Currency = dto.Currency ?? "RUB",
            Notes = dto.Notes,
            PaymentTerms = dto.PaymentTerms,
            BillingAddress = dto.BillingAddress,
            CreatedByStaffId = staff.Id
        };

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        // Добавляем позиции
        decimal subTotal = 0;
        foreach (var itemDto in dto.Items)
        {
            decimal unitPrice = 0;

            if (itemDto.ServiceId.HasValue)
            {
                var service = await _context.Services.FindAsync(itemDto.ServiceId.Value);
                if (service != null && service.Price.HasValue)
                {
                    unitPrice = service.Price.Value;
                }
            }

            if (itemDto.UnitPrice.HasValue)
            {
                unitPrice = itemDto.UnitPrice.Value;
            }

            var lineTotal = itemDto.Quantity * unitPrice * (1 - (itemDto.DiscountPercentage ?? 0) / 100);

            var item = new InvoiceItem
            {
                InvoiceId = invoice.Id,
                ServiceId = itemDto.ServiceId,
                AppointmentId = itemDto.AppointmentId,
                Description = itemDto.Description ?? "",
                Quantity = itemDto.Quantity,
                UnitPrice = unitPrice,
                DiscountPercentage = itemDto.DiscountPercentage ?? 0,
                LineTotal = lineTotal,
                Category = itemDto.Category
            };

            _context.InvoiceItems.Add(item);
            subTotal += lineTotal;
        }

        invoice.SubTotal = subTotal;
        invoice.TaxAmount = dto.TaxPercentage.HasValue ? subTotal * dto.TaxPercentage.Value / 100 : 0;
        invoice.DiscountAmount = dto.DiscountAmount ?? 0;
        invoice.TotalAmount = subTotal + invoice.TaxAmount - invoice.DiscountAmount;

        if (dto.AutoIssue)
        {
            invoice.Status = InvoiceStatus.Issued;
        }

        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
    }

    [HttpPost("invoices/{id}/issue")]
    public async Task<IActionResult> IssueInvoice(Guid id)
    {
        var invoice = await _context.Invoices.FindAsync(id);
        if (invoice == null || invoice.IsDeleted)
            return NotFound();

        if (invoice.Status != InvoiceStatus.Draft)
            return BadRequest(new { message = "Счёт уже выставлен или отменён" });

        invoice.Status = InvoiceStatus.Issued;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Счёт успешно выставлен" });
    }

    [HttpPost("invoices/generate-from-appointments")]
    public async Task<IActionResult> GenerateInvoiceFromAppointments([FromBody] GenerateInvoiceFromAppointmentsDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId);
        if (staff == null)
            return BadRequest(new { message = "Сотрудник не найден" });

        var appointments = await _context.Appointments
            .Include(a => a.Service)
            .Include(a => a.Patient)
            .Where(a => dto.AppointmentIds.Contains(a.Id) && 
                       !a.IsDeleted &&
                       a.Status == AppointmentStatus.Completed &&
                       (dto.IncludeOnlyUnbilled ? !_context.InvoiceItems.Any(ii => ii.AppointmentId == a.Id && !ii.IsDeleted) : true))
            .ToListAsync();

        if (!appointments.Any())
            return BadRequest(new { message = "Не найдено назначений для выставления счёта" });

        var patientId = appointments.First().PatientId;
        var invoiceNumber = await GenerateInvoiceNumberAsync();

        var invoice = new Invoice
        {
            InvoiceNumber = invoiceNumber,
            PatientId = patientId,
            CourseId = appointments.First().CourseId,
            Status = dto.AutoIssue ? InvoiceStatus.Issued : InvoiceStatus.Draft,
            IssueDate = DateTime.UtcNow,
            DueDate = dto.DueDate ?? DateTime.UtcNow.AddDays(30),
            Currency = dto.Currency ?? "RUB",
            Notes = dto.Notes,
            CreatedByStaffId = staff.Id
        };

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        decimal subTotal = 0;
        foreach (var appointment in appointments)
        {
            var servicePrice = appointment.Service?.Price ?? 0;
            var lineTotal = servicePrice; // Можно учесть длительность и другие факторы

            var item = new InvoiceItem
            {
                InvoiceId = invoice.Id,
                ServiceId = appointment.ServiceId,
                AppointmentId = appointment.Id,
                Description = $"Услуга: {appointment.Service?.Name ?? "Не указано"}",
                Quantity = 1,
                UnitPrice = servicePrice,
                DiscountPercentage = dto.DiscountPercentage ?? 0,
                LineTotal = lineTotal * (1 - (dto.DiscountPercentage ?? 0) / 100),
                Category = appointment.Service?.Category.ToString() ?? "Услуги"
            };

            _context.InvoiceItems.Add(item);
            subTotal += item.LineTotal;
        }

        invoice.SubTotal = subTotal;
        invoice.TaxAmount = dto.TaxPercentage.HasValue ? subTotal * dto.TaxPercentage.Value / 100 : 0;
        invoice.DiscountAmount = dto.DiscountAmount ?? 0;
        invoice.TotalAmount = subTotal + invoice.TaxAmount - invoice.DiscountAmount;

        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
    }

    [HttpPost("payments")]
    public async Task<IActionResult> CreatePayment([FromBody] CreatePaymentDto dto)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == dto.InvoiceId && !i.IsDeleted);

        if (invoice == null)
            return NotFound(new { message = "Счёт не найден" });

        var paymentNumber = await GeneratePaymentNumberAsync();

        var payment = new Payment
        {
            PaymentNumber = paymentNumber,
            InvoiceId = dto.InvoiceId,
            Status = PaymentStatus.Pending,
            PaymentType = dto.PaymentType,
            Amount = dto.Amount,
            Currency = dto.Currency ?? invoice.Currency,
            PaymentDate = DateTime.UtcNow,
            TransactionId = dto.TransactionId,
            PaymentMethodDetails = dto.PaymentMethodDetails,
            Notes = dto.Notes
        };

        if (dto.AutoProcess)
        {
            payment.Status = PaymentStatus.Completed;
            payment.ProcessedDate = DateTime.UtcNow;

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim != null && Guid.TryParse(userIdClaim, out var userId))
            {
                var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId);
                if (staff != null)
                {
                    payment.ProcessedByStaffId = staff.Id;
                }
            }
        }

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        // Обновляем статус счёта
        var totalPaid = invoice.Payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);
        if (payment.Status == PaymentStatus.Completed)
        {
            totalPaid += payment.Amount;
        }

        if (totalPaid >= invoice.TotalAmount)
        {
            invoice.Status = InvoiceStatus.Paid;
            invoice.PaidDate = DateTime.UtcNow;
        }
        else if (totalPaid > 0)
        {
            invoice.Status = InvoiceStatus.PartiallyPaid;
        }

        if (invoice.Status == InvoiceStatus.Issued && invoice.DueDate < DateTime.UtcNow)
        {
            invoice.Status = InvoiceStatus.Overdue;
        }

        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPayment), new { id = payment.Id }, payment);
    }

    [HttpGet("payments/{id}")]
    public async Task<IActionResult> GetPayment(Guid id)
    {
        var payment = await _context.Payments
            .Include(p => p.Invoice)
            .Include(p => p.ProcessedByStaff)
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

        if (payment == null)
            return NotFound();

        return Ok(payment);
    }

    private async Task<string> GenerateInvoiceNumberAsync()
    {
        var year = DateTime.UtcNow.Year;
        var lastInvoice = await _context.Invoices
            .Where(i => i.InvoiceNumber.StartsWith($"INV-{year}-"))
            .OrderByDescending(i => i.InvoiceNumber)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastInvoice != null)
        {
            var parts = lastInvoice.InvoiceNumber.Split('-');
            if (parts.Length >= 3 && int.TryParse(parts[2], out var lastNum))
            {
                nextNumber = lastNum + 1;
            }
        }

        return $"INV-{year}-{nextNumber:D6}";
    }

    private async Task<string> GeneratePaymentNumberAsync()
    {
        var year = DateTime.UtcNow.Year;
        var lastPayment = await _context.Payments
            .Where(p => p.PaymentNumber.StartsWith($"PAY-{year}-"))
            .OrderByDescending(p => p.PaymentNumber)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastPayment != null)
        {
            var parts = lastPayment.PaymentNumber.Split('-');
            if (parts.Length >= 3 && int.TryParse(parts[2], out var lastNum))
            {
                nextNumber = lastNum + 1;
            }
        }

        return $"PAY-{year}-{nextNumber:D6}";
    }
}

// DTOs
public class CreateInvoiceDto
{
    public Guid PatientId { get; set; }
    public Guid? CourseId { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Currency { get; set; }
    public decimal? TaxPercentage { get; set; }
    public decimal? DiscountAmount { get; set; }
    public string? Notes { get; set; }
    public string? PaymentTerms { get; set; }
    public string? BillingAddress { get; set; }
    public bool AutoIssue { get; set; } = false;
    public List<CreateInvoiceItemDto> Items { get; set; } = new();
}

public class CreateInvoiceItemDto
{
    public Guid? ServiceId { get; set; }
    public Guid? AppointmentId { get; set; }
    public string? Description { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal? UnitPrice { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public string? Category { get; set; }
}

public class GenerateInvoiceFromAppointmentsDto
{
    public List<Guid> AppointmentIds { get; set; } = new();
    public DateTime? DueDate { get; set; }
    public string? Currency { get; set; }
    public decimal? TaxPercentage { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public bool AutoIssue { get; set; } = false;
    public bool IncludeOnlyUnbilled { get; set; } = true;
    public string? Notes { get; set; }
}

public class CreatePaymentDto
{
    public Guid InvoiceId { get; set; }
    public PaymentType PaymentType { get; set; }
    public decimal Amount { get; set; }
    public string? Currency { get; set; }
    public string? TransactionId { get; set; }
    public string? PaymentMethodDetails { get; set; }
    public string? Notes { get; set; }
    public bool AutoProcess { get; set; } = true;
}


