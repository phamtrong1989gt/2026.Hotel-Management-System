using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Đầu trang của MỌI bản in PMS ra Report Service — MỘT cửa chung (A-226): đầu trang lấy từ khách sạn ĐANG CHỌN (tên · địa chỉ · mã số thuế · điện thoại · email · tên công ty · logo; quy tắc «tiêu đề công ty 1 / 2» ở
/// <c>PmsReportDocuments.HotelHeader</c>), dùng cho bản in sẵn có (<c>PmsReportPrinter</c>: PDF và bản xem, có và không có vị trí in) và báo cáo hệ thống ở trung tâm «Báo cáo» (<c>PmsReportSource</c>).
/// Cài đặt duy nhất là <see cref="PmsReportHeaderProvider"/> — cũng là bản <c>IReportHeaderProvider</c> của báo cáo tự tạo — nên mọi đường in cùng một nguồn dữ liệu đầu trang.
/// </summary>
public interface IPmsReportHeader
{
    /// <summary>
    /// Hàm làm gì: thay đầu trang của chứng từ bằng đầu trang của khách sạn ĐANG CHỌN (không lấy khách sạn từ yêu cầu). Tham số: <paramref name="document"/> — chứng từ đã dựng (đầu trang do bộ dựng của từng bản in); <paramref name="ct"/> — token huỷ.
    /// Trả về: chứng từ có đầu trang của khách sạn đang chọn; chưa xác định được khách sạn / không đọc được khách sạn ⇒ GIỮ đầu trang do bộ dựng, chỉ gắn logo (nếu có) như trước nay — KHÔNG ném lỗi (trừ huỷ).
    /// Tác dụng phụ: một lần đọc bảng khách sạn + một lần đọc riêng cột logo (không ghi).
    /// </summary>
    /// <param name="document">Chứng từ cần áp đầu trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chứng từ (có thể không đổi).</returns>
    Task<ReportDocument> ApplyAsync(ReportDocument document, CancellationToken ct = default);
}
