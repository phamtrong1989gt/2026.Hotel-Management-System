using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lô «Gán ghi chú nâng cao» (POST BatchAssignNote; R-02-05-38): MỘT ghi chú đang Sử dụng cho cả lô; phòng đã có ghi chú ⇒ Bỏ qua «Đã gắn ghi chú này». KHÔNG đi qua GATE-08, KHÔNG xoá ghi chú đã gắn.
/// Dịch vụ GHÉP giá trị vào <c>IdempotencyKey</c> (lessons #12).
/// </summary>
public class RoomBatchAssignNoteRequest : BatchActionRequest
{
    /// <summary>Ghi chú nâng cao cần gắn — bắt buộc (<c>int?</c> + <c>[Required]</c>, lessons #13); thiếu ⇒ lỗi dưới ô «Ghi chú».</summary>
    [Required(ErrorMessage = "Ghi chú không được để trống")]
    public int? AdvancedNoteId { get; set; }
}
