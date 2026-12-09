using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả của MỘT bên đăng ký GATE-11: danh sách vướng + cờ cắt «danh sách có thể chưa đủ» (R-03-05-8, R-13-01-31 — kết quả hợp lệ, KHÔNG phải vướng chặn).
/// </summary>
public sealed class CustomerGateCheckResult
{
    /// <summary>Vướng tìm được (mức Chặn hoặc Cảnh báo).</summary>
    public List<CustomerGateIssueDTO> Issues { get; init; } = [];

    /// <summary><c>true</c> khi bên đăng ký dừng đọc giữa chừng vì hết CF-12 giây.</summary>
    public bool Truncated { get; init; }
}
