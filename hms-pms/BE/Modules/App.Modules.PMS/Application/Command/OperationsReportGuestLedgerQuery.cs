namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc thẻ Guest Ledger (F-15-05, LedgerType 0 — R-15-05-11, 17, 18).</summary>
public class OperationsReportGuestLedgerQuery : OperationsReportPagedQuery
{
    /// <summary>Tìm kiếm: trống hoặc 2–100 ký tự (mã đặt phòng, người đặt, khách, mã phòng — R-15-05-12).</summary>
    public string? Keyword { get; set; }

    /// <summary>Loại số dư: 0 Tất cả khác 0 · 1 Chỉ dư nợ · 2 Chỉ dư có (R-15-05-17).</summary>
    public int BalanceKind { get; set; }

    /// <summary>Cột sắp: BookingReference · Debit · Credit · CheckInTime (trống = |số dư| giảm dần — R-15-05-18).</summary>
    public string? SortBy { get; set; }

    /// <summary>Chiều sắp: asc / desc.</summary>
    public string? SortType { get; set; }
}
