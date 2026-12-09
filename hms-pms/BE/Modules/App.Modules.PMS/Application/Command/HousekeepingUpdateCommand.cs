using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh cập nhật buồng phòng của MỘT phòng (POST Update — K65 M1; F-05-03 R-05-03-7, -8). Không <c>RequestId</c> (R-05-03-23): chống gửi lặp bằng kiểm «Không có thay đổi» (R-05-03-9).
/// <para>[Rule] Hai trạng thái khai <c>EHousekeepingStatus?</c> + <c>[Required]</c> (lessons #13): client bỏ trường ⇒ TỪ CHỐI, không lặng lẽ thành Dirty. Ghi chú KHÔNG khai <c>[MaxLength]</c> vì luật đếm SAU khi cắt đầu cuối — dịch vụ kiểm ≤ 500.</para>
/// </summary>
public class HousekeepingUpdateCommand
{
    /// <summary>Phòng.</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Trạng thái buồng phòng người dùng chọn (R-05-03-4).</summary>
    [Required(ErrorMessage = "Trạng thái buồng phòng không được để trống")]
    public EHousekeepingStatus? HousekeepingStatus { get; set; }

    /// <summary>Ghi chú buồng phòng (≤ 500 ký tự sau khi cắt đầu cuối; rỗng = xoá ghi chú — R-05-03-7). FE LUÔN gửi giá trị đang hiện trong ô.</summary>
    public string? HousekeepingNote { get; set; }

    /// <summary>Giá trị mong đợi = trạng thái lúc mở hộp (R-05-03-8).</summary>
    [Required(ErrorMessage = "Thiếu trạng thái buồng phòng lúc mở hộp")]
    public EHousekeepingStatus? ExpectedHousekeepingStatus { get; set; }
}
