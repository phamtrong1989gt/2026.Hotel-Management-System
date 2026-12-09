using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng của bảng «Thêm nhiều phòng» (R-06-11-18 / 19): số lượng N sinh N dòng lô; KHÔNG chọn phòng (xếp sau).</summary>
public class ReservationBatchAddRoomLine
{
    /// <summary>Loại phòng (bắt buộc, đang Sử dụng, cùng khách sạn).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Số lượng 1..(CF-10 trừ số phòng-đơn hiện có).</summary>
    public int? Quantity { get; set; }

    /// <summary>Ngày giờ nhận (bắt buộc; không nhỏ hơn ngày hệ thống).</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày giờ trả (bắt buộc; thuê ngày ⇒ sau ngày nhận).</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Người lớn 0..100 (trống = số khách chuẩn của loại phòng).</summary>
    public int? Adults { get; set; }

    /// <summary>Trẻ em 0..100.</summary>
    public int? Childrens { get; set; }

    /// <summary>Em bé 0..100.</summary>
    public int? Babies { get; set; }

    /// <summary>Bữa sáng — BẮT BUỘC gửi (bool có thể null + [Required]: client bỏ trường KHÔNG lặng lẽ thành «không» — lessons #13).</summary>
    [Required(ErrorMessage = "Thiếu ô Bữa sáng")]
    public bool? IsBreakfast { get; set; }
}
