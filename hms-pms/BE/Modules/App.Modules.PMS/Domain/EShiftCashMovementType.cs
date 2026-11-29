namespace App.Modules.PMS.Domain;

/// <summary>Loại khoản tiền mặt trong ca (<c>ShiftCashMovement.Type</c>, tinyint; F-10-08 — #27 sở hữu, đợt 1 CHỈ đọc): 0 NopKet · 1 ChiTienMat.</summary>
public enum EShiftCashMovementType : byte
{
    /// <summary>Nộp két.</summary>
    NopKet = 0,

    /// <summary>Chi tiền mặt.</summary>
    ChiTienMat = 1,
}
