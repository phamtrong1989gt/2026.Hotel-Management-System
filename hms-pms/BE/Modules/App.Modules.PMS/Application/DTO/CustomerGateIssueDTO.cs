namespace App.Modules.PMS.Application.DTO;

/// <summary>Một vướng của GATE-11 (mã, thông điệp, mức — R-03-05-7, R-03-07-8). KHÔNG dữ liệu cá nhân: chỉ mã khách, mã nguồn, câu cố định kèm mã bản ghi.</summary>
public class CustomerGateIssueDTO
{
    /// <summary>Khách bị vướng.</summary>
    public int CustomerId { get; set; }

    /// <summary>Module trả vướng (vd «MOD-13», «MOD-03»).</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Mã vướng (vd <c>KHIEU_NAI_CHUA_DONG</c>, <c>QUA_THOI_GIAN</c>).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Thông điệp.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Mức.</summary>
    public ECustomerGateLevel Level { get; set; }

    /// <summary>Tên mức.</summary>
    public string LevelName { get; set; } = string.Empty;
}
