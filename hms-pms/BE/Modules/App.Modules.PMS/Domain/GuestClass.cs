using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hạng khách (MOD-01 · F-01-02) — danh mục của MỘT khách sạn (A-97), phân loại khách của khách sạn đó (ví dụ Thường, VIP, VVIP) cho Quản trị viên; chỉ là nhãn CRM, không ảnh hưởng giá (R-01-02-11).
/// Entity THEO KHÁCH SẠN (A-84, A-97): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến sau khi tạo (R-01-02-17).
/// Hạng bật <see cref="IsHighlighted"/> là điều kiện để MOD-06 hiện banner nổi bật (R-01-02-12) — module này chỉ lưu và công bố cờ.
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất vĩnh viễn TRONG khách sạn, không phân biệt hoa thường — R-01-02-3/4) → xoá THẬT khi không còn <see cref="Customer"/> của khách sạn tham chiếu (R-01-02-9, R-01-02-13).</para>
/// Phụ thuộc: <see cref="Customer"/> (chỉ đọc, để đếm <c>Customer.GuestClassId</c>). Nguồn DDL: <c>_architecture/sql-table/GuestClass.sql</c>.
/// </summary>
public class GuestClass : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY). Sắp mặc định giảm dần (R-01-02-18, BR-M01-040).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu bản ghi (A-97) — repository đặt từ ngữ cảnh khi thêm (client không gửi, A-83), bất biến sau khi tạo (R-01-02-17).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã hạng — duy nhất vĩnh viễn theo khách sạn; chữ không dấu, chữ số, <c>_</c>, <c>-</c>; SỬA ĐƯỢC sau khi tạo (R-01-02-1/3/6, BR-M01-001/002/008/048).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hạng — duy nhất vĩnh viễn theo khách sạn, không phân biệt hoa thường (R-01-02-2/4, BR-M01-003/004).</summary>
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
