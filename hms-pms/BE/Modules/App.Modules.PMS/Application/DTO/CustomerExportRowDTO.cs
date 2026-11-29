using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// MỘT dòng xuất Excel danh sách khách (R-03-03-62). CỐ Ý KHÔNG có thuộc tính số giấy tờ và ngày sinh: cấu hình cột có sửa cũng không xuất được hai cột đó (có test canh).
/// <see cref="Id"/> để khung xuất khử trùng trang; <see cref="IsAnonymized"/> để bỏ khách đã ẩn danh hoá ở chế độ «Xuất đã chọn» — cả hai không phải cột của tệp.
/// </summary>
public class CustomerExportRowDTO
{
    /// <summary>Id (không phải cột).</summary>
    public int Id { get; set; }

    /// <summary>Họ tên.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Giới tính.</summary>
    public ESex Sex { get; set; }

    /// <summary>Quốc tịch (mã, không phải cột).</summary>
    public int NationalityId { get; set; }

    /// <summary>Tên quốc tịch.</summary>
    public string NationalityName { get; set; } = string.Empty;

    /// <summary>Loại giấy tờ.</summary>
    public EIdentificationType? IdentificationType { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Hạng khách (mã, không phải cột).</summary>
    public int? GuestClassId { get; set; }

    /// <summary>Tên hạng khách.</summary>
    public string GuestClassName { get; set; } = string.Empty;

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }

    /// <summary>Đã ẩn danh hoá (không phải cột).</summary>
    public bool IsAnonymized { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }
}
