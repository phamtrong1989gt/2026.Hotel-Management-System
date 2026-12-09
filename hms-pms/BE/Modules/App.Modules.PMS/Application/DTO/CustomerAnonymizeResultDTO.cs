namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả K71 (ẩn danh hoá một khách). Lưu ở <c>CommandRequest.ResultJson</c> nên CHỈ Id + mã + vướng (vướng không dữ liệu cá nhân).</summary>
public class CustomerAnonymizeResultDTO : ICommandRequestResult
{
    /// <summary>Khách.</summary>
    public int CustomerId { get; set; }

    /// <summary>Vướng (khi GATE_BLOCKED: toàn bộ vướng; khi thành công: vướng cảnh báo đã chấp nhận).</summary>
    public List<CustomerGateIssueDTO> Issues { get; set; } = [];

    /// <summary>Nguồn đã cắt danh sách.</summary>
    public List<string> TruncatedSources { get; set; } = [];

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
