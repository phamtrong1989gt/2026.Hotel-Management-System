using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Ngữ cảnh MOD-11 truyền cho MỌI kiểm của một lần chạy cổng (R-11-02-14 cho GATE-05, R-11-03-14 cho GATE-06). MOD-11 chỉ tính và truyền; kiểm của module khác tự quyết dùng giá trị nào.
/// Khoảng ngày kinh doanh nửa mở (<see cref="DayStartAt"/>, <see cref="DayEndAt"/>].
/// </summary>
public sealed class NightAuditCheckContext
{
    /// <summary>Khách sạn đang làm việc (H1).</summary>
    public int HotelId { get; init; }

    /// <summary>Cổng.</summary>
    public NightAuditGate Gate { get; init; }

    /// <summary>Chế độ (<c>Mode</c>).</summary>
    public NightAuditCheckMode Mode { get; init; }

    /// <summary>Loại thao tác: Close (Đóng ngày) · Reopen (Mở lại ngày) · SetDate (Sửa ngày hệ thống, đợt 3) — đầu vào của MOD-10 / MOD-06 ở GATE-06 (R-11-03-14, R-11-05-10).</summary>
    public ENightAuditAction Operation { get; init; }

    /// <summary>
    /// Ngày (giờ 00:00:00) — GATE-05: ngày sắp đóng D; chế độ Scan: ngày đang rà soát D (kiểm «Hiện tại»: ngày hệ thống); GATE-06: <c>FromDate</c>
    /// (Mở lại ngày: ngày hệ thống; Sửa ngày hệ thống: nhỏ hơn của ngày mới N và ngày hệ thống D — R-11-05-10, A-135).
    /// </summary>
    public DateTime BusinessDate { get; init; }

    /// <summary>Ngày mới N của Sửa ngày hệ thống (chỉ khi <see cref="Operation"/> = SetDate; trống ở mọi cổng khác). N &gt; ngày hệ thống ⇔ <c>NewDate &gt; BusinessDate</c> (R-11-05-14).</summary>
    public DateTime? NewDate { get; init; }

    /// <summary>Giờ máy chủ UTC+7 lúc chạy (đọc SAU khi lấy khoá ở TX-08 — R-11-02-17, R-11-03-7).</summary>
    public DateTime Now { get; init; }

    /// <summary>Ngày đồng hồ C (UTC+7).</summary>
    public DateTime ClockDate => Now.Date;

    /// <summary><c>CreatedDate</c> của dòng Close mới nhất chưa bị Mở lại; trống khi chưa có.</summary>
    public DateTime? LastCloseAt { get; init; }

    /// <summary>Đầu (mở) của ngày kinh doanh D: thời điểm dòng Close của ngày trước D, hoặc 00:00 UTC+7 của D.</summary>
    public DateTime DayStartAt { get; init; }

    /// <summary>Cuối (đóng) của ngày kinh doanh D: thời điểm chạy khi D chưa đóng.</summary>
    public DateTime DayEndAt { get; init; }

    /// <summary>Dòng nhật ký mới nhất của khách sạn (hoặc null).</summary>
    public NightAuditLog? LatestLog { get; init; }

    /// <summary>Dòng Close mới nhất chưa bị Mở lại, kèm bốn số niêm phong đã lưu (cho NA-34) — hoặc null. Chế độ Scan: dòng Close chưa bị Mở lại CỦA NGÀY D (null khi D chưa đóng — R-11-06-15 NA-34).</summary>
    public NightAuditLog? LatestOpenClose { get; init; }

    /// <summary>Chế độ Scan: ngày hệ thống hiện tại (trống ở Đóng ngày / GATE-06).</summary>
    public DateTime? SystemDate { get; init; }

    /// <summary>Chế độ Scan: ngày cuối của khoảng đang rà soát — vướng không gắn một ngày (R-12-05-37 phần (a)) chỉ báo ở ngày này.</summary>
    public DateTime? ScanToDate { get; init; }

    /// <summary>Người thực hiện lệnh (hoặc người đang xem trước) — NA-08 bỏ ca của chính người này (R-10-07-24).</summary>
    public int ActingUserId { get; init; }

    /// <summary>CF-30 <c>Hotel.ReopenDayWithinHours</c> đọc lúc chạy (trống = không giới hạn; 0 = không cho mở lại) — chỉ GATE-06.</summary>
    public int? ReopenDayWithinHours { get; init; }
}
