using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы со справочником МКФ
/// </summary>
public class IcfService : IIcfService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<IcfService> _logger;

    public IcfService(
        RehabCenterDbContext context,
        ILogger<IcfService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<ICFCode>> SearchCodesAsync(string searchText, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchText))
            return new List<ICFCode>();

        var lowerSearch = searchText.ToLower();

        var codes = await _context.ICFCodes
            .Where(c => c.IsActive &&
                       (c.Code.ToLower().Contains(lowerSearch) ||
                        c.Description.ToLower().Contains(lowerSearch)))
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Found {Count} ICF codes for search '{SearchText}'", codes.Count, searchText);

        return codes;
    }

    public async Task<ICFCode?> GetCodeByIdAsync(Guid codeId, CancellationToken cancellationToken = default)
    {
        return await _context.ICFCodes
            .FirstOrDefaultAsync(c => c.Id == codeId && c.IsActive, cancellationToken);
    }

    public async Task<ICFCode?> GetCodeByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _context.ICFCodes
            .FirstOrDefaultAsync(c => c.Code == code && c.IsActive, cancellationToken);
    }

    public async Task<List<ICFCode>> GetTreeAsync(string? category = null, CancellationToken cancellationToken = default)
    {
        var query = _context.ICFCodes
            .Where(c => c.IsActive);

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(c => c.Category == category);
        }

        var codes = await query
            .OrderBy(c => c.Category)
            .ThenBy(c => c.Code)
            .ToListAsync(cancellationToken);

        return codes;
    }

    public async Task<List<ICFCode>> GetCodesByDomainAsync(string domain, CancellationToken cancellationToken = default)
    {
        var codes = await _context.ICFCodes
            .Where(c => c.IsActive && c.Category == domain)
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken);

        return codes;
    }
}

