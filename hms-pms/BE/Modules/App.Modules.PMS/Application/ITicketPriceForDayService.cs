using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Nghiệp vụ Giá theo ngày (F-04-01) của khách sạn của request: ô chọn, lưới, Áp dụng, Xoá giá, Sao chép giá (xem trước và áp dụng). Không có CRUD theo Id.
/// </summary>
public interface ITicketPriceForDayService : IService<TicketPriceForDay>
{
    /// <summary>
    /// Hàm làm gì: loại phòng và nhóm nguồn khách đang Sử dụng của khách sạn, kèm cờ nhóm đã có giá (R-04-01-3, 39a). Tham số: <paramref name="ct"/> — token huỷ. Trả về: dữ liệu ô chọn. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu ô chọn.</returns>
    Task<APIResponse<DayPriceOptionsDTO>> GetOptionsAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: lưới giá loại phòng × ngày của một ngữ cảnh, trả trọn một lần (R-04-01-14…17). Tham số: <paramref name="command"/> — ngữ cảnh; <paramref name="ct"/> — token huỷ. Trả về: lưới. Tác dụng phụ: chỉ đọc, không tạo bản ghi.
    /// </summary>
    /// <param name="command">Ngữ cảnh tìm kiếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lưới giá.</returns>
    Task<APIResponse<DayPriceGridDTO>> GetGridAsync(DayPriceContextCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: ghi mọi ô đã đánh dấu đổi trong MỘT giao dịch sau khi so giá lúc Tìm kiếm (R-04-01-23…26); một loại phòng được gửi đã Ngừng sử dụng ⇒ từ chối cả lệnh (R-04-01-51). Tham số: <paramref name="command"/> — ngữ cảnh và các ô; <paramref name="ct"/> — token huỷ.
    /// Trả về: số ô tạo / cập nhật / không đổi. Tác dụng phụ: ghi giá, nhật ký đổi giá trị, phát một EV-22.
    /// </summary>
    /// <param name="command">Lệnh Áp dụng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<DayPriceWriteResultDTO>> ApplyAsync(ApplyDayPriceCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: xoá thật mọi ô đang có giá trong ngữ cảnh có thứ khớp, sau khi đếm tham chiếu (R-04-01-27, 28); một loại phòng được gửi đã Ngừng sử dụng ⇒ từ chối cả lệnh (R-04-01-51). Tham số: <paramref name="command"/> — ngữ cảnh và các thứ; <paramref name="ct"/> — token huỷ.
    /// Trả về: số ô đã xoá. Tác dụng phụ: xoá giá, nhật ký giá cũ, phát một EV-22.
    /// </summary>
    /// <param name="command">Lệnh Xoá giá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<DayPriceWriteResultDTO>> DeletePricesAsync(DeleteDayPriceCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: xem trước sao chép giá — tính trạng thái từng ô, tổng theo trạng thái và mã băm toàn bảng (R-04-01-30…35); một loại phòng được gửi đã Ngừng sử dụng ⇒ từ chối, không trả bảng (R-04-01-51). Tham số: <paramref name="command"/> — tham số và trang; <paramref name="ct"/> — token huỷ.
    /// Trả về: một trang bảng xem trước. Tác dụng phụ: KHÔNG ghi gì.
    /// </summary>
    /// <param name="command">Lệnh Xem trước.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng xem trước.</returns>
    Task<APIResponse<DayPriceCopyPreviewDTO>> PreviewCopyAsync(CopyDayPricePreviewCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tính lại từ tham số, so mã băm rồi ghi các ô tạo mới / cập nhật trong MỘT giao dịch (R-04-01-36…38); một loại phòng được gửi đã Ngừng sử dụng ⇒ từ chối cả lệnh (R-04-01-51). Tham số: <paramref name="command"/> — tham số và mã băm; <paramref name="ct"/> — token huỷ.
    /// Trả về: số ô tạo / cập nhật / bỏ qua. Tác dụng phụ: ghi giá, nhật ký, phát MỘT EV-22.
    /// </summary>
    /// <param name="command">Lệnh Áp dụng sao chép.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<DayPriceWriteResultDTO>> ApplyCopyAsync(ApplyCopyDayPriceCommand command, CancellationToken ct = default);
}
