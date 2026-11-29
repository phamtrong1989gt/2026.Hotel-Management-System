using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh xuất danh sách phòng-đơn của một đơn (POST ExportRooms; R-06-01-19): cùng bộ lọc của bảng, lý do tuỳ chọn (≤ 500 ký tự).</summary>
public class ReservationRoomExportCommand : ReservationRoomSearchCommand
{
    /// <summary>Lý do xuất (tuỳ chọn).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? Reason { get; set; }
}
