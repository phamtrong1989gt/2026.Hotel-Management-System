using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Sáu tham số kiểm soát ca của khách sạn đang mở (M16, F-10-06; R-10-06-3): chưa có dòng ⇒ mặc định (không ngưỡng, không hạn mức, không giới hạn đếm lại, CF-24 bật, CF-44 tắt, CF-45 = 24) và <c>HasRow</c> = false, KHÔNG tạo dòng.
/// <c>UpdatedDate</c> (trống khi chưa có dòng) là <c>ExpectedUpdatedDate</c> của lệnh Lưu (R-10-06-13) — FE gửi lại NGUYÊN CHUỖI nhận được.
/// </summary>
public class ShiftSettingDTO
{
    /// <summary>Đã có dòng cấu hình.</summary>
    public bool HasRow { get; set; }

    /// <summary>CF-05 ngưỡng chênh lệch (trống = không dùng).</summary>
    public decimal? DifferenceThreshold { get; set; }

    /// <summary>CF-19 hạn mức chi (trống = không dùng).</summary>
    public decimal? PayoutApprovalLimit { get; set; }

    /// <summary>CF-20 số lần đếm lại tối đa (trống = không giới hạn).</summary>
    public int? MaxRecountCount { get; set; }

    /// <summary>CF-24.</summary>
    public bool AllowOtherShiftCarryOver { get; set; } = true;

    /// <summary>CF-44.</summary>
    public bool SharedCashDrawer { get; set; }

    /// <summary>CF-45 đã lưu (trống = 24).</summary>
    public int? MaxShiftHours { get; set; }

    /// <summary>Lần lưu gần nhất (phiên bản so sánh); trống khi chưa có dòng.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (tên theo lõi).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }

    /// <summary>Số người dùng khác nhau có ít nhất một ca ở khách sạn — dự phòng cho cảnh báo mềm «khách sạn ít người» khi lõi chưa cung cấp danh sách gán (R-10-06-18).</summary>
    public int KnownUserCount { get; set; }
}
