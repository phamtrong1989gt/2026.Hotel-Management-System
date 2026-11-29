using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Tiêu đề phụ phí đến sớm / về muộn (F-04-03). Các trường «chỉ chi tiết» (cách chọn mốc, số mốc, cảnh báo thiếu mốc) do dịch vụ gắn ở GetById / Create / Edit — danh sách để trống; KHÔNG nhúng danh sách mốc (R88).
/// </summary>
public class TicketPriceEALCheckInDTO
{
    /// <summary>Id tiêu đề.</summary>
    public int Id { get; set; }

    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng (dịch vụ gắn).</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Nhóm nguồn khách.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Tên nhóm nguồn khách (dịch vụ gắn).</summary>
    public string? PartnerGroupName { get; set; }

    /// <summary>Tên tiêu đề.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Hoạt động (tham gia tra phụ phí).</summary>
    public bool IsActive { get; set; }

    /// <summary>Chỉ chi tiết: cách chọn mốc đang dùng của khách sạn (chưa có tham số ⇒ mặc định) (R-04-03-32).</summary>
    public EHourTierMode? HourTierMode { get; set; }

    /// <summary>Chỉ chi tiết: số mốc «CheckIn sớm».</summary>
    public int? CheckInSomItemCount { get; set; }

    /// <summary>Chỉ chi tiết: số mốc «CheckOut muộn».</summary>
    public int? CheckOutMuonItemCount { get; set; }

    /// <summary>Chỉ chi tiết: có giá trị N ⇒ cảnh báo «chưa có giá cho số giờ tính từ 1 đến N» ở bảng đến sớm; trống = không cảnh báo (R-04-03-31).</summary>
    public int? CheckInSomMissingToHour { get; set; }

    /// <summary>Chỉ chi tiết: như <see cref="CheckInSomMissingToHour"/> cho bảng về muộn (R-04-03-31).</summary>
    public int? CheckOutMuonMissingToHour { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thông tin người tạo.</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Thông tin người sửa.</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
