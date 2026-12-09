namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả tạo đơn (K01). Lưu ở <c>CommandRequest.ResultJson</c> chỉ Id + mã (gửi lại cùng <c>RequestId</c> ⇒ <c>ERR-DUP</c> kèm đơn cũ). <see cref="Warnings"/> là cảnh báo mềm (đơn trùng, sức chứa — vượt Tồn KHÔNG còn là cảnh báo từ 2026-12-04: <c>HET_PHONG</c> chặn, decisions #95).</summary>
public class ReservationSaveResultDTO : ICommandRequestResult
{
    public int ReservationId { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public List<int> ReservationRoomIds { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public bool IsDuplicate { get; set; }

    /// <summary>Id giao dịch đặt cọc ghi cùng lệnh tạo đơn (R-06-02-36); null khi không cọc.</summary>
    public int? DepositTransactionId { get; set; }
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;

    /// <summary>
    /// Chỉ khi <see cref="ResultCode"/> = <c>HET_PHONG</c> (ĐỔI 2026-12-04 theo dev — không cho đặt vượt, decisions #95): MỖI loại phòng thiếu một mục (ô, chỉ số dòng, số trống, khoảng, câu) để giao diện
    /// gắn lỗi dưới ô Số phòng của đúng dòng; null ở mọi kết quả khác (không vào <c>CommandRequest.ResultJson</c> của lần OK).
    /// </summary>
    public List<ReservationStockShortageDTO>? StockShortages { get; set; }
}
