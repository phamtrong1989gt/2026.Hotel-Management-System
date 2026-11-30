using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-18 thứ hai (A-107; F-02-01 R-02-01-33, F-03-02 R-03-02-23, F-14-01 R-14-01-22…27, F-14-02 R-14-02-19…25): nạp BỘ DANH MỤC + CẤU HÌNH CHUẨN (<see cref="HotelStandardCatalog"/>) cho khách sạn VỪA TẠO, ĐỒNG BỘ trong giao dịch K77, sau bản ghi con của <c>HotelService</c>
/// và cùng chỗ với <c>NightAuditHotelCreatedHandler</c>. Không endpoint, không quyền, không nhật ký riêng (nhật ký <c>CreateHotel</c> của K77 là một dòng duy nhất), không mở giao dịch riêng, KHÔNG nuốt lỗi: lỗi ném ra ⇒ K77 rollback TOÀN BỘ (không còn khách sạn, không còn dòng mồ côi).
/// <para>Nạp: (a) sáu danh mục MOD-01 (hạng khách, đơn vị tính, nguồn đặt phòng, ghi chú nâng cao, loại khiếu nại, hình thức thanh toán); (b) bộ chuẩn A-106 — kho minibar + buồng phòng và VAT 0 / 5 % (BỔ SUNG: Kho chính và thuế 8 / 10 / phí 5 % do <c>HotelService</c> nạp, A-95 — KHÔNG ghi trùng), khu vực + tầng, loại phòng, loại dịch vụ + dịch vụ, gán dịch vụ cấu hình,
/// ca, nhóm đối tác + đối tác mặc định «Khách lẻ»; (c) 17 mẫu rồi 17 quy tắc thông báo (quy tắc trỏ mẫu CÙNG khách sạn theo mã). KHÔNG nạp phòng mẫu, bảng giá, <c>TimeSystem</c> (bên nhận riêng), các bảng thiết lập để trống theo đặc tả.</para>
/// <para>Ghi cho khách sạn MỚI (khác ngữ cảnh của người đang tạo, kể cả ngữ cảnh rỗng ở khách sạn đầu tiên) CHỈ bằng đường ghi HẸP H1b <c>AddForNewHotelAsync</c> — chỉ INSERT, chỉ khách sạn vừa INSERT trong chính giao dịch này; gate <c>HotelScopeArchitectureTests</c> liệt kê tệp này là người gọi được phép
/// và ràng THEO CẶP với đúng các đích của bộ chuẩn (A-107, mở rộng A-86 / A-95).</para>
/// </summary>
public sealed class HotelDefaultsHotelCreatedHandler : IEventHandler<HotelCreatedEvent>
{
    /// <summary>Mã từ chối khi bộ chuẩn đụng dữ liệu có sẵn của khách sạn mới (chỉ mục duy nhất) — dòng cũ giữ nguyên, K77 rollback.</summary>
    public const string DefaultsConflictCode = "HOTEL_DEFAULTS_CONFLICT";

    /// <summary>Câu cho người dùng khi <see cref="DefaultsConflictCode"/>.</summary>
    public const string DefaultsConflictMessage = "Không tạo được khách sạn: không nạp được bộ danh mục chuẩn vì khách sạn đã có dữ liệu trùng mã hoặc tên";

