namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả K72 / CMD-07 (gộp khách). Lưu ở <c>CommandRequest.ResultJson</c> nên CHỈ Id + mã + vướng.</summary>
public class CustomerMergeResultDTO : ICommandRequestResult
{
    /// <summary>Hồ sơ giữ.</summary>
    public int KeepCustomerId { get; set; }

    /// <summary>Hồ sơ bị gộp.</summary>
    public int MergedCustomerId { get; set; }

    /// <summary>Vướng (GATE_BLOCKED: toàn bộ; thành công: cảnh báo đã chấp nhận).</summary>
    public List<CustomerGateIssueDTO> Issues { get; set; } = [];

    /// <summary>Nguồn đã cắt danh sách.</summary>
    public List<string> TruncatedSources { get; set; } = [];

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
