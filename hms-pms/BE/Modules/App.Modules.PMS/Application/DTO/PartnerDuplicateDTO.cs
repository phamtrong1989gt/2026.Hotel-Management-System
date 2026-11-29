namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đối tác trùng mềm trong hộp cảnh báo M4 (R-03-02-9): Mã · Tên · Mã số thuế · Điện thoại · Ngày tạo + cột nào trùng (để in đậm).</summary>
public class PartnerDuplicateDTO
{
    /// <summary>Id đối tác trùng.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế.</summary>
    public string? TaxCode { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Trùng Tên.</summary>
    public bool MatchName { get; set; }

    /// <summary>Trùng Mã số thuế.</summary>
    public bool MatchTaxCode { get; set; }

    /// <summary>Trùng Điện thoại.</summary>
    public bool MatchPhone { get; set; }
}
