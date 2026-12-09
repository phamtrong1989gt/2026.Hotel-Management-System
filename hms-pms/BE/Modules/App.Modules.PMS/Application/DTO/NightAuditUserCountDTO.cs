namespace App.Modules.PMS.Application.DTO;

/// <summary>Số vướng của một người trong một phần <c>CheckSummary</c> (<c>u&lt;mã&gt;=số</c>) hoặc phần còn lại (<c>khac=số</c>).</summary>
public class NightAuditUserCountDTO
{
    /// <summary>Khoá gốc (<c>u7</c> · <c>khac</c>).</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Mã người dùng (trống với <c>khac</c>).</summary>
    public int? UserId { get; set; }

    /// <summary>Tên người dùng (lõi).</summary>
    public string? UserName { get; set; }

    /// <summary>Số vướng.</summary>
    public int Count { get; set; }
}
