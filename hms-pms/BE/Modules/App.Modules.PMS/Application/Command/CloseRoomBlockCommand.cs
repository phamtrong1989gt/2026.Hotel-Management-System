using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh ĐÓNG khoá = «Mở khoá» (POST CloseRoomBlock, quyền <c>RoomBlock/Close</c>; K80 — R-02-06-15 / 16). CHỈ mang Id khoá: KHÔNG <c>RequestId</c> (R-02-06-10 chỉ nêu lệnh khoá và gia hạn) nên <c>ERR-STATE</c> «Khoá này đã được đóng» KHÔNG lưu.
/// </summary>
public class CloseRoomBlockCommand
{
    /// <summary>Id khoá cần đóng — bắt buộc (kiểu «chưa chọn», lessons #13).</summary>
    [Required(ErrorMessage = "Khoá không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Khoá không hợp lệ")]
    public int? Id { get; set; }
}
