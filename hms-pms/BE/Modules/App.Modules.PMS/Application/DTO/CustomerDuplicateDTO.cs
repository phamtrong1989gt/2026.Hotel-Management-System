namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khách trùng cho hộp cảnh báo (R-03-03-25) — chỉ khách của khách sạn của vai trò.</summary>
public class CustomerDuplicateDTO
{
    /// <summary>Id khách.</summary>
    public int Id { get; set; }

    /// <summary>Họ tên.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Số giấy tờ nguyên văn.</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Quốc tịch.</summary>
    public int NationalityId { get; set; }

    /// <summary>Tên quốc tịch.</summary>
    public string NationalityName { get; set; } = string.Empty;

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Tiêu chí khớp.</summary>
    public ECustomerDuplicateType MatchType { get; set; }

    /// <summary>Chữ của tiêu chí.</summary>
    public string MatchTypeName { get; set; } = string.Empty;

    /// <summary>true = dòng này CHẶN thêm mới (chế độ thêm, trùng giấy tờ và quốc tịch — ẩn «Vẫn tạo mới», R-03-03-26).</summary>
    public bool IsBlocking { get; set; }
}
