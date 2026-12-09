namespace App.Modules.PMS.Application;

/// <summary>
/// Chế độ chạy cổng (<c>Mode</c> của ngữ cảnh — R-11-02-14): <see cref="Preview"/> — xem trước, không khoá, không ghi; <see cref="Commit"/> — chạy lại dưới khoá độc quyền trong TX-08 / TX-18 (chỉ kết quả này có hiệu lực, R-11-02-38);
/// <see cref="Scan"/> — Rà soát dữ liệu (F-11-06, đợt 3 A-135): chạy lại kiểm GATE-05 cho MỘT ngày đã qua (<c>BusinessDate</c> = ngày rà soát D), chỉ đọc, không khoá (R-11-06-2).
/// </summary>
public enum NightAuditCheckMode : byte
{
    /// <summary>Xem trước (M11-F02-VIEW / M11-F03-VIEW / M11-F05-VIEW).</summary>
    Preview = 0,

    /// <summary>Trong TX-08 của lệnh Đóng ngày / Mở lại ngày, TX-18 của Sửa ngày hệ thống.</summary>
    Commit = 1,

    /// <summary>Rà soát dữ liệu (M11-F06-RUN_SCAN): chỉ kiểm khai <see cref="INightAuditCheck.SupportsScan"/> được chạy.</summary>
    Scan = 2,
}
