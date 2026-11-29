namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái yêu cầu đóng ca (<c>ShiftCloseRequest.Status</c>, tinyint; R-10-03-10 / 14): 0 Pending · 1 Approved · 2 Rejected · 3 Withdrawn. Chỉ đổi MỘT lần từ Pending.</summary>
public enum EShiftCloseRequestStatus : byte
{
    /// <summary>Chờ duyệt.</summary>
    Pending = 0,

    /// <summary>Đã duyệt.</summary>
    Approved = 1,

    /// <summary>Bị từ chối.</summary>
    Rejected = 2,

    /// <summary>Chủ ca đã rút.</summary>
    Withdrawn = 3,
}
