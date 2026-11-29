namespace App.Modules.PMS.Domain;

/// <summary>Loại đóng ca (<c>Shift.CloseKind</c>, tinyint; R-10-02-24 / R-10-04-22): 0 Normal (đóng thường, kể cả qua duyệt) · 1 Forced (đóng cưỡng bức).</summary>
public enum EShiftCloseKind : byte
{
    /// <summary>Đóng thường (chủ ca hoặc qua duyệt).</summary>
    Normal = 0,

    /// <summary>Đóng cưỡng bức (quản lý, K31).</summary>
    Forced = 1,
}
