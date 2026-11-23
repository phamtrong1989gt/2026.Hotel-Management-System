using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số danh sách khoá của MỘT phòng (GET SearchPaged, Export; R-02-06-28): <see cref="RoomId"/> BẮT BUỘC (phòng khách sạn khác ⇒ 403) · <see cref="Type"/> · <see cref="State"/> (chip Tất cả · Đang hiệu lực · Đã đóng) + phân trang / sắp của <see cref="BaseSearchPagedCommand"/>.
/// </summary>
public class RoomBlockSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Phòng cần xem khoá — bắt buộc (thiếu ⇒ lỗi dưới ô RoomId).</summary>
    public int? RoomId { get; set; }

    /// <summary>Lọc theo loại khoá (một giá trị); trống = cả hai loại.</summary>
    public ERoomBlockType? Type { get; set; }

    /// <summary>Lọc theo trạng thái (chip): <see cref="ERoomBlockState.Open"/> = <c>ActualEndDate</c> trống, <see cref="ERoomBlockState.Closed"/> = đã đóng; trống = Tất cả. KHÔNG phải cột của entity ⇒ <see cref="SearchIgnoreAttribute"/>, dịch vụ dựng điều kiện riêng.</summary>
    [SearchIgnore]
    public ERoomBlockState? State { get; set; }
}
