namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái ca làm việc (<c>Shift.Status</c>, tinyint; MOD-10 R-10-01-1): 0 Open = <c>CA.Mo</c> · 1 Closed = <c>CA.Dong</c> (bất biến, BR-M10-005) · 2 PendingClose = <c>CA.ChoDuyet</c>. Giá trị mới chỉ thêm ở cuối (CR-02).</summary>
public enum EShiftStatus : byte
{
    /// <summary>Đang mở (<c>CA.Mo</c>).</summary>
    Open = 0,

    /// <summary>Đã đóng (<c>CA.Dong</c>) — bất biến.</summary>
    Closed = 1,

    /// <summary>Chờ duyệt đóng (<c>CA.ChoDuyet</c>).</summary>
    PendingClose = 2,
}
