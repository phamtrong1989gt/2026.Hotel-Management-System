using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lô «Đổi loại phòng» (POST BatchChangeRoomType; R-02-05-39, A-90 mục 2): MỘT loại phòng mới cho cả lô — «nhập MỘT giá trị» như <c>ServiceBatchRateRequest</c>. Loại phòng mới phải đang Sử dụng và cùng khách sạn; thiếu ⇒ từ chối CẢ LÔ trước khi chạm dòng nào.
/// Lõi băm khoá idempotency chỉ từ Id đã chọn ⇒ dịch vụ GHÉP giá trị vào <c>IdempotencyKey</c> (lessons #12).
/// </summary>
public class RoomBatchChangeTypeRequest : BatchActionRequest
{
    /// <summary>Loại phòng mới — bắt buộc (<c>int?</c> + <c>[Required]</c>, lessons #13: thiếu trường bị từ chối ở bind, không thành 0); thiếu ⇒ lỗi dưới ô «Loại phòng».</summary>
    [Required(ErrorMessage = "Loại phòng không được để trống")]
    public int? RoomTypeId { get; set; }
}
