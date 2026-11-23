using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nhóm đối tác / nhóm nguồn khách (MOD-03 · F-03-01) — danh mục nhóm của MỘT khách sạn (Khách lẻ, Đại lý, OTA…): khoá tra bảng giá khi đặt phòng và nhóm mà mỗi đối tác thuộc về; <see cref="Partner"/>, <see cref="Reservation"/>
/// và ba bảng giá (<see cref="TicketPriceForDay"/>, <see cref="TicketPriceForHour"/>, <see cref="TicketPriceEALCheckIn"/>) tham chiếu theo <c>Id</c> (<c>PartnerGroupId</c> — R-03-01-13, DC-12).
/// Entity THEO KHÁCH SẠN (A-10, A-84): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến sau khi tạo (R-03-01-1).
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất THEO KHÁCH SẠN, không phân biệt hoa thường, tính cả Ngừng sử dụng — R-03-01-5/6/8); cờ <see cref="IsOta"/> sửa mọi lúc (R-03-01-16); Ngừng sử dụng KHÔNG bị chặn (R-03-01-12);
/// xoá THẬT khi không còn tham chiếu (R-03-01-13/14); xuất / nhập Excel và thao tác hàng loạt; ô lọc Khách sạn đọc chéo CHỈ-ĐỌC (R-03-01-2).</para>
/// Nguồn DDL: <c>_architecture/sql-table/PartnerGroup.sql</c>.
/// </summary>
public class PartnerGroup : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY). Thứ tự mặc định của danh sách là <c>Id</c> giảm dần (fallback của lõi — R-03-01-20).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh khi thêm (giá trị client gửi bị bỏ), bất biến sau khi tạo (R-03-01-1, BR-M03-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã nhóm — bắt buộc, ≤ 50, đã bỏ khoảng trắng đầu / cuối; duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, kể cả Ngừng sử dụng; SỬA ĐƯỢC sau khi tạo (R-03-01-3/5/8/9, BR-M03-004/005).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhóm — bắt buộc, ≤ 200, đã bỏ khoảng trắng đầu / cuối; duy nhất THEO KHÁCH SẠN như <see cref="Code"/> (R-03-01-4/6/8, BR-M03-006/007).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true, mặc định khi thêm — R-03-01-10) / Ngừng sử dụng (false); tắt KHÔNG bị chặn (R-03-01-12); nhóm Ngừng sử dụng bị ẩn khỏi ô chọn mới ở module khác (R-03-01-11).</summary>
    public bool Status { get; set; } = true;

    /// <summary>Nhóm OTA (ô tick, mặc định false — R-03-01-16, BR-M03-184, D93): MOD-09 đọc để đặt người mua mặc định của hoá đơn đơn OTA; đổi mọi lúc, chỉ ảnh hưởng hoá đơn lập SAU ĐÓ.</summary>
    public bool IsOta { get; set; }

    /// <summary>Ngày tạo (R-03-01-18, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id tài khoản; 0 = Hệ thống — A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất; trống tới lần sửa đầu tiên (R-03-01-18).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất; trống tới lần sửa đầu tiên.</summary>
    public int? UpdatedUser { get; set; }
}
