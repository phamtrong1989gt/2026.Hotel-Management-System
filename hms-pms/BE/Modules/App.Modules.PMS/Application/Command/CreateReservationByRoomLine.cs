using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Số khách và giá thủ công của MỘT phòng đã chọn trong lệnh theo phòng (K02 — F-05-04 R-05-04-16, 19; ĐỔI 2026-12-08 theo dev: nhập theo TỪNG PHÒNG).
/// Phòng có mục ở đây thì dùng đúng giá trị của mục; phòng không có mục dùng giá trị chung của lệnh (<see cref="CreateReservationByRoomCommand.Adults"/>, <c>UseManualPrice</c>…).
/// </summary>
public class CreateReservationByRoomLine
{
    /// <summary>Phòng — phải nằm trong <see cref="CreateReservationByRoomCommand.RoomIds"/>, mỗi phòng nhiều nhất một mục.</summary>
    public int RoomId { get; set; }

    /// <summary>Số khách (người lớn) của phòng (0–100; trống = <c>RoomType.GuestNumber</c> của phòng).</summary>
    [Range(0, 100, ErrorMessage = "Số người lớn từ 0 đến 100.")]
    public int? Adults { get; set; }

    /// <summary>Bật giá thủ công của phòng (chỉ thuê ngày; cần quyền <c>Reservation/SetManualPrice</c>).</summary>
    public bool UseManualPrice { get; set; }

    /// <summary>Giá thủ công của phòng (đã gồm thuế phí) cho mọi đêm của phòng đó.</summary>
    public decimal? ManualPrice { get; set; }

    /// <summary>Lý do giá thủ công (bắt buộc khi bật, ≤ 500).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? ManualPriceReason { get; set; }
}
