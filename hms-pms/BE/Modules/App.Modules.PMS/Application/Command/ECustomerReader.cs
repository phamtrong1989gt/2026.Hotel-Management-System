namespace App.Modules.PMS.Application.Command;

/// <summary>Module gọi đọc khách qua VW-09 / VW-18 — phạm vi cột theo R-03-03-52 / R-03-03-54.</summary>
public enum ECustomerReader
{
    /// <summary>Chưa nêu — bị từ chối.</summary>
    Unknown = 0,

    /// <summary>MOD-04 (không cột nào).</summary>
    Mod04 = 4,

    /// <summary>MOD-05 (không cột nào).</summary>
    Mod05 = 5,

    /// <summary>MOD-06 Đơn đặt phòng.</summary>
    Mod06 = 6,

    /// <summary>MOD-07 Khai báo lưu trú.</summary>
    Mod07 = 7,

    /// <summary>MOD-08 (không cột nào).</summary>
    Mod08 = 8,

    /// <summary>MOD-09 Hoá đơn điện tử.</summary>
    Mod09 = 9,

    /// <summary>MOD-14 Thông báo.</summary>
    Mod14 = 14,

    /// <summary>MOD-15 Báo cáo.</summary>
    Mod15 = 15,

    /// <summary>MOD-16 (không cột nào).</summary>
    Mod16 = 16,
}
