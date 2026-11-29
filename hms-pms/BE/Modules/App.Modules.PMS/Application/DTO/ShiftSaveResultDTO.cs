using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả MỘT lệnh ghi của ca (Mở ca · Sửa tiền đầu ca · Đóng ca · Rút yêu cầu · Duyệt · Từ chối · Đóng cưỡng bức): <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> (gửi lại) / <c>ERR-STATE</c> / mã từ chối riêng (R-10-01-20 / 21).
/// Đếm mù (R-10-01-31): các số tiền kỳ vọng / đếm / chênh lệch CHỈ có khi ca đã Closed; ca chưa đóng KHÔNG trả chúng. Lưu theo <c>RequestId</c> ở <c>CommandRequest.ResultJson</c> nên chỉ chứa dữ liệu của chính kết quả.
/// </summary>
public class ShiftSaveResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Mã ca vừa tạo / đổi.</summary>
    public int ShiftId { get; set; }

    /// <summary>Trạng thái ca sau lệnh.</summary>
    public EShiftStatus Status { get; set; }

    /// <summary>Mã yêu cầu đóng ca vừa tạo / đổi (nếu có).</summary>
    public int? CloseRequestId { get; set; }

    /// <summary>Đóng ca vượt ngưỡng: đã gửi yêu cầu duyệt, ca CHƯA đóng (R-10-02-27).</summary>
    public bool NeedsApproval { get; set; }

    /// <summary>Thông điệp hiển thị kèm kết quả (ví dụ câu vượt ngưỡng).</summary>
    public string? Message { get; set; }

    /// <summary>Tiền kỳ vọng — CHỈ khi ca đã Closed.</summary>
    public decimal? ExpectedCash { get; set; }

    /// <summary>Tiền đếm — CHỈ khi ca đã Closed.</summary>
    public decimal? CountedCash { get; set; }

    /// <summary>Chênh lệch — CHỈ khi ca đã Closed.</summary>
    public decimal? Difference { get; set; }
}
