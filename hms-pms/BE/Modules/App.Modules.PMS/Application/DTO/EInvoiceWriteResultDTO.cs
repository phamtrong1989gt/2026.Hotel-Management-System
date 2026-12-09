using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lệnh ghi hoá đơn (DC-08 — <see cref="ICommandRequestResult"/>). <c>ResultJson</c> chỉ lưu bản mỏng (mã hoá đơn + trạng thái), KHÔNG cột người mua (R-09-01-53).</summary>
public class EInvoiceWriteResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Hoá đơn được tạo / đổi (k nháp khi tách).</summary>
    public List<int> InvoiceIds { get; set; } = [];

    /// <summary>Trạng thái sau lệnh (hoá đơn đầu).</summary>
    public EInvoiceStatus? Status { get; set; }

    /// <summary>Dấu cập nhật mới (so ExpectedStamp lần sửa sau).</summary>
    public DateTime? Stamp { get; set; }

    /// <summary>Vướng / cảnh báo (vướng Chặn khi Status false).</summary>
    public List<EInvoiceIssueDTO> Issues { get; set; } = [];

    /// <summary>Ký và phát hành: thông điệp pha hai khi chưa thành công (R-09-02-10).</summary>
    public string? Phase2Message { get; set; }

    /// <summary>Số nhóm khi vượt trần (gợi ý tách — R-09-01-10).</summary>
    public int? GroupCount { get; set; }
}
