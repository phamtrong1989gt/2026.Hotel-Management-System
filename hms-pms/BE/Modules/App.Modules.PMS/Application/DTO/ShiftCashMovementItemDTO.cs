using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một khoản Nộp két / Chi tiền mặt (M1 hai bảng, M5 hộp xem; R-10-08-24 / 25 / 27). Dấu «Ghi / Huỷ sau lần đếm đầu» tính ra khi đọc (không lưu cột).
/// ĐẾM MÙ (R-10-08-9): chỉ từng khoản — KHÔNG tổng, KHÔNG tiền kỳ vọng. Dịch vụ gán tường minh từng trường (không qua Mapster).
/// </summary>
public class ShiftCashMovementItemDTO
{
    /// <summary>Mã khoản.</summary>
    public int Id { get; set; }

    /// <summary>Mã ca.</summary>
    public int ShiftId { get; set; }

    /// <summary>Loại khoản.</summary>
    public EShiftCashMovementType Type { get; set; }

    /// <summary>Số tiền.</summary>
    public decimal Amount { get; set; }

    /// <summary>Lý do.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Người nhận (chỉ Nộp két).</summary>
    public string? Recipient { get; set; }

    /// <summary>Đã huỷ.</summary>
    public bool IsVoided { get; set; }

    /// <summary>Lý do huỷ.</summary>
    public string? VoidReason { get; set; }

    /// <summary>Trạng thái xác nhận (trống / Chờ / Đã xác nhận / Bị từ chối).</summary>
    public EShiftCashApprovalStatus? ApprovalStatus { get; set; }

    /// <summary>Người xác nhận / từ chối.</summary>
    public int? DecidedByUserId { get; set; }

    /// <summary>Tên người xác nhận / từ chối.</summary>
    public string? DecidedByName { get; set; }

    /// <summary>Giờ xác nhận / từ chối.</summary>
    public DateTime? DecidedAt { get; set; }

    /// <summary>Ngày hệ thống lúc xác nhận / từ chối (hiển thị «ngày hệ thống + giờ trong ngày»); trống với khoản cũ.</summary>
    public DateTime? DecidedBusinessDate { get; set; }

    /// <summary>Ghi chú xác nhận / từ chối.</summary>
    public string? DecisionNote { get; set; }

    /// <summary>Giờ ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc ghi khoản (hiển thị «ngày hệ thống + giờ»); trống với khoản cũ.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Người chi (= chủ ca).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người chi theo lõi (tên hiển thị, ảnh) — ánh xạ bằng <c>IUserMappingService</c>.</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Giờ huỷ.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc huỷ (hiển thị); trống với khoản cũ hoặc chưa huỷ.</summary>
    public DateTime? VoidedBusinessDate { get; set; }

    /// <summary>Người huỷ.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Tên người huỷ.</summary>
    public string? VoidedByName { get; set; }

    /// <summary>Nhãn «Ghi sau lần đếm đầu» (R-10-08-27).</summary>
    public bool WrittenAfterFirstCount { get; set; }

    /// <summary>Nhãn «Huỷ sau lần đếm đầu» (R-10-08-27).</summary>
    public bool VoidedAfterFirstCount { get; set; }

    /// <summary>Khoản do CHÍNH người xem chi ⇒ khoá Xác nhận / Từ chối (R-10-08-15).</summary>
    public bool IsMine { get; set; }

    /// <summary>Trạng thái ca của khoản (khoá Huỷ khi ca không Open).</summary>
    public EShiftStatus ShiftStatus { get; set; }
}
