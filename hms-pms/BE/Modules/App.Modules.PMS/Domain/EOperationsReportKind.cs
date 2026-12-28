namespace App.Modules.PMS.Domain;

/// <summary>Báo cáo của lệnh Xuất / In (MOD-15, module #47 — A-128). KHÔNG lưu CSDL; FE gắn nhãn bằng i18n. Dashboard (F-15-10) không có Xuất / In (R-15-10-23).</summary>
public enum EOperationsReportKind : byte
{
    /// <summary>F-15-05 thẻ Guest Ledger (M1).</summary>
    GuestLedger = 0,

    /// <summary>F-15-05 thẻ City Ledger (M1).</summary>
    CityLedger = 1,

    /// <summary>F-15-05 thẻ Tiền cọc nhận trước (M1).</summary>
    Deposit = 2,

    /// <summary>F-15-06 Khách đến và đi (M4).</summary>
    ArrivalDeparture = 3,

    /// <summary>F-15-07 Báo cáo nhanh cuối ngày (M6).</summary>
    DailyFlash = 4,

    /// <summary>F-15-09 Tồn kho (M7).</summary>
    Stock = 5,

    /// <summary>F-15-12 Kiểm soát nội bộ (M10). Màn chỉ có Xuất; bản in xem ở màn «Báo cáo» (R-15-12-39).</summary>
    InternalControl = 6,
}
