using System.Globalization;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Nền chung của test từng kiểm Đóng ngày: chạy MỘT kiểm thật (lấy từ rig, đúng tổ hợp repository có phạm vi khách sạn) trên CSDL SQLite và vài hàm gieo dữ liệu.</summary>
public abstract class NightAuditCheckTestBase : IDisposable
{
    protected const string Stamp = "2026-01-01 00:00:00";
    protected static readonly DateTime Today = NightAuditCloseRig.Today;

    protected NightAuditCloseRig Rig { get; } = new();

    protected int Order => Rig.Folio.Reservation;

    protected int Stay => Rig.Folio.Room;

    /// <inheritdoc />
    public void Dispose()
    {
        Rig.Dispose();
        GC.SuppressFinalize(this);
    }

    protected static NightAuditCheckContext Context(NightAuditCheckMode mode = NightAuditCheckMode.Preview, DateTime? lastCloseAt = null, NightAuditLog? openClose = null) => new()
    {
        HotelId = 1, Gate = NightAuditGate.Close, Mode = mode, Operation = ENightAuditAction.Close, BusinessDate = Today, Now = Today.AddDays(1).AddHours(2),
        LastCloseAt = lastCloseAt, DayStartAt = Today, DayEndAt = Today.AddDays(1).AddHours(2), LatestOpenClose = openClose,
    };

    protected Task<NightAuditCheckResult> RunAsync(string code, string module = "MOD-08", NightAuditCheckContext? context = null)
        => Rig.Request(fullCoverage: false).Checks.Single(x => x.Descriptor.CheckCode == code && x.Descriptor.Module == module).RunAsync(context ?? Context(), CancellationToken.None);

    protected static string Day(int offset, int hour = 0) => Today.AddDays(offset).AddHours(hour).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    protected static string Id(int value) => value.ToString(CultureInfo.InvariantCulture);

    protected void Sql(string sql) => Rig.Base.Execute(sql);

    protected void SetStay(int stay, string assignments) => Sql($"UPDATE \"ReservationRoom\" SET {assignments} WHERE Id = {Id(stay)}");

    protected void SetOrder(int order, string assignments) => Sql($"UPDATE \"Reservation\" SET {assignments} WHERE Id = {Id(order)}");

    /// <summary>Giao dịch doanh thu của đơn chính tại Folio của phòng-đơn chính, ngày D.</summary>
    protected int Charge(decimal total, int? folio = null, int day = 0, int page = 1, string? binding = null, byte? postMode = null, byte? referentType = null, int? referentId = null, int? useStay = null,
        string created = Stamp, bool isDiscount = false, int? order = null, int? serviceId = null, int? shiftId = null)
        => Rig.Folio.SeedTransaction(order ?? Order, folio ?? Stay, serviceId ?? Rig.Folio.WaterService, total, page: page, dateSystem: Day(day), useRoom: useStay, bindingCode: binding, postMode: postMode,
            referentId: referentId, referentType: referentType, createdDate: created, isDiscount: isDiscount, shiftId: shiftId);

    /// <summary>Giao dịch Thanh toán của đơn chính (thu ghi ÂM), ngày D.</summary>
    protected int Payment(decimal total, byte paymentKind = 0, int? folio = null, int day = 0, string created = Stamp, int? order = null)
        => Rig.Folio.SeedTransaction(order ?? Order, folio ?? Stay, Rig.Folio.CashService, total, dateSystem: Day(day), nature: 1, paymentKind: paymentKind, createdDate: created, isCash: true);

    protected int PhysicalRoom(string code, bool active = true)
        => Rig.Base.SeedRaw("Room", ("HotelId", 1), ("ZoneId", 0), ("FloorId", 0), ("RoomTypeId", 0), ("Code", code), ("HousekeepingStatus", 0), ("Order", 1), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    protected int PriceRow(int stay, int day, string price, bool net = false, bool effective = true)
        => Rig.Base.SeedRaw("ReservationRoomPrice", ("ReservationRoomId", stay), ("HotelId", 1), ("Date", Day(day)), ("Price", price), ("IsEffective", effective ? 1 : 0), ("IsNET", net ? 1 : 0), ("IsManual", 0),
            ("Status", 3), ("CreatedDate", Stamp), ("CreatedUser", 0));
}
