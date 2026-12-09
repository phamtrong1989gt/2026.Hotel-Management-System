namespace App.Modules.PMS.Application;

/// <summary>Cổng kiểm của MOD-11 mà module khác đăng ký kiểm vào (F-11-02, F-11-03): <see cref="Close"/> = GATE-05 (Đóng ngày, danh mục NA) · <see cref="Reopen"/> = GATE-06 (Mở lại ngày).</summary>
public enum NightAuditGate : byte
{
    /// <summary>GATE-05 — Đóng ngày (R-11-02-9…20).</summary>
    Close = 5,

    /// <summary>GATE-06 — Mở lại ngày (R-11-03-11…19).</summary>
    Reopen = 6,
}
