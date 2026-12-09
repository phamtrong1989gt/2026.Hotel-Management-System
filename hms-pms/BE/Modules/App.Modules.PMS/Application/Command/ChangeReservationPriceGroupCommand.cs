using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đổi nhóm nguồn khách của đơn (POST ChangePriceGroup; M06-F04-CHANGE_PRICE_GROUP, F-06-04 R-06-04-16; nhạy cảm, lý do bắt buộc).</summary>
public class ChangeReservationPriceGroupCommand
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Nhóm nguồn khách mới (cùng khách sạn).</summary>
    [Required(ErrorMessage = "Nhóm đối tác không được để trống")]
    public int? PartnerGroupId { get; set; }

    /// <summary>Lý do (bắt buộc, ≤ 500 sau khi cắt khoảng trắng).</summary>
    public string? Reason { get; set; }

    /// <summary>Trạng thái đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Dấu phiên bản: <c>UpdatedDate</c> của đơn lúc mở hộp (trống nếu chưa sửa lần nào).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
