using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tra ô chọn phòng của hộp «Thêm phòng thông nhau» (GET SearchRooms; R-02-07-11, M6): CHỈ phòng đang Sử dụng, cùng khách sạn, khác chính phòng đang mở, chưa thông nhau với phòng đang mở; tìm theo mã phòng; phân trang + đếm ở máy chủ (mặc định 50, tối đa 100 — DC-14).
/// </summary>
public class RoomConnectionLookupCommand : BaseSearchPagedCommand
{
    /// <summary>Phòng đang mở — bắt buộc (để loại chính nó và các phòng đã thông nhau).</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Từ khoá tìm theo mã phòng (chứa).</summary>
    [MaxLength(50, ErrorMessage = "Từ khoá tối đa 50 ký tự")]
    public string Key { get; set; } = string.Empty;
}
