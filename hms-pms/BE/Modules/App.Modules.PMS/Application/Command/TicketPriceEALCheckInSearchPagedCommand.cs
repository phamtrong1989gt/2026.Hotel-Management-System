using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Bộ lọc + phân trang của danh sách tiêu đề phụ phí (R-04-03-25/26): tìm ở tiêu đề cột Tên, Loại phòng, Nhóm nguồn khách, Hoạt động.
/// </summary>
public class TicketPriceEALCheckInSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Từ khoá tìm Tên — không phân biệt hoa thường và dấu, ký tự đặc biệt là ký tự thường (R-04-03-26). <c>SearchIgnore</c>: điều kiện do repository dựng, không dùng so chuỗi mặc định.</summary>
    [SearchIgnore]
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc theo loại phòng (trống = mọi loại).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Lọc theo nhóm nguồn khách (trống = mọi nhóm).</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Lọc theo Hoạt động (trống = tất cả).</summary>
    public bool? IsActive { get; set; }
}
