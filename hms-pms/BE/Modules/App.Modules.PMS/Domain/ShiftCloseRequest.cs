using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Yêu cầu đóng ca chờ người thứ hai duyệt (MOD-10 · F-10-02 / F-10-03, R-10-02-27): dữ liệu chi tiết của trạng thái <see cref="EShiftStatus.PendingClose"/>. Tối đa MỘT yêu cầu Pending mỗi ca
/// (chỉ mục duy nhất lọc <c>UX_ShiftCloseRequest_ShiftId_Pending</c>). Entity THEO KHÁCH SẠN (H1). Nguồn DDL: <c>_architecture/sql-table/ShiftCloseRequest.sql</c>.
/// </summary>
public class ShiftCloseRequest : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn của ca (A-10) — bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Ca PendingClose được yêu cầu đóng.</summary>
    public int ShiftId { get; set; }

    /// <summary>Trạng thái yêu cầu (chỉ đổi MỘT lần từ Pending — R-10-03-10).</summary>
    public EShiftCloseRequestStatus Status { get; set; }

    /// <summary>Bản sao tiền đếm lúc gửi (BR-M10-030).</summary>
    [Precision(15, 2)]
    public decimal CountedCash { get; set; }

    /// <summary>Bản sao tiền kỳ vọng lúc gửi; Duyệt tính lại và so (R-10-03-8).</summary>
    [Precision(15, 2)]
    public decimal ExpectedCash { get; set; }

    /// <summary>Bản sao chênh lệch lúc gửi, có dấu (vượt ngưỡng nên khác 0).</summary>
    [Precision(15, 2)]
    public decimal Difference { get; set; }

    /// <summary>Lý do chênh lệch chủ ca nhập (R-10-02-21).</summary>
    [MaxLength(500)]
    public string DifferenceReason { get; set; } = string.Empty;

    /// <summary>Ghi chú đóng ca (tuỳ chọn).</summary>
    [MaxLength(500)]
    public string? CloseNote { get; set; }

    /// <summary>Ngưỡng CF-05 tại lúc gửi (R-10-03-11).</summary>
    [Precision(15, 2)]
    public decimal ThresholdAtRequest { get; set; }

    /// <summary>Ghi chú duyệt / lý do từ chối / lý do rút; bắt buộc khi trạng thái khác Pending.</summary>
    [MaxLength(500)]
    public string? DecisionNote { get; set; }

    /// <summary>Thời điểm gửi yêu cầu (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc gửi yêu cầu (VW-01, để HIỂN THỊ «ngày hệ thống + giờ trong ngày» — decisions #45); KHÔNG so, KHÔNG chặn. Trống = yêu cầu có từ trước khi có cột / khách sạn chưa có ngày hệ thống.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Chủ ca gửi yêu cầu.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thời điểm duyệt, từ chối hoặc rút; trống khi Pending.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc duyệt / từ chối / rút (đi cùng <see cref="UpdatedDate"/>); chỉ để hiển thị, trống khi Pending.</summary>
    public DateTime? DecidedBusinessDate { get; set; }

    /// <summary>Người duyệt, từ chối hoặc (chủ ca khi) rút.</summary>
    public int? UpdatedUser { get; set; }
}
