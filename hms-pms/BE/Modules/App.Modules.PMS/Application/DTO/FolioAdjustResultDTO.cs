namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả xem trước / ghi của Điều chỉnh sau Check-out (F-08-08; M21–M23): điều kiện mở, bill mặc định, các dòng đã tính, bill bị chạm và mã giao dịch đã ghi. Bản lưu ở <c>CommandRequest.ResultJson</c> là bản MỎNG (Id và số).
/// </summary>
public class FolioAdjustResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Đơn thoả điều kiện mở (R-08-08-3).</summary>
    public bool Eligible { get; set; }

    /// <summary>Thông điệp khi không thoả (M23).</summary>
    public string? NotEligibleMessage { get; set; }

    /// <summary>Ngày hệ thống (ExpectedDate của lần ghi).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Bill điều chỉnh mặc định của sổ quỹ chung (R-08-08-15).</summary>
    public int? DefaultPage { get; set; }

    /// <summary>Tổng Balance của đơn hiện tại.</summary>
    public decimal OrderBalance { get; set; }

    /// <summary>Đơn có đối tác khác Khách lẻ (Receivable dùng được cho dòng cân).</summary>
    public bool CanUseReceivable { get; set; }

    /// <summary>CF-10 (trần dòng một lần gọi).</summary>
    public int MaxLines { get; set; }

    /// <summary>Các dòng đã tính (kể cả dòng cân).</summary>
    public List<FolioAdjustLineDTO> Lines { get; set; } = [];

    /// <summary>Các bill bị chạm.</summary>
    public List<FolioAdjustBillDTO> Bills { get; set; } = [];

    /// <summary>Mã các giao dịch đã ghi (theo thứ tự dòng).</summary>
    public List<int> TransactionIds { get; set; } = [];
}
