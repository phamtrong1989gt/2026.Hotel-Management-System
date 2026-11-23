using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Ngừng dùng / Dùng lại ca (POST DeactivateShiftDefinition · ReactivateShiftDefinition; R-10-09-10, 15, 16) — DÙNG CHUNG cho hai endpoint: HƯỚNG đổi do ENDPOINT quyết định, lệnh KHÔNG mang cờ bool (lessons #13: cờ bị bỏ trường sẽ lặng lẽ đảo trạng thái).
/// Hai lệnh chỉ đổi <c>IsActive</c> cùng <c>UpdatedDate</c> / <c>UpdatedUser</c>; KHÔNG hộp xác nhận ở giao diện (UI-10-09-3).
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
}
