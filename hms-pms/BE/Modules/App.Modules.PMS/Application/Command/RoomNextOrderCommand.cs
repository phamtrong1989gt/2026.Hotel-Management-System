using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh lấy Thứ tự điền sẵn (GET GetNextOrder; R-02-05-8): <c>Order</c> lớn nhất của các phòng CÙNG TẦNG + 1 (1 khi tầng chưa có phòng).</summary>
public class RoomNextOrderCommand
{
    /// <summary>Tầng cần tính — bắt buộc, cùng khách sạn.</summary>
    [Required(ErrorMessage = "Tầng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tầng không hợp lệ")]
    public int? FloorId { get; set; }
}
