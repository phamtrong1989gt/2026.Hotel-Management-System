using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh ghi phí huỷ cho phòng-đơn Booked (POST ChargeCancelFee; M06-F08-CHARGE_CANCEL_FEE, F-06-08 R-06-08-10…14). Ghi QUA Folio (TX-05 riêng); <c>RequestId</c> RIÊNG, khác lệnh Huỷ.</summary>
public class ChargeCancelFeeCommand
{
    /// <summary>Phòng-đơn bị huỷ.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Phí huỷ — số nguyên đồng 1…9.999.999.999.999.</summary>
    public decimal? FeeAmount { get; set; }

    /// <summary>Folio chịu ghi (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) đích.</summary>
    public int? Page { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (bắt buộc).</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
