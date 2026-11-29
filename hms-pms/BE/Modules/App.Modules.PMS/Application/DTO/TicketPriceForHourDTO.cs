using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tiêu đề giá giờ trả cho giao diện (R-04-02-24/28).</summary>
public class TicketPriceForHourDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng (tra cứu).</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Nhóm nguồn khách.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Tên nhóm nguồn khách (tra cứu).</summary>
    public string? PartnerGroupName { get; set; }

    /// <summary>Tên tiêu đề.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang tham gia tra giá.</summary>
    public bool IsActive { get; set; }

    /// <summary>Cách chọn mốc đang dùng của khách sạn — chỉ ở GetById / Create / Edit.</summary>
    public EHourTierMode? HourTierMode { get; set; }

    /// <summary>Số mốc của tiêu đề — chỉ ở GetById / Create / Edit; đang bật mà bằng 0 thì cảnh báo (R-04-02-28 a).</summary>
    public int? ItemCount { get; set; }

    /// <summary>Số giờ cuối của khoảng chưa có giá tính từ 1 (R-04-02-28 b); trống = không cảnh báo.</summary>
    public int? MissingToHour { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thông tin người tạo.</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Thông tin người sửa.</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
