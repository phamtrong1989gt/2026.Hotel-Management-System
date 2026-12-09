namespace App.Modules.PMS.Domain;

/// <summary>
/// Hành động của nhật ký đóng ngày (<c>NightAuditLog.Action</c>, tinyint; <c>CK_NightAuditLog_Action</c>; R-11-04-5) và của mốc đóng ngày ghi vào ca (<c>ShiftDayCut.Action</c>; F-10-07):
/// 0 Close (Đóng ngày, EV-10) · 1 Reopen (Mở lại ngày, EV-11) · 2 SetDate (Sửa ngày hệ thống, F-11-05 — đợt 3; ở đợt 2 chỉ để đọc / lọc nhật ký). Giá trị mới CHỈ thêm ở cuối, không đổi số (CR-02).
/// </summary>
public enum ENightAuditAction : byte
{
    /// <summary>Đóng ngày (EV-10).</summary>
    Close = 0,

    /// <summary>Mở lại ngày (EV-11).</summary>
    Reopen = 1,

    /// <summary>Sửa ngày hệ thống (F-11-05; chưa có lệnh ghi ở đợt 2).</summary>
    SetDate = 2,
}
