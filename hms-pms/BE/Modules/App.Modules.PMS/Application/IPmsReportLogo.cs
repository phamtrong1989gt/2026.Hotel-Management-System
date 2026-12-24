using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Logo của khách sạn cho đầu trang báo cáo in qua Report Service — nơi đọc logo DUY NHẤT, chỉ <c>PmsReportHeaderProvider</c> gọi (A-226): bản in sẵn có (<c>PmsReportPrinter</c>), báo cáo hệ thống (<c>PmsReportSource</c>) và báo cáo tự tạo đều lấy đầu trang + logo qua nó. Đọc ảnh logo nhúng
/// (<c>Hotel.LogoImage</c>, F-02-01 R-02-01-9) của khách sạn ĐANG CHỌN, đổi sang <c>byte[]</c> bằng <c>HotelLogoImageRules</c>. Không logo / sai định dạng / lỗi đọc ⇒ KHÔNG ném lỗi, đầu trang như cũ (không logo).
/// </summary>
public interface IPmsReportLogo
{
    /// <summary>
    /// Hàm làm gì: đọc logo của MỘT khách sạn theo Id (một truy vấn chỉ cột ảnh, không theo dõi). Tham số: <paramref name="hotelId"/> — Id khách sạn; <paramref name="ct"/> — token huỷ.
    /// Trả về: byte ảnh PNG / JPEG, hoặc <c>null</c> khi không có logo / sai định dạng / lỗi đọc. Tác dụng phụ: một lần đọc CSDL; lỗi được ghi cảnh báo, không ném (trừ huỷ).
    /// </summary>
    /// <param name="hotelId">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Byte ảnh hoặc <c>null</c>.</returns>
    Task<byte[]?> ReadAsync(int hotelId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: gắn logo của khách sạn ĐANG CHỌN vào đầu trang của chứng từ (<c>document with { Header = … with { Logo = bytes } }</c>). Tham số: <paramref name="document"/> — chứng từ đã dựng; <paramref name="ct"/> — token huỷ.
    /// Trả về: chứng từ có logo; trả NGUYÊN chứng từ khi đầu trang đã có logo, chưa xác định được khách sạn, không có logo / sai định dạng / lỗi đọc. Tác dụng phụ: một lần đọc CSDL; không ném lỗi (trừ huỷ).
    /// </summary>
    /// <param name="document">Chứng từ cần gắn logo.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chứng từ (có thể đã có logo).</returns>
    Task<ReportDocument> AttachAsync(ReportDocument document, CancellationToken ct = default);
}
