namespace App.Modules.PMS.Application.Command;

/// <summary>Loại thao tác hàng loạt của MOD-06 (R-06-11-3, R-06-11-38) — mã lưu ở <c>BatchOperation.OperationType</c> xem <see cref="ReservationBatchRules.TypeCode"/>.</summary>
public enum EReservationBatchOperation
{
    /// <summary>Check-in (K05).</summary>
    CheckIn = 0,

    /// <summary>Check-out (K07).</summary>
    CheckOut = 1,

    /// <summary>Huỷ (K08).</summary>
    Cancel = 2,

    /// <summary>NoShow (K09).</summary>
    NoShow = 3,

    /// <summary>Thêm nhiều phòng (K03).</summary>
    AddRooms = 4,

    /// <summary>Đổi ngày trả nhiều phòng (F-06-04).</summary>
    ChangeCheckOutDate = 5,

    /// <summary>Xếp phòng tự động (F-06-12, K04).</summary>
    AutoAssign = 6,

    /// <summary>Nhập danh sách khách (F-06-13).</summary>
    ImportGuests = 7,
}