    private readonly IHotelRepository _hotels;
    private readonly IGuestClassRepository _guestClasses;
    private readonly IUnitRepository _units;
    private readonly IBookingStatusRepository _bookingSources;
    private readonly IAdvancedNoteRepository _advancedNotes;
    private readonly IComplaintCategoryRepository _complaintCategories;
    private readonly IPaymentRepository _paymentMethods;
    private readonly IWarehouseRepository _warehouses;
    private readonly ITaxAndServiceChargeRepository _taxes;
    private readonly IZoneRepository _zones;
    private readonly IFloorRepository _floors;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IServiceTypeRepository _serviceTypes;
    private readonly IServiceRepository _services;
    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IShiftDefinitionRepository _shifts;
    private readonly IPartnerGroupRepository _partnerGroups;
    private readonly IPartnerRepository _partners;
    private readonly INotificationTemplateRepository _templates;
    private readonly INotificationRuleRepository _rules;
    private readonly ILogger<HotelDefaultsHotelCreatedHandler> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bên nhận với repository của các bảng đích (cùng DbContext với giao dịch của nơi phát). Tham số: repository từng bảng + <paramref name="hotels"/> (đọc khách sạn vừa ghi) + <paramref name="logger"/> (log kỹ thuật).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotels">Repository khách sạn.</param>
    /// <param name="guestClasses">Hạng khách.</param>
    /// <param name="units">Đơn vị tính.</param>
    /// <param name="bookingSources">Nguồn đặt phòng.</param>
    /// <param name="advancedNotes">Ghi chú nâng cao.</param>
    /// <param name="complaintCategories">Loại khiếu nại.</param>
    /// <param name="paymentMethods">Hình thức thanh toán.</param>
    /// <param name="warehouses">Kho.</param>
    /// <param name="taxes">Mức thuế phí.</param>
    /// <param name="zones">Khu vực.</param>
    /// <param name="floors">Tầng.</param>
    /// <param name="roomTypes">Loại phòng.</param>
    /// <param name="serviceTypes">Loại dịch vụ.</param>
    /// <param name="services">Dịch vụ.</param>
    /// <param name="bindings">Gán dịch vụ cấu hình.</param>
    /// <param name="shifts">Ca làm việc.</param>
    /// <param name="partnerGroups">Nhóm đối tác.</param>
    /// <param name="partners">Đối tác.</param>
    /// <param name="templates">Mẫu thông báo.</param>
    /// <param name="rules">Quy tắc thông báo.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public HotelDefaultsHotelCreatedHandler(
        IHotelRepository hotels,
        IGuestClassRepository guestClasses,
        IUnitRepository units,
        IBookingStatusRepository bookingSources,
        IAdvancedNoteRepository advancedNotes,
        IComplaintCategoryRepository complaintCategories,
        IPaymentRepository paymentMethods,
        IWarehouseRepository warehouses,
        ITaxAndServiceChargeRepository taxes,
        IZoneRepository zones,
        IFloorRepository floors,
        IRoomTypeRepository roomTypes,
        IServiceTypeRepository serviceTypes,
        IServiceRepository services,
        IHotelServiceBindingRepository bindings,
        IShiftDefinitionRepository shifts,
        IPartnerGroupRepository partnerGroups,
        IPartnerRepository partners,
        INotificationTemplateRepository templates,
        INotificationRuleRepository rules,
        ILogger<HotelDefaultsHotelCreatedHandler> logger)
    {
        _hotels = hotels;
        _guestClasses = guestClasses;
        _units = units;
        _bookingSources = bookingSources;
        _advancedNotes = advancedNotes;
        _complaintCategories = complaintCategories;
        _paymentMethods = paymentMethods;
        _warehouses = warehouses;
        _taxes = taxes;
        _zones = zones;
        _floors = floors;
        _roomTypes = roomTypes;
        _serviceTypes = serviceTypes;
        _services = services;
        _bindings = bindings;
        _shifts = shifts;
        _partnerGroups = partnerGroups;
        _partners = partners;
        _templates = templates;
        _rules = rules;
        _logger = logger;
    }

    /// <summary>
    /// Hàm làm gì: nạp bộ chuẩn cho khách sạn mới. Tham số: <paramref name="event"/> — EV-18 (chỉ dùng <c>HotelId</c>); <paramref name="ct"/> — token huỷ.
    /// Trả về: tác vụ hoàn tất khi mọi dòng đã được lưu trong giao dịch. Tác dụng phụ: INSERT các dòng của <see cref="HotelStandardCatalog"/> và ba lần <c>SaveChanges</c> (chưa commit — nơi phát commit).
    /// </summary>
    /// <remarks>
    /// [Rule] Ba lượt lưu theo phụ thuộc Id (không có khoá ngoại vật lý, nên Id phải có trước): (1) danh mục không phụ thuộc + khu vực / loại phòng / loại dịch vụ / ca / nhóm đối tác / mẫu thông báo; (2) tầng · dịch vụ · đối tác · quy tắc (trỏ Id lượt 1 theo mã / tên); (3) gán dịch vụ cấu hình.
    /// Mỗi bản ghi đi qua <c>AddForNewHotelAsync</c> (đánh dấu Added, KHÔNG gọi CSDL) nên mỗi lượt là MỘT lô INSERT — không N+1. <c>CreatedDate</c> / <c>CreatedUser</c> lấy từ CHÍNH dòng khách sạn vừa ghi (người đang tạo, giờ Việt Nam do K77 đặt — R-02-01-49).
    /// [Side-effect] Vi phạm chỉ mục duy nhất ⇒ <see cref="EventRejectedException"/> (⇒ rollback); lỗi khác (kể cả khách sạn không đọc được, danh mục sai tham chiếu) ném nguyên ⇒ K77 rollback, không nuốt.
    /// </remarks>
    /// <param name="event">Sự kiện EV-18.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public async Task HandleAsync(HotelCreatedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        // [Guard] Khách sạn phải đọc được trong giao dịch đang mở; thiếu = sự kiện sai (lỗi lập trình), không phải lời từ chối cho người dùng.
        var hotel = await _hotels.GetByIdAsync(@event.HotelId, cancellationToken: ct)
            ?? throw new InvalidOperationException($"EV-18 trỏ tới khách sạn #{@event.HotelId} không đọc được trong giao dịch hiện tại.");
        var at = hotel.CreatedDate;
        var by = hotel.CreatedUser;

        try
        {
            // ── Lượt 1: không phụ thuộc Id ─────────────────────────────────────────────────────────────────────────
            await AddAllAsync(_guestClasses.AddForNewHotelAsync, hotel, HotelStandardCatalog.GuestClasses.Select(x => new GuestClass { Code = x.Code, Name = x.Name, Note = x.Note, IsHighlighted = x.IsHighlighted, Status = true, CreatedDate = at, CreatedUser = by }), ct);
            var units = HotelStandardCatalog.Units.Select(x => new Unit { Code = x.Code, Name = x.Name, Status = true, CreatedDate = at, CreatedUser = by }).ToList();
            await AddAllAsync(_units.AddForNewHotelAsync, hotel, units, ct);
            await AddAllAsync(_bookingSources.AddForNewHotelAsync, hotel, HotelStandardCatalog.BookingSources.Select(x => new BookingStatus { Code = x.Code, Name = x.Name, Status = true, CreatedDate = at, CreatedUser = by }), ct);
            await AddAllAsync(_advancedNotes.AddForNewHotelAsync, hotel, HotelStandardCatalog.AdvancedNotes.Select(x => new AdvancedNote { Code = x.Code, Name = x.Name, Type = x.Type, Status = true, CreatedDate = at, CreatedUser = by }), ct);
            await AddAllAsync(_complaintCategories.AddForNewHotelAsync, hotel, HotelStandardCatalog.ComplaintCategories.Select(x => new ComplaintCategory { Code = x.Code, Name = x.Name, Status = true, CreatedDate = at, CreatedUser = by }), ct);
            await AddAllAsync(_paymentMethods.AddForNewHotelAsync, hotel, HotelStandardCatalog.PaymentMethods.Select(x => new Payment { Code = x.Code, Name = x.Name, Status = true, CreatedDate = at, CreatedUser = by }), ct);

            var warehouses = HotelStandardCatalog.ExtraWarehouses.Select(x => new Warehouse { Code = x.Code, Name = x.Name, IsActive = true, CreatedDate = at, CreatedUser = by }).ToList();
            await AddAllAsync(_warehouses.AddForNewHotelAsync, hotel, warehouses, ct);
            await AddAllAsync(_taxes.AddForNewHotelAsync, hotel, HotelStandardCatalog.ExtraTaxPercentages.Select(p => new TaxAndServiceCharge { Type = ETaxServiceChargeType.Tax, Percentage = p, Status = true, CreatedDate = at, CreatedUser = by }), ct);

            var zone = new Zone { Code = HotelStandardCatalog.HotelZone.Code, Name = HotelStandardCatalog.HotelZone.Name, Type = EZoneType.Hotel, Status = true, CreatedDate = at, CreatedUser = by };
            await AddAllAsync(_zones.AddForNewHotelAsync, hotel, [zone], ct);
            await AddAllAsync(_roomTypes.AddForNewHotelAsync, hotel, HotelStandardCatalog.RoomTypes.Select(x => new RoomType { Code = x.Code, Name = x.Name, GuestNumber = x.GuestNumber, Order = x.Order, Status = true, CreatedDate = at, CreatedUser = by }), ct);
            var serviceTypes = HotelStandardCatalog.ServiceTypes.Select(x => new ServiceType { Code = x.Code, Name = x.Name, Nature = x.Nature, RequireRoom = x.RequireRoom, PaymentKind = x.PaymentKind, Status = true, CreatedDate = at, CreatedUser = by }).ToList();
            await AddAllAsync(_serviceTypes.AddForNewHotelAsync, hotel, serviceTypes, ct);
            await AddAllAsync(_shifts.AddForNewHotelAsync, hotel, HotelStandardCatalog.Shifts.Select(x => new ShiftDefinition { Name = x.Name, StartTime = x.StartTime, EndTime = x.EndTime, Order = x.Order, IsActive = true, CreatedDate = at, CreatedUser = by, UpdatedDate = at }), ct);
            var groups = HotelStandardCatalog.PartnerGroups.Select(x => new PartnerGroup { Code = x.Code, Name = x.Name, IsOta = x.IsOta, Status = true, CreatedDate = at, CreatedUser = by }).ToList();
            await AddAllAsync(_partnerGroups.AddForNewHotelAsync, hotel, groups, ct);
            var templates = HotelStandardCatalog.NotificationTemplates.Select(x => new NotificationTemplate
            {
                Code = x.Code, Name = x.Name, TriggerCode = NotificationTriggerCodes.FromCode(x.TriggerCode), Channel = x.Channel, Subject = x.Subject, BodyTemplate = x.Body, IsActive = true, CreatedDate = at, CreatedUser = by,
            }).ToList();
            await AddAllAsync(_templates.AddForNewHotelAsync, hotel, templates, ct);
            await _hotels.SaveChangesAsync(ct);   // lưu NGAY: có Id cho lượt 2 và vi phạm chỉ mục duy nhất lộ ra ở đây (chưa commit)

            // ── Lượt 2: trỏ Id của lượt 1 theo mã / tên TRONG chính khách sạn mới ───────────────────────────────────────
            var floors = Enumerable.Range(1, HotelStandardCatalog.FloorCount)
                .Select(n => new Floor { ZoneId = zone.Id, Code = HotelStandardCatalog.FloorCode(n), Name = HotelStandardCatalog.FloorName(n), Order = n, Status = true, CreatedDate = at, CreatedUser = by });
            await AddAllAsync(_floors.AddForNewHotelAsync, hotel, floors, ct);

            var unitIds = units.ToDictionary(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
            var typeIds = serviceTypes.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);
            var warehouseIds = warehouses.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);
            var services = HotelStandardCatalog.Services.Select(x => new Service
            {
                ServiceTypeId = Lookup(typeIds, x.TypeCode, "loại dịch vụ"),
                Code = x.Code, Name = x.Name,
                UnitId = x.UnitName is null ? null : Lookup(unitIds, x.UnitName, "đơn vị tính"),
                Price = 0, TaxRate = x.TaxRate, ServiceCharge = x.ServiceCharge, IsNET = x.IsNet, BillType = x.BillType,
                IsAllowEditPrice = x.IsAllowEditPrice, IsDiscountTrans = x.IsDiscountTrans, IsCash = x.IsCash, RequirePaymentRef = x.RequirePaymentRef,
                WarehouseId = x.WarehouseCode is null ? null : Lookup(warehouseIds, x.WarehouseCode, "kho"),
                Status = true, CreatedDate = at, CreatedUser = by,
            }).ToList();
            await AddAllAsync(_services.AddForNewHotelAsync, hotel, services, ct);

            var groupIds = groups.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);
            await AddAllAsync(_partners.AddForNewHotelAsync, hotel, [new Partner
            {
                PartnerGroupId = Lookup(groupIds, HotelStandardCatalog.DefaultPartnerGroupCode, "nhóm đối tác"),
                Code = HotelStandardCatalog.DefaultPartner.Code, Name = HotelStandardCatalog.DefaultPartner.Name, IsDefault = true, Status = true, CreatedDate = at, CreatedUser = by,
            }], ct);

            var templateIds = templates.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);
            await AddAllAsync(_rules.AddForNewHotelAsync, hotel, HotelStandardCatalog.NotificationRules.Select(x => new NotificationRule
            {
                TriggerCode = x.TriggerCode, Channel = x.Channel, TemplateId = Lookup(templateIds, x.TemplateCode, "mẫu thông báo"), LeadOffset = x.LeadOffset, SendAtTime = x.SendAtTime, IsActive = x.IsActive, CreatedDate = at, CreatedUser = by,
            }), ct);
            await _hotels.SaveChangesAsync(ct);

            // ── Lượt 3: gán dịch vụ cấu hình (trỏ Id dịch vụ của lượt 2) ───────────────────────────────────────────────
            var serviceIds = services.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);
            await AddAllAsync(_bindings.AddForNewHotelAsync, hotel, HotelStandardCatalog.Bindings.Select(x => new HotelServiceBinding
            {
                BindingCode = x.BindingCode, ServiceId = Lookup(serviceIds, x.ServiceCode, "dịch vụ"), CreatedDate = at, CreatedUser = by,
            }), ct);
            await _hotels.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // [Guard] Khách sạn mới đã có dòng trùng mã / tên với bộ chuẩn (dữ liệu mồ côi, Id bị tái dùng…) ⇒ từ chối, K77 rollback toàn bộ.
            _logger.LogWarning("Bộ danh mục chuẩn từ chối sự kiện thêm khách sạn: {RejectionCode}", DefaultsConflictCode);
            throw new EventRejectedException(DefaultsConflictCode, DefaultsConflictMessage, ex);
        }
    }

    /// <summary>
    /// Hàm làm gì: đánh dấu Added MỘT lô bản ghi của khách sạn mới qua đường ghi hẹp H1b. Tham số: <paramref name="add"/> — hàm <c>AddForNewHotelAsync</c> của repository đích (truyền dạng nhóm phương thức để tệp này không nhắc giao diện ghi chéo); <paramref name="hotel"/> — khách sạn vừa INSERT trong giao dịch; <paramref name="items"/> — bản ghi; <paramref name="ct"/> — token huỷ.
    /// Trả về: tác vụ hoàn tất khi đã đánh dấu hết (chưa lưu — không gọi CSDL). Tác dụng phụ: cấp giấy phép MỘT LẦN cho từng bản ghi; ném nếu repository không được bật đường ghi hẹp hoặc khách sạn không phải khách sạn vừa INSERT trong giao dịch này.
    /// </summary>
    /// <typeparam name="T">Entity theo khách sạn.</typeparam>
    /// <param name="add">Hàm AddForNewHotelAsync của repository đích.</param>
    /// <param name="hotel">Khách sạn mới.</param>
    /// <param name="items">Bản ghi sẽ INSERT.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    private static async Task AddAllAsync<T>(Func<IHotelRoot, T, CancellationToken, Task> add, IHotelRoot hotel, IEnumerable<T> items, CancellationToken ct) where T : class
    {
        foreach (var item in items)
            await add(hotel, item, ct);
    }

    /// <summary>
    /// Hàm làm gì: tra Id theo mã / tên trong bảng vừa lưu ở lượt trước. Tham số: <paramref name="ids"/> — bảng tra; <paramref name="key"/> — mã / tên cần tìm; <paramref name="what"/> — tên loại (cho thông điệp lỗi).
    /// Trả về: Id. Tác dụng phụ: ném <see cref="InvalidOperationException"/> khi danh mục tham chiếu mã không có (lỗi lập trình của <see cref="HotelStandardCatalog"/> — test đối chiếu bắt trước khi tới đây).
    /// </summary>
    /// <param name="ids">Bảng tra mã / tên → Id.</param>
    /// <param name="key">Mã hoặc tên.</param>
    /// <param name="what">Loại đối tượng.</param>
    /// <returns>Id tìm được.</returns>
    private static int Lookup(Dictionary<string, int> ids, string key, string what)
        => ids.TryGetValue(key, out var id) ? id : throw new InvalidOperationException($"Bộ danh mục chuẩn tham chiếu {what} '{key}' không có trong chính bộ chuẩn.");
}
