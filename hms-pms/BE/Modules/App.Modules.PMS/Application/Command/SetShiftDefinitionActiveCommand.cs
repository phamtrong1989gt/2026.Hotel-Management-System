using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Ngừng dùng / Dùng lại ca (POST DeactivateShiftDefinition · ReactivateShiftDefinition; R-10-09-10, 15, 16) — DÙNG CHUNG cho hai endpoint: HƯỚNG đổi do ENDPOINT quyết định, lệnh KHÔNG mang cờ bool (lessons #13: cờ bị bỏ trường sẽ lặng lẽ đảo trạng thái).
/// Hai lệnh chỉ đổi <c>IsActive</c> cùng <c>UpdatedDate</c> / <c>UpdatedUser</c>; Ngừng dùng ca đang có ca làm việc CHƯA ĐÓNG thì phải mang <see cref="ConfirmUsed"/> (R-10-09-24, A-241); còn lại làm ngay.
/// </summary>
public class SetShiftDefinitionActiveCommand
{
    /// <summary>Id ca.</summary>
    [Required(ErrorMessage = "Id ca không hợp lệ")]
    [Range(1, int.MaxValue, ErrorMessage = "Id ca không hợp lệ")]
    public int? Id { get; set; }

    /// <summary><c>UpdatedDate</c> của ca lúc người dùng mở màn (khoá lạc quan — R-10-09-16); giữ NGUYÊN chuỗi nhận từ máy chủ.</summary>
    [Required(ErrorMessage = "Thiếu mốc thời gian của ca — hãy tải lại rồi làm lại.")]
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Mã ý định thao tác (≤ 64) — chống gửi trùng (R-10-09-15).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Người dùng đã xác nhận Ngừng dùng dù còn ca làm việc chưa đóng đang chọn ca này (R-10-09-24); Dùng lại thì bỏ qua cờ này.</summary>
    public bool ConfirmUsed { get; set; }
}
