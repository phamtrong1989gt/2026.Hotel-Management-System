namespace App.Modules.PMS.Application;

/// <summary>Kết cục của MỘT lần so dưới khoá TX-12 (F-05-03 R-05-03-8, -9): không đổi gì · xung đột trạng thái · ghi.</summary>
public enum HousekeepingDecision
{
    /// <summary>Trạng thái và ghi chú đều trùng giá trị đang lưu — «Không có thay đổi» (R-05-03-9).</summary>
    NoChange = 0,

    /// <summary>Trạng thái chọn khác giá trị đang lưu mà giá trị đang lưu khác giá trị mong đợi — <c>ERR-STATE</c> (R-05-03-8).</summary>
    ErrState = 1,

    /// <summary>Ghi (trạng thái và / hoặc ghi chú).</summary>
    Write = 2,
}
