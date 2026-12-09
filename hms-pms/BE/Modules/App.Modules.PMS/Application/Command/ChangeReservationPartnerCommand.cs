using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đổi đối tác của đơn (POST ChangePartner; M06-F04-CHANGE_PARTNER, F-06-04 R-06-04-18; nhạy cảm, lý do bắt buộc).</summary>
public class ChangeReservationPartnerCommand
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Đối tác mới (đang Sử dụng, cùng khách sạn).</summary>
    [Required(ErrorMessage = "Đối tác không được để trống")]
    public int? PartnerId { get; set; }

    /// <summary>
    /// (dev 2026-12-04 — hộp «Đổi đối tác» GỘP đổi nhóm, decisions #100) Nhóm đối tác chọn ở ô 1, TRƯỚC đối tác. Có giá trị mà đối tác không thuộc nhóm ⇒ <c>PARTNER_NOT_IN_GROUP</c>;
    /// trống ⇒ nhóm của đối tác (tương thích lệnh cũ). Nhóm của đơn đổi theo đối tác mới; đổi nhóm cần thêm quyền ChangePriceGroup.
    /// </summary>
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
