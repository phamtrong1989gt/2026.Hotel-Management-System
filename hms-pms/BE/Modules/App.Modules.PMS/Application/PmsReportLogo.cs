using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <inheritdoc cref="IPmsReportLogo"/>
/// <param name="hotelContext">Ngữ cảnh khách sạn của request (scoped) — khách sạn ĐANG CHỌN.</param>
/// <param name="hotels">Kho khách sạn — chỉ dùng <c>GetLogoImageAsync</c> (chiếu một cột).</param>
/// <param name="logger">Log kỹ thuật (cảnh báo khi không đọc được logo).</param>
public sealed class PmsReportLogo(IHotelContext hotelContext, IHotelRepository hotels, ILogger<PmsReportLogo> logger) : IPmsReportLogo
{
    /// <inheritdoc />
    public async Task<byte[]?> ReadAsync(int hotelId, CancellationToken ct = default)
    {
        try
        {
            var image = await hotels.GetLogoImageAsync(hotelId, ct).ConfigureAwait(false);
            return HotelLogoImageRules.TryDecode(image);   // trống / sai định dạng ⇒ null (đầu trang như cũ)
        }
        catch (OperationCanceledException)
        {
            throw;   // huỷ là của người gọi, không phải «lỗi đọc logo»
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không đọc được logo của khách sạn {HotelId} — đầu trang in không có logo.", hotelId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ReportDocument> AttachAsync(ReportDocument document, CancellationToken ct = default)
    {
        if (document.Header.Logo is not null)
            return document;
        try
        {
            var hotelId = await hotelContext.GetHotelIdAsync(ct).ConfigureAwait(false);
            if (hotelId is not > 0)
                return document;
            var logo = await ReadAsync(hotelId.Value, ct).ConfigureAwait(false);
            return logo is null ? document : document with { Header = document.Header with { Logo = logo } };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không xác định được khách sạn để gắn logo — đầu trang in không có logo.");
            return document;
        }
    }
}
