using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IEInvoiceTaxLookupSourceRepository"/>. Không đặt luật nghiệp vụ.</summary>
public class EInvoiceTaxLookupSourceRepository : RoutedEntityRepository<EInvoiceTaxLookupSource, IEInvoiceTaxLookupSourceRepository>, IEInvoiceTaxLookupSourceRepository
{
    /// <summary>Hàm làm gì: dựng repository. Tham số: ngữ cảnh dữ liệu vai trò Operational, cache. Trả về: không.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Cache của lõi.</param>
    public EInvoiceTaxLookupSourceRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    public Task<List<EInvoiceTaxLookupSource>> ListWithoutHeadersAsync(CancellationToken ct)
        => _context.Set<EInvoiceTaxLookupSource>().AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new EInvoiceTaxLookupSource
            {
                Id = x.Id, SortOrder = x.SortOrder, Name = x.Name, IsActive = x.IsActive, Method = x.Method, Url = x.Url, Body = x.Body,
                TimeoutSeconds = x.TimeoutSeconds, SuccessPath = x.SuccessPath, SuccessValue = x.SuccessValue, NamePath = x.NamePath, AddressPath = x.AddressPath,
                StatusPath = x.StatusPath, EmailPath = x.EmailPath, LastTestOk = x.LastTestOk, LastTestAt = x.LastTestAt,
                CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, UpdatedDate = x.UpdatedDate, UpdatedUser = x.UpdatedUser,
            })
            .ToListAsync(ct);

    /// <inheritdoc />
    public Task<EInvoiceTaxLookupSource?> LoadForOverwriteAsync(int id, CancellationToken ct)
        => LoadWithoutEncryptedColumnsAsync(_context.Set<EInvoiceTaxLookupSource>().Where(x => x.Id == id), ct);

    /// <inheritdoc />
    public void OverwriteHeaders(EInvoiceTaxLookupSource source, string? headersJson)
        => OverwriteEncryptedColumn(source, x => x.Headers, headersJson);
}
