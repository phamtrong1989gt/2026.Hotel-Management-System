using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh gán / sửa phòng của một phòng-đơn Booked (POST AssignRoom; K04, F-06-03 R-06-03-10/19). So sánh-rồi-ghi với <see cref="ExpectedStatus"/> và <see cref="ExpectedRoomId"/> (trống khi gán lần đầu).</summary>
public class AssignRoomCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Phòng muốn gán (cùng khách sạn, cùng loại, đang Sử dụng).</summary>
    public int? RoomId { get; set; }

    /// <summary>Trạng thái giao diện đã đọc (phải là Booked = 1).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Phòng giao diện đã đọc (trống khi gán lần đầu).</summary>
    public int? ExpectedRoomId { get; set; }

    /// <summary>Mã ý định thao tác (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
