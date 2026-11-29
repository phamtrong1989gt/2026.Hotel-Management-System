namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái xác nhận khoản chi (<c>ShiftCashMovement.ApprovalStatus</c>, tinyint, cho phép trống; F-10-08): 0 Pending · 1 Confirmed · 2 Rejected.</summary>
public enum EShiftCashApprovalStatus : byte
{
    /// <summary>Chờ xác nhận.</summary>
    Pending = 0,

    /// <summary>Đã xác nhận.</summary>
    Confirmed = 1,

    /// <summary>Bị từ chối.</summary>
    Rejected = 2,
}
