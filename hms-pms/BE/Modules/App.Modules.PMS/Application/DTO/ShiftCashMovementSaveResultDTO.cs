using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả MỘT lệnh ghi khoản (Ghi · Huỷ · Xác nhận · Từ chối): <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> / <c>ERR-STATE</c> / mã từ chối riêng (R-10-08-22).
/// Lưu theo <c>RequestId</c> ở <c>CommandRequest.ResultJson</c> nên chỉ chứa Id + trường nghiệp vụ; ĐẾM MÙ: không tổng / tiền kỳ vọng.
/// </summary>
public class ShiftCashMovementSaveResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Mã khoản vừa ghi / đổi.</summary>
    public int MovementId { get; set; }

    /// <summary>Mã ca của khoản.</summary>
    public int ShiftId { get; set; }

    /// <summary>Trạng thái xác nhận sau lệnh (trống = không cần xác nhận).</summary>
    public EShiftCashApprovalStatus? ApprovalStatus { get; set; }

    /// <summary>Khoản đã huỷ sau lệnh.</summary>
    public bool IsVoided { get; set; }

    /// <summary>Khoản Chi vượt hạn mức CF-19, đang chờ người thứ hai (R-10-08-10).</summary>
    public bool OverLimit { get; set; }

    /// <summary>Hạn mức CF-19 đã áp (chỉ khi <see cref="OverLimit"/>) — để dựng lại câu cảnh báo khi phát lại ERR-DUP.</summary>
    public decimal? PayoutApprovalLimit { get; set; }
}
