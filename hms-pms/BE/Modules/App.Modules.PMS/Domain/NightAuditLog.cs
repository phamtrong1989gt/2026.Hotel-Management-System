using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nhật ký đóng ngày (MOD-11 · F-11-02 / 03 / 04; DDL <c>sql-table/NightAuditLog.sql</c>): MỖI lần Đóng ngày, Mở lại ngày (và Sửa ngày hệ thống ở F-11-05) ghi THÊM một dòng — KHÔNG sửa, KHÔNG xoá qua ứng dụng (R-11-02-52, R-11-04-2, INV-01).
/// Entity THEO KHÁCH SẠN (<see cref="IHotelScoped"/>); dòng mới nhất của khách sạn là dòng có <see cref="Id"/> lớn nhất (R-11-04-18). Biến thể AUD2: chỉ <see cref="UserId"/> + <see cref="CreatedDate"/> (OQ-M11-006; decisions #15).
/// Tám cột kết quả kiểm / niêm phong chỉ có ở dòng Close (<c>CK_NightAuditLog_CloseOnlyColumns</c>); <c>HighWarningCount</c> KHÔNG là cột — tính từ phần mức <c>H</c> của <see cref="CheckSummary"/> (OQ-M11-018).
/// </summary>
public class NightAuditLog : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY) — thứ tự «dòng mới nhất».</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh.</summary>
    public int HotelId { get; set; }

    /// <summary>Ngày được thao tác, giờ 00:00:00: Close = ngày vừa đóng; Reopen = ngày được mở lại (OQ-M11-002); SetDate = ngày mới (R-11-04-8).</summary>
    public DateTime Date { get; set; }

    /// <summary>Loại dòng (<c>CK_NightAuditLog_Action</c>: 0, 1, 2).</summary>
    public ENightAuditAction Action { get; set; }

    /// <summary>Người bấm xác nhận (mã người dùng của lõi) — thay <c>CreatedUser</c> (R-11-04-6).</summary>
    public int UserId { get; set; }

    /// <summary>Thời điểm ghi, giờ Việt Nam UTC+7 (R-11-04-7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Close: ghi chú tuỳ chọn; Reopen / SetDate: lý do bắt buộc (≤ 500; <c>CK_NightAuditLog_Note</c>).</summary>
    public string? Note { get; set; }

    /// <summary>Ngày hệ thống trước khi sửa — CHỈ dòng SetDate (<c>CK_NightAuditLog_PreviousDate</c>).</summary>
    public DateTime? PreviousDate { get; set; }

    /// <summary>Close: số dòng kết quả kiểm đã chạy theo cặp (mã kiểm, module) (R-11-02-42).</summary>
    public int? CheckCount { get; set; }

    /// <summary>Close: tổng số vướng Cảnh báo cần lý do + Cảnh báo + Cảnh báo cao của lần chạy trong TX-08 (R-11-02-42).</summary>
    public int? WarningCount { get; set; }

    /// <summary>Close: tóm tắt kiểm <c>mã kiểm:mức:số vướng:số vướng theo người:lý do</c> ngăn bằng <c>;</c> (R-11-02-43).</summary>
    public string? CheckSummary { get; set; }

    /// <summary>Close: thời gian chạy mọi kiểm trong TX-08 (ms).</summary>
    public int? CheckDurationMs { get; set; }

    /// <summary>Close: số giao dịch có <c>DateSystem</c> = ngày vừa đóng (NA-34, R-11-02-44); không âm.</summary>
    public int? SealTransactionCount { get; set; }

    /// <summary>Close: tổng <c>Total</c> doanh thu của ngày vừa đóng (dấu lưu, DC-09).</summary>
    public decimal? SealRevenue { get; set; }

    /// <summary>Close: tổng <c>Total</c> thanh toán của ngày vừa đóng (dấu lưu, thường âm).</summary>
    public decimal? SealPayment { get; set; }

    /// <summary>Close: tổng <c>Total</c> tiền mặt (số ròng, dấu lưu, thường âm).</summary>
    public decimal? SealCash { get; set; }
}
