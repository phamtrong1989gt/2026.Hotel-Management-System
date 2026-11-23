using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khoá phòng (MOD-02 · F-02-06) — bảng DO MODULE KHÁC SỞ HỮU (module #12 RoomBlock); ở module Phòng (#11) chỉ là mô hình CHỈ ĐỌC để ĐẾM tham chiếu <c>RoomBlock.RoomId</c> (R-02-05-14, DC-12; luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, BR-M02-002): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>. Cột theo <c>_architecture/sql-table/RoomBlock.sql</c>; không khoá ngoại vật lý (A-60).
/// </summary>
public class RoomBlock : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Phòng cùng khách sạn (<see cref="Room.Id"/>); chỉ mục <c>IX_RoomBlock_RoomId</c> phục vụ đếm tham chiếu (DC-12).</summary>
    public int RoomId { get; set; }

    /// <summary>Loại khoá.</summary>
    public ERoomBlockType Type { get; set; }

    /// <summary>Lý do khoá — bắt buộc, ≤ 500, đã bỏ khoảng trắng đầu / cuối.</summary>
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Ngày bắt đầu khoá.</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Ngày cuối khoá dự kiến — bắt buộc khi <see cref="ERoomBlockType.OutOfOrder"/>, trống khi <see cref="ERoomBlockType.OutOfService"/>.</summary>
    public DateTime? PlannedEndDate { get; set; }

    /// <summary>Ngày cuối khoá thực tế — hệ thống ghi khi đóng; trống = đang hiệu lực.</summary>
    public DateTime? ActualEndDate { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
