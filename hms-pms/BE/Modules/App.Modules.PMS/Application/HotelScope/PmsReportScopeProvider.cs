using App.Modules.PMS.Domain.HotelScope;
using PTCore.Modules.ReportCenter.Application.Query;

namespace App.Modules.PMS.Application.HotelScope;

/// <summary>
/// Phạm vi dữ liệu của báo cáo TỰ TẠO (bằng truy vấn) ở PMS: khoá <c>HotelId</c> = khách sạn của <see cref="IHotelContext"/> (đơn vị đang chọn + vai trò đã kiểm — KHÔNG viết lại quy tắc ở đây).
/// Lõi (<c>IReportQueryRunner</c>) ghi khoá này vào phiên kết nối bằng <c>sp_set_session_context @key = N'HotelId', @read_only = 1</c>; mọi view <c>rpt.*</c> lọc <c>HotelId = SESSION_CONTEXT(N'HotelId')</c>
/// (script <c>scripts/sql/2026-12-21_report-views.sql</c>) nên câu truy vấn của quản trị không thấy, và không đổi được, khách sạn khác.
/// <para>Không xác định được khách sạn (chưa chọn đơn vị · tài khoản không giữ vai trò ở đơn vị đó · đơn vị chưa gắn khách sạn) ⇒ trả từ điển RỖNG — lõi hiểu là «không có phạm vi» và KHÔNG chạy truy vấn.
/// Lỗi hạ tầng của bộ xác định khách sạn được để lan ra (<c>HotelResolveFailedException</c>): lõi cũng không chạy — không bao giờ có đường chạy «không phạm vi».</para>
/// </summary>
/// <param name="hotelContext">Ngữ cảnh khách sạn của request (scoped).</param>
public sealed class PmsReportScopeProvider(IHotelContext hotelContext) : IReportScopeProvider
{
    /// <summary>Khoá phiên mà mọi view <c>rpt.*</c> đọc — đổi tên ở đây là phải đổi cả script view.</summary>
    public const string HotelKey = "HotelId";

    /// <summary>
    /// Hàm làm gì: lấy phạm vi của người đang gọi. Tham số: <paramref name="ct"/> — token huỷ. Trả về: <c>{ "HotelId": &lt;Id khách sạn&gt; }</c>, hoặc rỗng khi chưa xác định được khách sạn.
    /// Tác dụng phụ: lần đầu trong request có thể kiểm vai trò + tra khách sạn (kết quả được nhớ, xem <see cref="IHotelContext"/>).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá → giá trị, hoặc rỗng.</returns>
    public async Task<IReadOnlyDictionary<string, long>> GetScopeAsync(CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(hotelContext);
        var hotelId = await hotelContext.GetHotelIdAsync(ct).ConfigureAwait(false);
        if (hotelId is not > 0)
            return new Dictionary<string, long>(0);
        return new Dictionary<string, long>(1) { [HotelKey] = hotelId.Value };
    }
}
