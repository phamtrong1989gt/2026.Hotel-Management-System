using App.Modules.PMS.Application.Command;

namespace App.Modules.PMS.Application;

/// <summary>
/// Quyền mà controller đã kiểm ở máy chủ (<c>PermissionFilter.Holds</c>) cho người gọi lô — mỗi dòng của lô PHẢI được phép theo quyền của lệnh đơn lẻ gốc (R-06-11-6, R-06-12-24, R-06-13-28):
/// CheckIn · CheckOut · Cancel · NoShow · AddRoom · EditRoom · AssignRoom · ManageGuest; cộng các mã gắn tham số ShortenStay · CancelHoldAny (decisions #33; EditActualCheckOut bỏ theo dev 2026-12-04 — #102 mục 6);
/// lô Huỷ / NoShow có phí &gt; 0 còn cần ChargeCancelFee (OQ-M06-028, R-06-08-31 — review #28 đợt 4 blocker 1).
/// </summary>
/// <param name="Granted">Tên quyền (action của controller <c>Reservation</c>) người gọi đang có.</param>
public sealed record ReservationBatchPermissions(IReadOnlySet<string> Granted)
{
    /// <summary>Quyền đầy đủ (test / tác vụ hệ thống).</summary>
    public static ReservationBatchPermissions All { get; } = new(new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "CheckIn", "CheckOut", "Cancel", "NoShow", "AddRoom", "EditRoom", "AssignRoom", "ManageGuest", "ShortenStay", "CancelHoldAny", "ChargeCancelFee",
    });

    /// <summary>Các tên quyền cần đọc ở controller.</summary>
    public static readonly string[] Names = ["CheckIn", "CheckOut", "Cancel", "NoShow", "AddRoom", "EditRoom", "AssignRoom", "ManageGuest", "ShortenStay", "CancelHoldAny", "ChargeCancelFee"];

    /// <summary>Có quyền <paramref name="name"/>.</summary>
    public bool Has(string name) => Granted.Contains(name);

    /// <summary>Quyền của lệnh đơn lẻ gốc theo loại lô.</summary>
    public static string RowPermission(EReservationBatchOperation type) => type switch
    {
        EReservationBatchOperation.CheckIn => "CheckIn",
        EReservationBatchOperation.CheckOut => "CheckOut",
        EReservationBatchOperation.Cancel => "Cancel",
        EReservationBatchOperation.NoShow => "NoShow",
        EReservationBatchOperation.AddRooms => "AddRoom",
        EReservationBatchOperation.ChangeCheckOutDate => "EditRoom",
        EReservationBatchOperation.AutoAssign => "AssignRoom",
        _ => "ManageGuest",
    };
}
