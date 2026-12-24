using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Đầu trang của khách sạn ĐANG CHỌN — nơi DUY NHẤT đọc khách sạn + logo để ra đầu trang in của PMS (A-226): tên, địa chỉ, mã số thuế, điện thoại, email, tên công ty, logo. Dựng bằng <see cref="PmsReportDocuments.HotelHeader(App.Modules.PMS.Domain.Hotel)"/>
/// (cùng quy tắc «tiêu đề công ty 1 / 2», tên công ty không in hai lần). Hai cửa dùng nó: (1) <see cref="IReportHeaderProvider"/> — đầu trang báo cáo TỰ TẠO (truy vấn của quản trị không biết khách sạn nào đang chạy);
/// (2) <see cref="IPmsReportHeader"/> — bản in sẵn có và báo cáo hệ thống thay đầu trang của chứng từ bằng đầu trang này lúc in. Khách sạn chưa xác định được ⇒ đầu trang TRỐNG (chỉ còn tiêu đề báo cáo) ở cửa (1), giữ đầu trang của bộ dựng ở cửa (2);
/// không lộ dữ liệu — việc chặn chạy truy vấn là của <c>PmsReportScopeProvider</c>.
/// </summary>
/// <param name="hotelContext">Ngữ cảnh khách sạn của request (scoped).</param>
/// <param name="hotels">Kho khách sạn (đọc theo Id của chính khách sạn đang chọn).</param>
/// <param name="logo">Logo của khách sạn (F-02-01 R-02-01-9) — cùng nơi đọc với bản in sẵn có; không logo / lỗi đọc ⇒ đầu trang không có logo.</param>
/// <param name="logger">Log kỹ thuật (cảnh báo khi không đọc được khách sạn lúc in); không truyền ⇒ không ghi log.</param>
public sealed class PmsReportHeaderProvider(IHotelContext hotelContext, IHotelRepository hotels, IPmsReportLogo logo, ILogger<PmsReportHeaderProvider>? logger = null) : IReportHeaderProvider, IPmsReportHeader
{
    /// <summary>
    /// Hàm làm gì: đầu trang của khách sạn đang chọn. Tham số: <paramref name="ct"/> — token huỷ. Trả về: đầu trang (tên · địa chỉ · mã số thuế · điện thoại · email · tên công ty · logo), hoặc đầu trang trống khi chưa xác định / không còn khách sạn.
    /// Tác dụng phụ: một lần đọc bảng khách sạn + một lần đọc riêng cột logo (không ghi).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đầu trang bản in.</returns>
    public async Task<ReportDocumentHeader> GetAsync(CancellationToken ct = default)
    {
        var hotelId = await hotelContext.GetHotelIdAsync(ct).ConfigureAwait(false);
        if (hotelId is not > 0)
            return new ReportDocumentHeader(null);
        var hotel = await hotels.FirstOrDefaultAsync(x => x.Id == hotelId.Value, cancellationToken: ct).ConfigureAwait(false);
        if (hotel is null)
            return new ReportDocumentHeader(null);
        var header = PmsReportDocuments.HotelHeader(hotel);
        var image = await logo.ReadAsync(hotel.Id, ct).ConfigureAwait(false);   // chỉ khách sạn ĐANG CHỌN (hotel.Id = hotelId đã suy từ ngữ cảnh), một cột; không logo ⇒ null ⇒ đầu trang như cũ
        return image is null ? header : header with { Logo = image };
    }

    /// <inheritdoc />
    public async Task<ReportDocument> ApplyAsync(ReportDocument document, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ReportDocumentHeader? header = null;
        try
        {
            header = await GetAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;   // huỷ là của người gọi
        }
        catch (Exception ex)
        {
            // In không được hỏng chỉ vì không đọc được đầu trang: giữ đầu trang của bộ dựng (như trước nay), logo thử gắn riêng bên dưới.
            logger?.LogWarning(ex, "Không đọc được khách sạn đang chọn để dựng đầu trang in — giữ đầu trang của bộ dựng.");
        }

        if (header is null || !PmsReportDocuments.HasHeaderContent(header))
            return await logo.AttachAsync(document, ct).ConfigureAwait(false);   // chưa xác định khách sạn: đường cũ — giữ đầu trang của bộ dựng, gắn logo nếu có
        // Logo do chính khách sạn đang chọn (đã đọc ở GetAsync, KHÔNG đọc lần hai); khách sạn không logo mà bộ dựng đã đưa sẵn logo thì giữ logo đó.
        return document with { Header = header with { Logo = header.Logo ?? document.Header.Logo } };
    }
}
