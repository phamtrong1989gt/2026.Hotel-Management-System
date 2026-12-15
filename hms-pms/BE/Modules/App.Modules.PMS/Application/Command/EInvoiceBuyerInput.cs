using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Khối người mua của lệnh lập / sửa nháp (R-09-01-19…28). [PII] KHÔNG ghi đè <c>ToString</c>; không vào nhật ký (R-09-01-53).</summary>
public class EInvoiceBuyerInput
{
    /// <summary>Nguồn (bắt buộc — lessons #13).</summary>
    [Required(ErrorMessage = "Nguồn người mua không được để trống")]
    public EInvoiceBuyerSourceType? SourceType { get; set; }

    /// <summary>Mã đối tác / khách (nguồn 1 / 2).</summary>
    public int? SourceId { get; set; }

    /// <summary>Tên người mua (bắt buộc, ≤ 200).</summary>
    [MaxLength(200, ErrorMessage = "Tên người mua tối đa 200 ký tự")]
    public string? Name { get; set; }

    /// <summary>Mã số thuế (≤ 20).</summary>
    [MaxLength(20, ErrorMessage = "Mã số thuế tối đa 20 ký tự")]
    public string? TaxCode { get; set; }

    /// <summary>Địa chỉ (≤ 500).</summary>
    [MaxLength(500, ErrorMessage = "Địa chỉ tối đa 500 ký tự")]
    public string? Address { get; set; }

    /// <summary>Số giấy tờ (≤ 20).</summary>
    [MaxLength(20, ErrorMessage = "Số giấy tờ tối đa 20 ký tự")]
    public string? IdCard { get; set; }

    /// <summary>Loại giấy tờ.</summary>
    public EInvoiceBuyerIdType? IdType { get; set; }

    /// <summary>Mã đơn vị quan hệ ngân sách (≤ 7).</summary>
    [MaxLength(7, ErrorMessage = "Mã đơn vị quan hệ ngân sách tối đa 7 ký tự")]
    public string? BudgetUnitCode { get; set; }

    /// <summary>Kiểu người mua theo NĐ 254/2026 (bắt buộc khi lưu nháp — quyết định #38).</summary>
    public EInvoiceBuyerKind? Kind { get; set; }

    /// <summary>Quốc tịch của khách nước ngoài (danh mục quốc tịch).</summary>
    public int? NationalityId { get; set; }

    /// <summary>Email (≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Email tối đa 100 ký tự")]
    public string? Email { get; set; }
}
