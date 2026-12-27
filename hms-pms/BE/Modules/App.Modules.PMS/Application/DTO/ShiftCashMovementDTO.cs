using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khoản Nộp két / Chi tiền mặt ở phần 5a / 5b của báo cáo bàn giao (R-10-05-22 / 25). Dấu «sau lần đếm đầu» tính ra khi hiển thị, không lưu cột.</summary>
public class ShiftCashMovementDTO
{
    /// <summary>Mã khoản.</summary>
    public int Id { get; set; }

    /// <summary>Loại khoản.</summary>
    public EShiftCashMovementType Type { get; set; }

    /// <summary>Giờ ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc ghi khoản (cột <c>ShiftCashMovement.BusinessDate</c>, cùng nguồn với «Ca của tôi»; hiển thị «ngày hệ thống + giờ»); trống với khoản cũ.</summary>
    public DateTime? BusinessDate { get; set; }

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

    /// <summary>Người xác nhận / từ chối (tên theo lõi).</summary>
    public string? DecidedByName { get; set; }

    /// <summary>Ghi chú xác nhận / từ chối.</summary>
    public string? DecisionNote { get; set; }

    /// <summary>Nhãn «Ghi sau lần đếm đầu».</summary>
    public bool WrittenAfterFirstCount { get; set; }

    /// <summary>Nhãn «Huỷ sau lần đếm đầu».</summary>
    public bool VoidedAfterFirstCount { get; set; }
}
