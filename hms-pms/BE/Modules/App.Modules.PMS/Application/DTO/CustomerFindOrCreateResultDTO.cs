namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả CMD-04. CHỈ Id và cờ nghiệp vụ — không dữ liệu cá nhân nên được lưu nguyên vào <c>CommandRequest.ResultJson</c> để trả lại khi gửi lại cùng <c>RequestId</c>.
/// </summary>
public class CustomerFindOrCreateResultDTO : ICommandRequestResult
{
    /// <summary>Kết quả nghiệp vụ.</summary>
    public ECustomerCommandOutcome Outcome { get; set; }

    /// <summary>Khách (trống ở <c>Duplicate</c> và ở <c>Created</c> của chế độ Check).</summary>
    public int? CustomerId { get; set; }

    /// <summary>Họ tên gửi vào khác họ tên đang lưu (chỉ cờ, không chặn — R-03-03-46).</summary>
    public bool NameMismatch { get; set; }

    /// <summary>Ứng viên trùng (tối đa 20 — R-03-03-47).</summary>
    public List<int> CandidateIds { get; set; } = [];

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
