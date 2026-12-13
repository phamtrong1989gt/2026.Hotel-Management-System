using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Cấu hình ca của khách sạn (MOD-10 · F-10-06): CF-05 ngưỡng chênh lệch, CF-19 hạn mức chi, CF-20 số lần đếm lại, CF-44 két chung, CF-45 số giờ tối đa của ca (CF-24 đã bỏ ở #47).
/// Tối đa MỘT dòng mỗi khách sạn (<c>UX_ShiftSetting_HotelId</c>); <see cref="UpdatedDate"/> NOT NULL (= <see cref="CreatedDate"/> khi tạo) làm phiên bản so sánh <c>ExpectedUpdatedDate</c> (R-10-06-13). THEO KHÁCH SẠN (H1).
/// </summary>
public class ShiftSetting : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — duy nhất trong bảng, bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>CF-05: ngưỡng chênh lệch (số nguyên từ 0); trống = không có ngưỡng (R-10-06-4).</summary>
    [Precision(15, 2)]
    public decimal? DifferenceThreshold { get; set; }

    /// <summary>CF-19: hạn mức chi (số nguyên từ 0); trống = không đặt (R-10-06-5).</summary>
    [Precision(15, 2)]
    public decimal? PayoutApprovalLimit { get; set; }

    /// <summary>CF-20: số lần đếm lại tối đa 0..99; trống = không giới hạn (R-10-06-6).</summary>
    public int? MaxRecountCount { get; set; }

    /// <summary>CF-24 (BỎ ở decisions #47 — còn ca đang mở thì luôn CHẶN Đóng ngày, không còn «kéo qua ngày mới»): KHÔNG còn đọc / ghi / hiển thị; giữ cột để khỏi đổi CSDL. Mặc định true.</summary>
    public bool AllowOtherShiftCarryOver { get; set; } = true;

    /// <summary>CF-44: true = két chung, số bàn giao theo ca Closed gần nhất của khách sạn (R-10-06-8). Khi khách sạn CHƯA có dòng, ứng dụng dùng mặc định true (<c>ShiftRules.DefaultSharedCashDrawer</c>, decisions #49); dòng đã lưu giữ đúng giá trị đã chọn. Cột CSDL không đổi (dòng chỉ được tạo bởi lệnh Lưu, luôn ghi tường minh).</summary>
    public bool SharedCashDrawer { get; set; }

    /// <summary>CF-45: số giờ tối đa của ca 1..168; trống = 24 (R-10-06-9).</summary>
    public int? MaxShiftHours { get; set; }

    /// <summary>Thời điểm tạo dòng (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo dòng.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Lần lưu gần nhất (NOT NULL; bằng <see cref="CreatedDate"/> khi tạo) — phiên bản so sánh (R-10-06-13).</summary>
    public DateTime UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất; trống tới lần sửa đầu.</summary>
    public int? UpdatedUser { get; set; }
}
