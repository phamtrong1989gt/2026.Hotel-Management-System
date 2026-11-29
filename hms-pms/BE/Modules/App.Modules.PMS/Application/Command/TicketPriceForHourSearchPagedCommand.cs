using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc, phân trang, sắp xếp của danh sách tiêu đề giá giờ (R-04-02-24/25).</summary>
public class TicketPriceForHourSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Từ khoá tìm Tên — điều kiện riêng ở repository (không phân biệt hoa thường và dấu).</summary>
    [SearchIgnore]
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc theo loại phòng.</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Lọc theo nhóm nguồn khách.</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Lọc theo cờ Hoạt động (trống = tất cả).</summary>
    public bool? IsActive { get; set; }
}
