using System.ComponentModel.DataAnnotations;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hạng khách (MOD-01 · F-01-02) — danh mục DÙNG CHUNG phân loại khách (mặc định Thường, VIP, VVIP) cho Quản trị viên; chỉ là nhãn CRM, không ảnh hưởng giá (R-01-02-11).
/// Bảng KHÔNG có <c>HotelId</c> (BR-M01-015, A-10). Hạng bật <see cref="IsHighlighted"/> là điều kiện để MOD-06 hiện banner nổi bật (R-01-02-12) — module này chỉ lưu và công bố cờ.
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất vĩnh viễn, không phân biệt hoa thường — R-01-02-3/4) → xoá THẬT khi không còn <see cref="Customer"/> tham chiếu (R-01-02-9, R-01-02-13).</para>
/// Phụ thuộc: <see cref="Customer"/> (chỉ đọc, để đếm <c>Customer.GuestClassId</c>). Nguồn DDL: <c>_architecture/sql-table/GuestClass.sql</c>.
/// </summary>
[CategorySql(DtoTypeName = "MinGuestClassDTO")]   // categoryData.GuestClasses (module.yaml categoryData.sqlCache — R-01-02-7: giữ MỌI bản ghi, bên dùng tự ẩn Status = false)
public class GuestClass : IAggregateRoot
{
    /// <summary>Khoá chính (IDENTITY). Sắp mặc định giảm dần (R-01-02-18, BR-M01-040).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Mã hạng — duy nhất vĩnh viễn; chữ không dấu, chữ số, <c>_</c>, <c>-</c>; SỬA ĐƯỢC sau khi tạo (R-01-02-1/3/6, BR-M01-001/002/008/048).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hạng — duy nhất vĩnh viễn, không phân biệt hoa thường (R-01-02-2/4, BR-M01-003/004).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Ghi chú (tuỳ chọn, nhiều dòng) — R-01-02-10, BR-M01-019.</summary>
    [MaxLength(2000)]
    public string? Note { get; set; }

    /// <summary>Cờ nổi bật — bit, mặc định tắt; công bố cho module khác (VW-10); module này chỉ lưu (R-01-02-12, BR-M01-021).</summary>
    public bool IsHighlighted { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-01-02-7, BR-M01-009, A-60); mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo; dữ liệu nạp khởi tạo ghi 0 (= Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-01-02-15).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-01-02-15).</summary>
    public int? UpdatedUser { get; set; }
}
