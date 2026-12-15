using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="EInvoiceTaxLookupSource"/> (bảng DÙNG CHUNG mọi khách sạn — không <c>HotelId</c>, không kế thừa <c>HotelScopedRepository</c>).
/// Thêm / sửa cột mã hoá đi đường ghi đè không đọc (khoá chủ đổi vẫn nhập lại được header).
/// </summary>
public interface IEInvoiceTaxLookupSourceRepository : IEntityBaseRepository<EInvoiceTaxLookupSource>, IRoutedRepository<IEInvoiceTaxLookupSourceRepository>
{
    /// <summary>Mọi nguồn theo thứ tự gọi, KHÔNG nạp cột mã hoá (danh sách và thứ tự gọi không cần khoá).</summary>
    Task<List<EInvoiceTaxLookupSource>> ListWithoutHeadersAsync(CancellationToken ct);

    /// <summary>Một nguồn đang được theo dõi mà KHÔNG đọc cột mã hoá (dùng khi khoá đã lưu không giải mã được).</summary>
    Task<EInvoiceTaxLookupSource?> LoadForOverwriteAsync(int id, CancellationToken ct);

    /// <summary>Ghi đè danh sách header của thực thể đang theo dõi (null = xoá).</summary>
    void OverwriteHeaders(EInvoiceTaxLookupSource source, string? headersJson);
}
