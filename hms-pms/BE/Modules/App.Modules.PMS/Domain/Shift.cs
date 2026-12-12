using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ca làm việc (MOD-10 · F-10-01…06; module #26 Shift sở hữu): một phiên tiền mặt của MỘT người dùng (chủ ca) ở MỘT khách sạn, từ Mở ca đến Đóng ca. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// Ba cột <see cref="Id"/> / <see cref="HotelId"/> / <see cref="ShiftDefinitionId"/> do module #25 (ShiftDefinition) tạo trước để đếm tham chiếu; #26 bổ sung đủ cột theo <c>_architecture/sql-table/Shift.sql</c> (không đổi ba cột cũ). Tổng thu / chi / nộp / kỳ vọng ở ca chưa đóng là cột TÍNH RA, không lưu.
/// </summary>
public class Shift : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M10-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Chủ ca: mã người dùng của lõi; bất biến (BR-M10-004, BR-M10-019).</summary>
    public int UserId { get; set; }

    /// <summary>Trạng thái ca (<see cref="EShiftStatus"/>).</summary>
    public EShiftStatus Status { get; set; }

    /// <summary>Giờ máy chủ lúc Mở ca (UTC+7; BR-M10-006).</summary>
    public DateTime OpenedAt { get; set; }

    /// <summary>Ngày hệ thống lúc Mở ca (VW-01, ghi để HIỂN THỊ «ngày hệ thống + giờ trong ngày» — decisions #43); KHÔNG so, KHÔNG chặn Mở ca. Trống = ca có từ trước khi có cột / khách sạn chưa có ngày hệ thống.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Tiền đầu ca (số nguyên từ 0); đổi bằng Sửa tiền đầu ca (mỗi lần một dòng <see cref="ShiftOpeningEdit"/>).</summary>
    [Precision(15, 2)]
    public decimal OpeningCash { get; set; }

    /// <summary>Lý do khi tiền đầu ca khác số bàn giao (R-10-01-12).</summary>
    [MaxLength(500)]
    public string? OpeningReason { get; set; }

    /// <summary>Ghi chú Mở ca.</summary>
    [MaxLength(500)]
    public string? OpenNote { get; set; }

    /// <summary>Giờ đóng (UTC+7) — chỉ khi Closed.</summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>Ngày hệ thống lúc đóng ca (cùng ý nghĩa với <see cref="BusinessDate"/>); chỉ khi Closed. Khác ngày mở khi ca băng qua Đóng ngày.</summary>
    public DateTime? ClosedBusinessDate { get; set; }

    /// <summary>Loại đóng — chỉ khi Closed.</summary>
    public EShiftCloseKind? CloseKind { get; set; }

    /// <summary>Người bấm lệnh làm ca sang Closed (chủ ca / người duyệt / quản lý).</summary>
    public int? ClosedByUserId { get; set; }

    /// <summary>Người duyệt chênh lệch (khác chủ ca); trống khi không cần duyệt.</summary>
    public int? ApprovedByUserId { get; set; }

    /// <summary>Tiền mặt kỳ vọng, chỉ lưu lúc đóng (có thể âm).</summary>
    [Precision(15, 2)]
    public decimal? ExpectedCash { get; set; }

    /// <summary>Tiền đếm thực tế, chỉ lưu lúc đóng.</summary>
    [Precision(15, 2)]
    public decimal? CountedCash { get; set; }

    /// <summary>Chênh lệch <c>CountedCash − ExpectedCash</c>, có dấu; chỉ lưu lúc đóng.</summary>
    [Precision(15, 2)]
    public decimal? Difference { get; set; }

    /// <summary>Lý do chênh lệch (bắt buộc khi khác 0; đóng cưỡng bức: bằng <see cref="ForceReason"/>).</summary>
    [MaxLength(500)]
    public string? DifferenceReason { get; set; }

    /// <summary>Lý do đóng cưỡng bức — chỉ khi <see cref="EShiftCloseKind.Forced"/>.</summary>
    [MaxLength(500)]
    public string? ForceReason { get; set; }

    /// <summary>Ghi chú đóng ca.</summary>
    [MaxLength(500)]
    public string? CloseNote { get; set; }

    /// <summary>Số đếm của lần Xem chênh lệch đầu; ghi một lần, không sửa (R-10-02-10).</summary>
    [Precision(15, 2)]
    public decimal? FirstCountedCash { get; set; }

    /// <summary>Thời điểm ghi <see cref="FirstCountedCash"/>; ca cũ trống.</summary>
    public DateTime? FirstCountedAt { get; set; }

    /// <summary>Ngày hệ thống lúc ghi <see cref="FirstCountedAt"/> (chỉ để hiển thị — decisions #45); ca cũ trống.</summary>
    public DateTime? FirstCountedBusinessDate { get; set; }

    /// <summary>Số lần Xem chênh lệch của chủ ca sau lần đầu (R-10-02-10).</summary>
    public int RecountCount { get; set; }

    /// <summary>Số đếm của lần Xem chênh lệch thành công gần nhất của chủ ca — NỘI BỘ (R-10-02-23).</summary>
    [Precision(15, 2)]
    public decimal? LastViewedCountedCash { get; set; }

    /// <summary>Số bàn giao máy chủ tính lúc Mở ca; trống khi chưa có (R-10-01-13).</summary>
    [Precision(15, 2)]
    public decimal? SuggestedOpeningCash { get; set; }

    /// <summary>Ca định nghĩa chọn lúc Mở ca (cùng khách sạn, đang dùng lúc chọn); trống khi mở ca không chọn; bất biến sau Mở ca (BR-M10-113). Chỉ mục <c>IX_Shift_HotelId_ShiftDefinitionId</c> phục vụ đếm (DC-12).</summary>
    public int? ShiftDefinitionId { get; set; }

    /// <summary>Ngưỡng CF-05 đã áp lúc đóng (R-10-02-26) — nội bộ.</summary>
    [Precision(15, 2)]
    public decimal? ThresholdAtClose { get; set; }

    /// <summary>1 = đã ghi ngưỡng lúc đóng (kể cả khi chưa đặt CF-05); 0 = ca cũ.</summary>
    public bool ThresholdAtCloseSet { get; set; }

    /// <summary>Thời điểm tạo (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Bằng <see cref="UserId"/> lúc Mở ca (CHECK <c>CK_Shift_CreatedUser</c>).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Lần sửa tiền đầu ca hoặc lần đóng đầu tiên.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa tiền đầu ca / đóng ca.</summary>
    public int? UpdatedUser { get; set; }
}
