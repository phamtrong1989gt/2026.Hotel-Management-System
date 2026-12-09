using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Hàm gieo / dựng lệnh dùng chung của bộ test ĐỢT 3 (F-08-06, M7, F-08-08) trên <see cref="FolioRig"/>.</summary>
public static class FolioDot3Kit
{
    private const string Stamp = "2026-01-01 00:00:00";

    /// <summary>Đảm bảo có dòng <c>Hotel</c> 1 / 2 và đặt CF-10 (<c>MaxRoomsPerReservation</c>) của khách sạn 1, MinutesBlock, giờ chuẩn.</summary>
    public static void SetHotel(this FolioRig rig, int batchSize = 100, int minutesBlock = 10)
    {
        foreach (var (id, dept) in new[] { (1, 11), (2, 12) })
        {
            if (rig.Base.Count($"SELECT COUNT(*) FROM \"Hotel\" WHERE Id = {id}") == 0)
                rig.Base.SeedRaw("Hotel", ("Id", id), ("Code", "H" + id), ("Name", "Khách sạn " + id), ("DepartmentMappingId", dept), ("MaxRoomsPerReservation", 100), ("BatchChunkSize", 50),
                    ("GateRunTimeoutSeconds", 60), ("SettingCheckInTime", "14:00"), ("SettingCheckOutTime", "12:00"), ("MinutesBlock", 10), ("CreatedDate", Stamp));
        }

        rig.Base.Execute($"UPDATE \"Hotel\" SET MaxRoomsPerReservation = {batchSize}, MinutesBlock = {minutesBlock}, SettingCheckInTime = '14:00', SettingCheckOutTime = '12:00' WHERE Id = 1");
    }

    /// <summary>Gieo loại dịch vụ doanh thu + dịch vụ gán mã <paramref name="binding"/> (thuế / phí tuỳ chọn).</summary>
    public static int SeedBound(this FolioRig rig, string binding, decimal tax = 0, decimal charge = 0, bool net = false, int hotelId = 1)
        => rig.SeedService(rig.RevenueType, "S" + binding + hotelId, "Dịch vụ " + binding, tax: tax, charge: charge, net: net, binding: binding, hotelId: hotelId);

    /// <summary>Gieo phòng-đơn (mặc định Checkin, thuê ngày, nhận hôm nay 14:00, trả +2 ngày 12:00) với giờ tuỳ chọn.</summary>
    public static int SeedStay(this FolioRig rig, int reservationId, int status = 3, int rental = 0, DateTime? checkIn = null, DateTime? checkOut = null, DateTime? actualIn = null, DateTime? actualOut = null, int? roomId = null, int hotelId = 1)
        => rig.Base.SeedRaw("ReservationRoom", ("ReservationId", reservationId), ("HotelId", hotelId), ("RoomTypeId", 0), ("RoomId", roomId), ("Status", status), ("RentalType", rental),
            ("CheckInTime", FolioRig.Text(checkIn ?? FolioRig.Today.AddHours(14))), ("CheckOutTime", FolioRig.Text(checkOut ?? FolioRig.Today.AddDays(2).AddHours(12))),
            ("ActualCheckInTime", actualIn is { } ai ? FolioRig.Text(ai) : null), ("ActualCheckOutTime", actualOut is { } ao ? FolioRig.Text(ao) : null),
            ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Gieo giá đêm đã chốt của phòng-đơn cho ngày <paramref name="date"/>.</summary>
    public static void SeedNight(this FolioRig rig, int reservationRoomId, decimal price, DateTime? date = null, bool? net = null, bool effective = true, int hotelId = 1)
        => rig.Base.SeedRaw("ReservationRoomPrice", ("ReservationRoomId", reservationRoomId), ("HotelId", hotelId), ("Date", FolioRig.Text(date ?? FolioRig.Today)), ("Price", FolioRig.Num(price)),
            ("IsEffective", effective ? 1 : 0), ("IsNET", net is null ? null : net.Value ? 1 : 0), ("Status", 3), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Lệnh Commit tiền phòng: các cặp (phòng-đơn, tổng tạm tính).</summary>
    public static PostFolioRoomChargeCommand RoomCharge(string binding, string requestId, params (int Room, decimal Total)[] lines) => new()
    {
        BindingCode = binding, Page = 1, ExpectedDate = FolioRig.Today, RequestId = requestId,
        Lines = [.. lines.Select(x => new FolioRoomChargeLine { ReservationRoomId = x.Room, ExpectedTotal = x.Total })],
    };

    /// <summary>Số dòng lô của khách sạn 1.</summary>
    public static long Batches(this FolioRig rig) => rig.Base.Count("SELECT COUNT(*) FROM \"BatchOperation\"");

    /// <summary>Đặt trạng thái phòng-đơn bằng SQL (giả giao dịch khác — vd. hoàn tác Check-in — vừa commit).</summary>
    public static void SetStatus(this FolioRig rig, int reservationRoomId, int status) => rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {status} WHERE Id = {reservationRoomId}");
}
