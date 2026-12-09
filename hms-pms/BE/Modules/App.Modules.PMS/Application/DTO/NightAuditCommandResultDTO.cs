namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả lệnh Đóng ngày / Mở lại ngày (POST CloseDay / ReopenDay). <c>ResultCode</c>: <c>OK</c> · <c>ERR-DUP</c> (gửi lại cùng <c>RequestId</c>) · <c>ERR-STATE</c> · mã từ chối riêng (<c>ERR-DAY</c>, <c>ERR-BUSY</c>, <c>GATE_BLOCKED</c> …).
/// Bị chặn ở cổng ⇒ <see cref="Preview"/> / <see cref="ReopenPreview"/> mang danh sách đủ của lượt xem trước KHÔNG khoá chạy sau rollback (R-11-02-38).
/// </summary>
public class NightAuditCommandResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Id dòng <c>NightAuditLog</c> vừa ghi.</summary>
    public int? LogId { get; set; }

    /// <summary>Ngày của dòng nhật ký (Close: ngày vừa đóng; Reopen: ngày được mở lại).</summary>
    public DateTime? ActionDate { get; set; }

    /// <summary>Ngày hệ thống sau lệnh.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Mã kiểm còn thiếu lý do (ERR-STATE của Đóng ngày).</summary>
    public List<string> MissingReasonCodes { get; set; } = [];

    /// <summary>Số vướng Chặn (GATE_BLOCKED).</summary>
    public int BlockCount { get; set; }

    /// <summary>Lượt xem trước sau khi bị chặn (GATE_BLOCKED của Đóng ngày).</summary>
    public NightAuditClosePreviewDTO? Preview { get; set; }

    /// <summary>Lượt xem trước sau khi bị chặn (GATE_BLOCKED của Mở lại ngày).</summary>
    public NightAuditReopenPreviewDTO? ReopenPreview { get; set; }

    /// <summary>Lượt xem trước Sửa ngày hệ thống KHÔNG khoá khi SetDate bị chặn ở GATE-06 (R-11-05-11, đợt 3).</summary>
    public NightAuditSetDatePreviewDTO? SetDatePreview { get; set; }
}
