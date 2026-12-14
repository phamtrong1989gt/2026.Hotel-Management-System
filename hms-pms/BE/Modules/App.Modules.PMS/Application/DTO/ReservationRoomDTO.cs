using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng-đơn trong bảng Danh sách phòng (VW-03, R-06-01-14). Số đêm TÍNH RA (không cột <c>Nights</c>); <see cref="FolioBalance"/> chờ MOD-08 (null).</summary>
public class ReservationRoomDTO
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }

    /// <summary>Loại phòng «Không lưu trú» (R-02-04-22) — màn không nhắc thiếu khách.</summary>
    public bool IsNonLodging { get; set; }
    public int? RoomId { get; set; }
    public string? RoomCode { get; set; }
    public string? FloorName { get; set; }
    public EReservationRoomStatus Status { get; set; }
    public ERentalType RentalType { get; set; }
    public DateTime CheckInTime { get; set; }
    public DateTime CheckOutTime { get; set; }
    public int Nights { get; set; }
    public int Adults { get; set; }
    public int Childrens { get; set; }
    public int Babies { get; set; }
    public bool IsBreakfast { get; set; }
    public string? Note { get; set; }
    public bool IsDefaultPrice { get; set; }
    public decimal Price { get; set; }
    public DateTime? ActualCheckInTime { get; set; }
    public DateOnly? StatusDateSystem { get; set; }
    public int GuestCount { get; set; }
    public string? RepresentativeGuestName { get; set; }
    public bool NeedsReassign { get; set; }
    public decimal? FolioBalance { get; set; }

    /// <summary>(#113) «Tiền DV» — Σ phí (Nature 0, mọi mã, giữ dấu) đã ghi vào Folio CỦA phòng-đơn (gồm tiền phòng đã ghi), không trang 100 (decisions #94.6); null khi không đọc số dư (đếm / xuất).</summary>
    public decimal? FolioCharges { get; set; }

    /// <summary>(#113) «Đã TT» — Σ thanh toán (Nature 1, mọi loại: thanh toán, cọc, hoàn, công nợ đối tác) của Folio phòng-đơn, ĐỔI DẤU thành số dương (thu ròng — như <c>paidNet</c> dải đầu), không trang 100; null như trên.</summary>
    public decimal? FolioPaid { get; set; }

    /// <summary>(#113) Phần tiền phòng đã ghi trong <see cref="FolioCharges"/> (ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT — tooltip ô «Tiền DV»); null như trên.</summary>
    public decimal? FolioRoomPosted { get; set; }

    /// <summary>Giờ rời thực (Check-out, F-06-07 R-06-07-19).</summary>
    public DateTime? ActualCheckOutTime { get; set; }

    /// <summary>Lần sửa cuối của phòng-đơn — giao diện gửi lại làm <c>ExpectedUpdatedDate</c> khi sửa (R-06-04-7).</summary>
    public DateTime? UpdatedDate { get; set; }
}
