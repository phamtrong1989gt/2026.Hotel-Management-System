using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ Ca làm việc (<see cref="Shift"/>; module <c>Shift</c> #26, MOD-10 · F-10-01…06) — đúng các hàm mà <c>api.yaml</c> khai: đọc ×9, ghi ×10. KHÔNG Xuất / Nhập Excel (SRS «không xuất file»; A-104 mục 5).
/// Mọi lệnh ghi chạy trong giao dịch TX-14 (khoá chia sẻ <c>TimeSystem</c> → khoá độc quyền <c>Shift</c>), mang <c>RequestId</c> (DC-08) và lùi cả lượt khi lõi từ chối ghi nhật ký.
/// </summary>
public interface IShiftService : IService<Shift>
{
    /// <summary>Hàm làm gì: «Ca của tôi» — ca chưa đóng của người đăng nhập (M1 / M4 / M5; R-10-01-29 / 30; ca đang mở kèm tiền mặt kỳ vọng). Trả về: <see cref="ShiftCurrentDTO"/> (<c>HasShift</c> = false khi chưa mở ca). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca của tôi.</returns>
    Task<APIResponse<ShiftCurrentDTO>> GetCurrent(CancellationToken ct = default);

    /// <summary>Hàm làm gì: đọc phiếu đóng ca của ca đang mở của người đăng nhập (các số cộng thành tiền mặt phải có trong két, ngưỡng chênh lệch). Trả về: phiếu, hoặc báo không có ca đang mở. Tác dụng phụ: không.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phiếu đóng ca.</returns>
    Task<APIResponse<ShiftCloseSheetDTO>> GetCloseSheet(CancellationToken ct = default);

    /// <summary>Hàm làm gì: ngữ cảnh hộp Mở ca (số bàn giao, ca chọn sẵn, lý do chặn; R-10-01-9…16). Trả về: <see cref="ShiftOpenContextDTO"/>. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh hộp Mở ca.</returns>
    Task<APIResponse<ShiftOpenContextDTO>> GetOpenContext(CancellationToken ct = default);

    /// <summary>Hàm làm gì: danh sách ca phân trang (M14 / M12; R-10-05-3…11). Trả về: trang <see cref="ShiftDTO"/> kèm tổng số ca. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc, sắp xếp, phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang ca.</returns>
    Task<APIResponse<List<ShiftDTO>>> SearchPagedAsync(ShiftSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đếm cho hàng chip trạng thái của «Tất cả ca» theo mọi bộ lọc TRỪ trạng thái. Tham số: <paramref name="command"/>; <paramref name="ct"/>. Trả về: chip «Tất cả» + ba trạng thái. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EShiftStatus>>>> Count(ShiftSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: báo cáo bàn giao ca (M15; R-10-05-12…27). Trả về: <see cref="ShiftReportDTO"/>. Tác dụng phụ: chỉ đọc, KHÔNG nhật ký (R-10-05-31).</summary>
    /// <param name="id">Mã ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Báo cáo bàn giao.</returns>
    Task<APIResponse<ShiftReportDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: dòng chi tiết của một khoản trong «Tiền trong ca» của ca đang mở của CHÍNH người gọi (decisions #41). Trả về: trang <see cref="ShiftCashLineDTO"/>. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Loại khoản + phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng chi tiết.</returns>
    Task<APIResponse<ShiftCashLinesPageDTO>> GetCashLines(ShiftCashLinesCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: bảng giao dịch của ca (R-10-05-28). Trả về: trang <see cref="ShiftTransactionDTO"/>. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Mã ca + phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang giao dịch.</returns>
    Task<APIResponse<List<ShiftTransactionDTO>>> SearchTransactionsAsync(ShiftTransactionSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: người có ca ở khách sạn đang làm việc, cho ô lọc «Người dùng» / «Chủ ca». Tham số: <paramref name="key"/> — chữ cần tìm trong tên (trống = tất cả); <paramref name="ct"/>. Trả về: mã và tên hiển thị, xếp theo tên. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="key">Chữ cần tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách người dùng.</returns>
    Task<APIResponse<List<ShiftUserLookupDTO>>> SearchUsersAsync(string? key, CancellationToken ct = default);

    /// <summary>Hàm làm gì: danh sách yêu cầu đóng ca phân trang (M8; R-10-03-17…19). Trả về: trang <see cref="ShiftCloseRequestDTO"/>. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc, sắp xếp, phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang yêu cầu.</returns>
    Task<APIResponse<List<ShiftCloseRequestDTO>>> SearchCloseRequestsAsync(ShiftCloseRequestSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: số yêu cầu đóng ca theo trạng thái (hàng chip hộp «Chờ duyệt»), cùng bộ lọc với danh sách trừ trạng thái. Trả về: bốn chip. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc (bỏ qua trạng thái).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EShiftCloseRequestStatus>>>> CountCloseRequestsAsync(ShiftCloseRequestSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một yêu cầu đóng ca (M11). Trả về: <see cref="ShiftCloseRequestDTO"/>. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã yêu cầu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Yêu cầu đóng ca.</returns>
    Task<APIResponse<ShiftCloseRequestDTO>> GetCloseRequestById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: sáu tham số kiểm soát ca (M16; R-10-06-3). Chưa có dòng ⇒ mặc định, KHÔNG tạo dòng. Trả về: <see cref="ShiftSettingDTO"/>. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số kiểm soát ca.</returns>
    Task<APIResponse<ShiftSettingDTO>> GetSetting(CancellationToken ct = default);

    /// <summary>Hàm làm gì: K26 Mở ca (R-10-01-1…24). Trả về: kết quả kèm mã ca. Tác dụng phụ: INSERT <c>Shift</c>, nhật ký, <c>CommandRequest</c> trong MỘT giao dịch.</summary>
    /// <param name="model">Lệnh Mở ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Mở ca.</returns>
    Task<APIResponse<ShiftSaveResultDTO>> Open(OpenShiftCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Sửa tiền đầu ca (R-10-01-25…28). Trả về: kết quả. Tác dụng phụ: UPDATE <c>Shift.OpeningCash</c>, INSERT <c>ShiftOpeningEdit</c>, nhật ký.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Sửa tiền đầu ca.</returns>
    Task<APIResponse<ShiftSaveResultDTO>> EditOpening(EditShiftOpeningCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Xem chênh lệch của chủ ca (bước một của K27; R-10-02-7…15). Trả về: sáu số kỳ vọng. Tác dụng phụ: ghi dấu đếm vào ca (<c>FirstCountedCash</c> / <c>RecountCount</c> / <c>LastViewedCountedCash</c>), nhật ký.</summary>
    /// <param name="model">Lệnh Xem chênh lệch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Xem chênh lệch.</returns>
    Task<APIResponse<ShiftDifferenceResultDTO>> ViewDifference(ShiftViewDifferenceCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K27 Đóng ca của chủ ca — đóng ngay hoặc gửi yêu cầu duyệt tuỳ CF-05 (R-10-02-2 / 22…27). Trả về: kết quả. Tác dụng phụ: UPDATE <c>Shift</c> (+ INSERT <c>ShiftCloseRequest</c> khi vượt ngưỡng), EV-14 khi đóng, nhật ký.</summary>
    /// <param name="model">Lệnh Đóng ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Đóng ca.</returns>
    Task<APIResponse<ShiftSaveResultDTO>> Close(CloseShiftCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K28 Rút yêu cầu đóng ca (R-10-02-29). Trả về: kết quả. Tác dụng phụ: yêu cầu → Withdrawn, ca về Open, nhật ký.</summary>
    /// <param name="model">Lệnh rút.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Rút yêu cầu.</returns>
    Task<APIResponse<ShiftSaveResultDTO>> WithdrawClose(WithdrawShiftCloseCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K29 Duyệt yêu cầu đóng ca (R-10-03-1…16). Trả về: kết quả. Tác dụng phụ: ca → Closed, yêu cầu → Approved, EV-14, nhật ký.</summary>
    /// <param name="model">Lệnh duyệt.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Duyệt.</returns>
    Task<APIResponse<ShiftSaveResultDTO>> Approve(DecideShiftCloseRequestCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K30 Từ chối yêu cầu đóng ca (R-10-03-14 / 15). Trả về: kết quả. Tác dụng phụ: yêu cầu → Rejected, ca về Open, nhật ký.</summary>
    /// <param name="model">Lệnh từ chối.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Từ chối.</returns>
    Task<APIResponse<ShiftSaveResultDTO>> Reject(DecideShiftCloseRequestCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Xem chênh lệch của quản lý (bước một của K31; R-10-04-11 / 12). Trả về: sáu số kỳ vọng. Tác dụng phụ: CHỈ tính và ghi nhật ký — KHÔNG ghi dấu đếm vào ca.</summary>
    /// <param name="model">Lệnh Xem chênh lệch (mang <c>ShiftId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Xem chênh lệch.</returns>
    Task<APIResponse<ShiftDifferenceResultDTO>> ForceViewDifference(ShiftViewDifferenceCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K31 Đóng cưỡng bức (R-10-04-1…31). Trả về: kết quả. Tác dụng phụ: ca → Closed (CloseKind 1), EV-14, nhật ký.</summary>
    /// <param name="model">Lệnh Đóng cưỡng bức.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Đóng cưỡng bức.</returns>
    Task<APIResponse<ShiftSaveResultDTO>> ForceClose(ForceCloseShiftCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Lưu sáu tham số kiểm soát ca (F-10-06; R-10-06-11…22). Trả về: kết quả kèm cấu hình mới. Tác dụng phụ: INSERT / UPDATE <c>ShiftSetting</c> (một dòng mỗi khách sạn), nhật ký một dòng mỗi trường đổi.</summary>
    /// <param name="model">Lệnh Lưu tham số.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Lưu.</returns>
    Task<APIResponse<ShiftSettingSaveResultDTO>> SaveSetting(SaveShiftSettingCommand model, CancellationToken ct = default);
}
