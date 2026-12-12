using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// ĐIỂM NỐI HẸP của Folio (MOD-08) cho phí huỷ của MOD-06 (F-06-08 R-06-08-10…14, R-06-08-28; F-08-02 R-08-02-5; A-113 mục 4): ghi MỘT giao dịch Revenue của dịch vụ gán <c>CANCEL_FEE</c> cho phòng-đơn Booked,
/// trong TX-05 của chính Folio (khoá <c>TimeSystem</c> chia sẻ → khoá đơn → kiểm → ghi → <c>CommandRequest</c>). Dịch vụ gán <c>CANCEL_FEE</c> bị chặn ở lệnh ghi dịch vụ thường (<c>PostService</c>, R-08-02-5) nên
/// đây là đường DUY NHẤT trước khi huỷ. Reservation gọi trong tiến trình (A-08), KHÔNG tự ghi bảng <c>Transaction</c>.
/// </summary>
public interface IFolioCancelFeePoster
{
    /// <summary>
    /// Hàm làm gì: ghi phí huỷ cho phòng-đơn Booked của đơn không tạm giữ. Tham số: <paramref name="request"/> — đơn, phòng-đơn, số tiền, bill đích, ngày hệ thống đã hiện, mã chống gửi trùng; <paramref name="ct"/> — token huỷ.
    /// Trả về: phản hồi ghi tiền của Folio (Id giao dịch, số dư bill đích) hoặc từ chối có mã (<c>FEE_AMOUNT_INVALID</c> · <c>FEE_BINDING_MISSING</c> · <c>HOLD_NO_FEE</c> · <c>ERR-STATE</c> · <c>ERR-DAY</c> · <c>ERR-INPUT</c> · <c>ERR-BUSY</c> · <c>ERR-DUP</c>).
    /// Tác dụng phụ: INSERT <c>Transaction</c> (<c>CANCEL_FEE</c>), <c>adm.Log</c>, <c>CommandRequest</c> — commit riêng (TX-05), KHÔNG đổi phòng-đơn.
    /// </summary>
    /// <param name="request">Lệnh ghi phí huỷ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> PostCancelFeeAsync(FolioCancelFeeRequest request, CancellationToken ct = default);

    /// <summary>
    /// Số tiền sẽ vào bill khi ghi phí huỷ <paramref name="fee"/> (thuế, phí phục vụ, cờ giá đã gồm thuế của dịch vụ gán <c>CANCEL_FEE</c>); chưa gán dịch vụ ⇒ trả đúng <paramref name="fee"/>.
    /// Chỉ đọc — dùng để biết trước cổng huỷ có từ chối không.
    /// </summary>
    Task<decimal> QuoteCancelFeeTotalAsync(decimal fee, CancellationToken ct = default);
}
