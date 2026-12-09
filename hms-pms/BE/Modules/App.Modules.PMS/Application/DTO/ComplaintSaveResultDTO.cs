using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả MỘT lệnh ghi khiếu nại: <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> / <c>ERR-STATE</c> / mã từ chối / <c>COMPLAINT_DUPLICATE</c> (cảnh báo trùng mềm). Lưu theo <c>RequestId</c> ở <c>CommandRequest.ResultJson</c> nên chỉ chứa Id + trường nghiệp vụ (không tên người dùng, không mô tả).</summary>
public class ComplaintSaveResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Mã khiếu nại.</summary>
    public int ComplaintId { get; set; }

    /// <summary>Trạng thái sau lệnh.</summary>
    public EComplaintStatus? Status { get; set; }

    /// <summary>Mốc mới (UpdatedDate, hoặc CreatedDate khi vừa tạo) cho lệnh kế tiếp.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Giao dịch đền bù sau lệnh.</summary>
    public int? TransactionId { get; set; }

    /// <summary>Giao dịch hoàn tiền sau lệnh.</summary>
    public int? RefundTransactionId { get; set; }

    /// <summary>Số dư bill chịu ghi sau khi ghi đền bù (K55).</summary>
    public decimal? BillBalance { get; set; }

    /// <summary>Mã khiếu nại trùng nhỏ nhất (cảnh báo trùng — R-13-01-15).</summary>
    public int? DuplicateComplaintId { get; set; }
}
