namespace App.Modules.PMS.Domain;

/// <summary>Hành động của mốc đóng ngày ghi vào ca (<c>ShiftDayCut.Action</c>, tinyint; F-10-07 — đợt 1 CHỈ model): 0 Close (EV-10) · 1 Reopen (EV-11).</summary>
public enum ENightAuditAction : byte
{
    /// <summary>Đóng ngày (EV-10).</summary>
    Close = 0,

    /// <summary>Mở lại ngày (EV-11).</summary>
    Reopen = 1,
}
