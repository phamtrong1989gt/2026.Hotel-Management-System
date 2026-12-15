using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối người mua (điền sẵn / chi tiết). [PII] dữ liệu cá nhân — chỉ trả cho người có quyền vào màn (D90).</summary>
public class EInvoiceBuyerDTO
{
    /// <summary>Nguồn.</summary>
    public EInvoiceBuyerSourceType SourceType { get; set; }

    /// <summary>Mã đối tác / khách.</summary>
    public int? SourceId { get; set; }

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế.</summary>
    public string? TaxCode { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Số giấy tờ (nguyên văn — D90).</summary>
    public string? IdCard { get; set; }

    /// <summary>Loại giấy tờ.</summary>
    public EInvoiceBuyerIdType? IdType { get; set; }

    /// <summary>Mã đơn vị quan hệ ngân sách.</summary>
    public string? BudgetUnitCode { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>Kiểu người mua (trống ở hoá đơn lập trước khi có kiểu).</summary>
    public EInvoiceBuyerKind? Kind { get; set; }

    /// <summary>Quốc tịch (khách nước ngoài).</summary>
    public int? NationalityId { get; set; }

    /// <summary>Tên quốc tịch chụp lúc lưu.</summary>
    public string? Nationality { get; set; }
}
