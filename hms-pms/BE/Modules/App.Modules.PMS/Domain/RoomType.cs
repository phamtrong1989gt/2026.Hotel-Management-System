using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại phòng (MOD-02 · F-02-04) — danh mục các hạng phòng (Standard, Deluxe…) của MỘT khách sạn: đơn vị cấu hình giá (MOD-04) và thứ khách chọn khi đặt phòng theo hạng (MOD-06); độc lập với khu vực và tầng.
/// <see cref="Room"/>, <see cref="ReservationRoom"/>, <see cref="RoomMoveHistory"/>, <see cref="TicketPriceForDay"/>, <see cref="TicketPriceForHour"/>, <see cref="TicketPriceEALCheckIn"/> và <see cref="NightAuditAvailability"/> tham chiếu theo <c>Id</c> (đếm DC-12 — R-02-04-13, R-02-04-20).
/// Entity THEO KHÁCH SẠN (A-10, A-84): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục (cache lõi theo tên kiểu, dùng chung mọi khách sạn).
/// <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến sau khi tạo (R-02-04-1).
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất THEO KHÁCH SẠN, không phân biệt hoa thường, tính cả Ngừng sử dụng — R-02-04-4/5/6); Sức chứa 1..20 và Thứ tự 0..9999 kiểm ở máy chủ (R-02-04-7/8);
/// chặn Ngừng sử dụng khi còn phòng đang Sử dụng (R-02-04-11); xoá THẬT khi không còn tham chiếu ở 8 cột của 7 bảng (R-02-04-13/20); xuất / nhập Excel và thao tác hàng loạt.</para>
/// Nguồn DDL: <c>_architecture/sql-table/RoomType.sql</c>. KHÔNG có cột mã loại phòng của kênh bán (R-02-04-10).
/// </summary>
public class RoomType : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh khi thêm (giá trị client gửi bị bỏ), bất biến sau khi tạo (R-02-04-1, BR-M02-001/002).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã loại phòng — bắt buộc, ≤ 50, đã bỏ khoảng trắng đầu / cuối; duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, kể cả Ngừng sử dụng; SỬA ĐƯỢC sau khi tạo (R-02-04-2/4/5/6, BR-M02-005/151).</summary>
    [SearchDefaultSort(order: 2, direction: "asc")]   // thứ tự mặc định Order tăng dần rồi Code tăng dần (R-02-04-17)
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng — bắt buộc, ≤ 200, đã bỏ khoảng trắng đầu / cuối; duy nhất THEO KHÁCH SẠN như <see cref="Code"/> (R-02-04-3/4/5/6, BR-M02-006/151).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sức chứa mặc định — số nguyên 1..20 (CHECK <c>CK_RoomType_GuestNumber</c>); điền sẵn 2 ở giao diện / nhập Excel, máy chủ KHÔNG có mặc định ngầm (R-02-04-7, BR-M02-030).</summary>
    public int GuestNumber { get; set; } = 2;

    /// <summary>Thứ tự hiển thị — số nguyên 0..9999 (CHECK <c>CK_RoomType_Order</c>), KHÔNG bắt buộc duy nhất; KHÔNG tự tăng khi lưu (R-02-04-8/9, BR-M02-031).</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]
    public int Order { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-02-04-11/12/14, A-60); mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>
    /// «Không lưu trú» (A-186) — phòng cho thuê không ở qua đêm như hội trường, mặc định Tắt. Bật thì Check-in không bắt khách kèm giấy tờ (R-06-05-32), không lập hồ sơ khai báo lưu trú (R-07-01-52) và không đổi phòng qua lại với loại lưu trú (R-06-06-33);
    /// không đổi được khi loại phòng còn phòng-đơn Booked / Checkin (R-02-04-23).
    /// </summary>
    public bool IsNonLodging { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo (kể cả nhập Excel); RoomType không có dữ liệu nạp (R-02-04-19).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-02-04-15).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-02-04-15).</summary>
    public int? UpdatedUser { get; set; }
}
