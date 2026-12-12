using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khoản Nộp két và Chi tiền mặt trong ca (MOD-10 · F-10-08, module #27 sở hữu): chỉ để đối soát tiền mặt của ca, KHÔNG phải giao dịch. ĐỢT 1 của #26: CHỈ model + repository, CHỈ ĐỌC (đếm khoản chi chờ xác nhận, <c>TotalDrop</c>, <c>TotalPayout</c>, phần 5a / 5b của báo cáo).
/// THEO KHÁCH SẠN (H1). Không có <c>Status</c> bit: dùng <see cref="IsVoided"/> và <see cref="ApprovalStatus"/>.
/// </summary>
public class ShiftCashMovement : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn của ca (A-10).</summary>
    public int HotelId { get; set; }

    /// <summary>Ca Open của chủ ca lúc ghi.</summary>
    public int ShiftId { get; set; }

    /// <summary>0 NopKet · 1 ChiTienMat.</summary>
    public EShiftCashMovementType Type { get; set; }

    /// <summary>Số tiền (số nguyên từ 1).</summary>
    [Precision(15, 2)]
    public decimal Amount { get; set; }

    /// <summary>Lý do (1–500 ký tự).</summary>
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Người nhận — CHỈ khoản Nộp két.</summary>
    [MaxLength(200)]
    public string? Recipient { get; set; }

    /// <summary>1 = đã huỷ: không tính vào <c>TotalDrop</c> / <c>TotalPayout</c> (BR-M10-069).</summary>
    public bool IsVoided { get; set; }

    /// <summary>Lý do huỷ — bắt buộc khi <see cref="IsVoided"/>.</summary>
    [MaxLength(500)]
    public string? VoidReason { get; set; }

    /// <summary>Trống = không cần xác nhận; 0 Pending · 1 Confirmed · 2 Rejected.</summary>
    public EShiftCashApprovalStatus? ApprovalStatus { get; set; }

    /// <summary>Người thứ hai xác nhận / từ chối.</summary>
    public int? DecidedByUserId { get; set; }

    /// <summary>Giờ xác nhận / từ chối (UTC+7).</summary>
    public DateTime? DecidedAt { get; set; }

    /// <summary>Ngày hệ thống lúc xác nhận / từ chối (đi cùng <see cref="DecidedAt"/>, chỉ để hiển thị — decisions #45); khoản cũ trống.</summary>
    public DateTime? DecidedBusinessDate { get; set; }

    /// <summary>Ghi chú xác nhận / từ chối.</summary>
    [MaxLength(500)]
    public string? DecisionNote { get; set; }

    /// <summary>Giờ ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc ghi khoản (VW-01, để HIỂN THỊ «ngày hệ thống + giờ trong ngày» — decisions #43); trống với khoản có từ trước khi có cột.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Chủ ca ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thời điểm huỷ khoản.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc huỷ khoản (đi cùng <see cref="UpdatedDate"/>, chỉ để hiển thị — decisions #45); khoản cũ hoặc chưa huỷ trống.</summary>
    public DateTime? VoidedBusinessDate { get; set; }

    /// <summary>Người huỷ khoản.</summary>
    public int? UpdatedUser { get; set; }
}
