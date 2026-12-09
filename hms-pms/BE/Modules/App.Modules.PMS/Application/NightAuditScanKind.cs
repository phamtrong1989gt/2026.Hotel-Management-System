namespace App.Modules.PMS.Application;

/// <summary>
/// Cột «Rà soát» của danh mục NA (R-11-06-10…12, mục 3 của <c>01_quy-tac-chung</c>): <see cref="Daily"/> — chạy cho từng ngày D của khoảng; <see cref="Current"/> — chạy MỘT lần theo trạng thái hiện tại;
/// <see cref="None"/> — không chạy ở Rà soát.
/// </summary>
public enum NightAuditScanKind : byte
{
    /// <summary>«Không» — không chạy ở Rà soát (NA-01…05, 08, 09, 10, 14, 24, 27, 31, 32, 33, 35, 37).</summary>
    None = 0,

    /// <summary>«Theo ngày» — <c>ScanDate</c> = D (18 mã, R-11-06-10).</summary>
    Daily = 1,

    /// <summary>«Hiện tại» — một dòng không gắn ngày cho cả khoảng (NA-25, NA-28, NA-36 — R-11-06-11).</summary>
    Current = 2,
}
