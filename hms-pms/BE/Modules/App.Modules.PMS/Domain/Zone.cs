using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khu vực (MOD-02 · F-02-02) — danh mục khu vực của MỘT khách sạn (khu phòng nghỉ, bếp, SPA, khu khác) gắn cho tầng và phòng; <see cref="Floor"/> và <see cref="Room"/> tham chiếu theo <c>Id</c> (<c>Floor.ZoneId</c>, <c>Room.ZoneId</c> — R-02-02-10/11/13/14, DC-12).
/// Entity THEO KHÁCH SẠN (A-10, A-84): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục (cache lõi theo tên kiểu, dùng chung mọi khách sạn). <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến sau khi tạo (R-02-02-1).
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất THEO KHÁCH SẠN, không phân biệt hoa thường, tính cả Ngừng sử dụng — R-02-02-4/5/6); chặn đổi <see cref="Type"/> sang khác Hotel khi còn phòng (R-02-02-10); chặn Ngừng sử dụng khi còn tầng / phòng đang Sử dụng (R-02-02-11);
/// xoá THẬT khi không còn tầng / phòng tham chiếu (R-02-02-14); xuất / nhập Excel và thao tác hàng loạt.</para>
/// Phụ thuộc: <see cref="Floor"/>, <see cref="Room"/> (chỉ đọc, để đếm <c>ZoneId</c>). Nguồn DDL: <c>_architecture/sql-table/Zone.sql</c>.
/// </summary>
public class Zone : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh khi thêm (giá trị client gửi bị bỏ), bất biến sau khi tạo (R-02-02-1, BR-M02-001/002).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã khu vực — bắt buộc, ≤ 50, đã bỏ khoảng trắng đầu / cuối; duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, kể cả Ngừng sử dụng; SỬA ĐƯỢC sau khi tạo (R-02-02-2/4/5/6, BR-M02-005/008/151).</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]   // thứ tự mặc định Code tăng dần (R-02-02-18)
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khu vực — bắt buộc, ≤ 200, đã bỏ khoảng trắng đầu / cuối; duy nhất THEO KHÁCH SẠN như <see cref="Code"/> (R-02-02-3/4/5/6, BR-M02-006/151).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại khu vực (0 Hotel · 1 Kitchen · 2 SPA · 3 Other) — mặc định Other; CHỈ Hotel và đang Sử dụng mới gán được cho phòng (R-02-02-7/9, BR-M02-023/026).</summary>
    public EZoneType Type { get; set; } = EZoneType.Other;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-02-02-11/13/15, A-60); mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo (kể cả nhập Excel); Zone không có dữ liệu nạp (R-02-02-19).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-02-02-16).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-02-02-16).</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>
/// Loại khu vực (<c>tinyint</c>; MOD-02, BR-M02-023, enums.md): chỉ <see cref="Hotel"/> hiện trên sơ đồ phòng và gán được cho phòng (R-02-02-9); mặc định <see cref="Other"/>. Giá trị mới chỉ thêm ở cuối, không đổi số (CR-02).
/// Gói <c>categoryData.ZoneTypes</c> nuôi ô lọc cột Loại và ô chọn Loại ở giao diện (enum không phụ thuộc khách sạn).
/// </summary>
[CategoryEnum]
public enum EZoneType : byte
{
    /// <summary>Khu phòng nghỉ — hiện trên sơ đồ phòng, gán được cho phòng.</summary>
    [Display(Name = "Khu phòng nghỉ")]
    Hotel = 0,

    /// <summary>Bếp.</summary>
    [Display(Name = "Bếp")]
    Kitchen = 1,

    /// <summary>SPA.</summary>
    [Display(Name = "SPA")]
    SPA = 2,

    /// <summary>Khác — mặc định; không hiện trên sơ đồ phòng.</summary>
    [Display(Name = "Khác")]
    Other = 3,
}
