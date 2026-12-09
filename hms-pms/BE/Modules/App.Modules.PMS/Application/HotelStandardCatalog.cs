using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// BỘ DANH MỤC + CẤU HÌNH CHUẨN của khách sạn MỚI — NGUỒN DỮ LIỆU MỘT CHỖ Ở MÃ (A-107, làm tiếp A-106 / A-97 / A-101; F-02-01 R-02-01-33): bên nhận EV-18 <c>HotelDefaultsHotelCreatedHandler</c> nạp đúng các danh mục dưới đây cho khách sạn VỪA TẠO, trong giao dịch K77.
/// <para>Nội dung KHỚP từng chữ với các script nạp cho khách sạn ĐANG CÓ — bộ test <c>HotelStandardCatalogScriptTests</c> đối chiếu mã, tên và giá trị với chính các script (đổi một chữ ở một bên thì test đỏ): (a) MOD-01 = dòng khởi tạo của SRS
/// (<c>doc/modules/MOD-01…/06_tich-hop.md</c> mục 6, BR-M01-046) + <c>2026-11-22_seed-danh-muc-khach-san.sql</c>, số dòng trên dev 8 / 19 / 14 / 15 / 12 / 8; (b) bộ chuẩn A-106 = <c>2026-11-29_seed-bo-chuan-khach-san.sql</c> (BỎ khối phòng mẫu);
/// (c) 17 mẫu + 17 quy tắc thông báo = <c>2026-11-29_seed-mau-thong-bao-theo-khach-san.sql</c> / <c>…quy-tac…sql</c> (nguyên văn <c>doc/modules/MOD-14…/05_du-lieu.md</c>).</para>
/// <para>KHÔNG nằm ở đây (cố ý): phòng mẫu, bảng giá, <c>TimeSystem</c> (bên nhận riêng của MOD-11), các bảng thiết lập để trống theo đặc tả (ShiftSetting, StockSetting, FolioSetting, StayDeclarationSetting, NotificationHotelSetting, TicketPriceHourSetting, EInvoiceSetting);
/// ba mức thuế phí + Kho chính do <c>HotelService</c> nạp (A-95, <see cref="HotelDefaults"/> / <see cref="Warehouse.MainWarehouseCode"/>) — danh mục này chỉ BỔ SUNG phần còn thiếu để không ghi trùng.</para>
/// </summary>
public static partial class HotelStandardCatalog
{
    /// <summary>Dòng mã + tên của các danh mục chỉ có hai cột (đơn vị tính, nguồn đặt phòng, hình thức thanh toán, loại khiếu nại, kho).</summary>
    /// <param name="Code">Mã.</param>
    /// <param name="Name">Tên.</param>
    public sealed record CodeName(string Code, string Name);

    /// <summary>Hạng khách (<c>GuestClass</c>).</summary>
    /// <param name="Code">Mã.</param>
    /// <param name="Name">Tên.</param>
    /// <param name="Note">Ghi chú (trống được).</param>
    /// <param name="IsHighlighted">Hạng nổi bật.</param>
    public sealed record GuestClassItem(string Code, string Name, string? Note, bool IsHighlighted);

    /// <summary>Ghi chú nâng cao (<c>AdvancedNote</c>).</summary>
    /// <param name="Code">Mã.</param>
    /// <param name="Name">Tên.</param>
    /// <param name="Type">Khách thấy được / chỉ nhân viên.</param>
    public sealed record AdvancedNoteItem(string Code, string Name, EAdvancedNoteType Type);

    /// <summary>Loại phòng (<c>RoomType</c>).</summary>
    /// <param name="Code">Mã.</param>
    /// <param name="Name">Tên.</param>
    /// <param name="GuestNumber">Số khách tối đa.</param>
    /// <param name="Order">Thứ tự hiển thị.</param>
    public sealed record RoomTypeItem(string Code, string Name, int GuestNumber, int Order);

    /// <summary>Loại dịch vụ (<c>ServiceType</c>).</summary>
    /// <param name="Code">Mã.</param>
    /// <param name="Name">Tên.</param>
    /// <param name="Nature">Doanh thu / thanh toán.</param>
    /// <param name="RequireRoom">Bắt buộc gắn phòng.</param>
    /// <param name="PaymentKind">Dấu thanh toán (chỉ loại Thanh toán).</param>
    public sealed record ServiceTypeItem(string Code, string Name, EServiceTypeNature Nature, bool RequireRoom, EServiceTypePaymentKind? PaymentKind);

    /// <summary>Dịch vụ (<c>Service</c>): loại / đơn vị / kho trỏ bằng MÃ hoặc TÊN trong CHÍNH khách sạn, không bằng Id.</summary>
    /// <param name="Code">Mã.</param>
    /// <param name="Name">Tên.</param>
    /// <param name="TypeCode">Mã loại dịch vụ.</param>
    /// <param name="UnitName">Tên đơn vị tính (trống = không đơn vị).</param>
    /// <param name="TaxRate">Thuế suất mặc định (%).</param>
    /// <param name="ServiceCharge">Phí dịch vụ mặc định (%).</param>
    /// <param name="IsNet">Giá niêm yết đã gồm thuế.</param>
    /// <param name="IsAllowEditPrice">Cho sửa giá khi bán.</param>
    /// <param name="IsDiscountTrans">Giảm giá toàn đơn.</param>
    /// <param name="IsCash">Thanh toán tiền mặt (gắn ca).</param>
    /// <param name="RequirePaymentRef">Bắt mã tham chiếu thanh toán.</param>
    /// <param name="BillType">Kiểu ghi bill.</param>
    /// <param name="WarehouseCode">Mã kho xuất (trống = không kho).</param>
    public sealed record ServiceItem(string Code, string Name, string TypeCode, string? UnitName, decimal TaxRate, decimal ServiceCharge, bool IsNet, bool IsAllowEditPrice, bool IsDiscountTrans, bool IsCash, bool RequirePaymentRef, EBillType BillType, string? WarehouseCode);

    /// <summary>Gán dịch vụ cấu hình (<c>HotelServiceBinding</c>).</summary>
    /// <param name="BindingCode">Mã gán (ROOM_DAY…).</param>
    /// <param name="ServiceCode">Mã dịch vụ được gán.</param>
    public sealed record BindingItem(string BindingCode, string ServiceCode);

    /// <summary>Ca làm việc (<c>ShiftDefinition</c>).</summary>
    /// <param name="Name">Tên ca.</param>
    /// <param name="StartTime">Giờ bắt đầu.</param>
    /// <param name="EndTime">Giờ kết thúc.</param>
    /// <param name="Order">Thứ tự.</param>
    public sealed record ShiftItem(string Name, TimeOnly StartTime, TimeOnly EndTime, int Order);

    /// <summary>Nhóm đối tác (<c>PartnerGroup</c>).</summary>
    /// <param name="Code">Mã.</param>
    /// <param name="Name">Tên.</param>
    /// <param name="IsOta">Nhóm kênh OTA.</param>
    public sealed record PartnerGroupItem(string Code, string Name, bool IsOta);

    /// <summary>Mẫu thông báo (<c>NotificationTemplate</c>).</summary>
    /// <param name="Code">Mã mẫu.</param>
    /// <param name="Name">Tên mẫu.</param>
    /// <param name="TriggerCode">Mã loại thông báo (EV-01…).</param>
    /// <param name="Channel">Kênh.</param>
    /// <param name="Subject">Tiêu đề (SMS: trống).</param>
    /// <param name="Body">Nội dung.</param>
    public sealed record TemplateItem(string Code, string Name, string TriggerCode, ENotificationChannel Channel, string? Subject, string Body);

    /// <summary>Quy tắc thông báo (<c>NotificationRule</c>) — trỏ mẫu cùng khách sạn theo <paramref name="TemplateCode"/>.</summary>
    /// <param name="TemplateCode">Mã mẫu cùng dòng.</param>
    /// <param name="TriggerCode">Mã loại thông báo.</param>
    /// <param name="Channel">Kênh.</param>
    /// <param name="LeadOffset">Độ lệch thời điểm gửi (ngày / phút theo loại).</param>
    /// <param name="SendAtTime">Giờ gửi.</param>
    /// <param name="IsActive">Quy tắc hoạt động.</param>
    public sealed record RuleItem(string TemplateCode, string TriggerCode, ENotificationChannel Channel, int? LeadOffset, TimeOnly? SendAtTime, bool IsActive);

    // ═══ (a) MOD-01 ═══════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Hạng khách: 3 dòng khởi tạo của SRS (BR-M01-046) + 5 dòng của script 2026-11-22 = 8.</summary>
    public static readonly IReadOnlyList<GuestClassItem> GuestClasses =
    [
        new("THUONG", "Thường", null, false),
        new("VIP", "VIP", null, true),
        new("VVIP", "VVIP", null, true),
        new("KHACH_QUEN", "Khách quen", "Khách đã lưu trú nhiều lần — ưu tiên chăm sóc, nhận phòng nhanh.", true),
        new("DOANH_NGHIEP", "Doanh nghiệp", "Khách theo hợp đồng / giá công ty; thường xuất hoá đơn công ty.", false),
        new("DOAN_TOUR", "Đoàn / Tour", "Khách đi theo đoàn hoặc công ty du lịch; đặt nhiều phòng cùng lúc.", false),
        new("NOI_BO", "Nội bộ", "Nhân viên, đối tác, khách mời nội bộ.", false),
        new("CAN_LUU_Y", "Khách cần lưu ý", "Lễ tân cần chú ý khi nhận phòng (ví dụ từng phát sinh vấn đề thanh toán / ứng xử).", true),
    ];

    /// <summary>Đơn vị tính: 6 dòng khởi tạo của SRS + 13 dòng của script 2026-11-22 = 19.</summary>
    public static readonly IReadOnlyList<CodeName> Units =
    [
        new("CAI", "Cái"),
        new("CHAI", "Chai"),
        new("LON", "Lon"),
        new("DEM", "Đêm"),
        new("GIO", "Giờ"),
        new("PHAN", "Phần"),
        new("LY", "Ly"),
        new("HOP", "Hộp"),
        new("GOI", "Gói"),
        new("BO", "Bộ"),
        new("KG", "Kg"),
        new("LIT", "Lít"),
        new("TUI", "Túi"),
        new("CHIEC", "Chiếc"),
        new("LUOT", "Lượt"),
        new("LAN", "Lần"),
        new("NGAY", "Ngày"),
        new("NGUOI", "Người"),
        new("CHUYEN", "Chuyến"),
    ];

    /// <summary>Nguồn đặt phòng (bảng <c>BookingStatus</c>): 4 dòng khởi tạo của SRS + 10 dòng của script 2026-11-22 = 14.</summary>
    public static readonly IReadOnlyList<CodeName> BookingSources =
    [
        new("TRUC_TIEP", "Trực tiếp"),
        new("DIEN_THOAI", "Điện thoại"),
        new("WEBSITE", "Website"),
        new("OTA", "OTA"),
        new("EMAIL", "Email"),
        new("MXH", "Mạng xã hội (Zalo / Facebook)"),
        new("DOANH_NGHIEP", "Công ty / doanh nghiệp"),
        new("DAI_LY", "Đại lý du lịch"),
        new("GIOI_THIEU", "Khách giới thiệu"),
        new("BOOKING_COM", "Booking.com"),
        new("AGODA", "Agoda"),
        new("TRAVELOKA", "Traveloka"),
        new("EXPEDIA", "Expedia"),
        new("AIRBNB", "Airbnb"),
    ];

    /// <summary>Ghi chú nâng cao: 15 dòng của script 2026-11-22 (SRS không có dữ liệu khởi tạo; dev duyệt nạp như bản ghi thường).</summary>
    public static readonly IReadOnlyList<AdvancedNoteItem> AdvancedNotes =
    [
        new("VIEW_BIEN", "Hướng biển", EAdvancedNoteType.GuestFacing),
        new("VIEW_PHO", "Hướng phố", EAdvancedNoteType.GuestFacing),
        new("BAN_CONG", "Có ban công", EAdvancedNoteType.GuestFacing),
        new("TANG_CAO", "Tầng cao", EAdvancedNoteType.GuestFacing),
        new("YEN_TINH", "Phòng yên tĩnh", EAdvancedNoteType.GuestFacing),
        new("GAN_THANG_MAY", "Gần thang máy", EAdvancedNoteType.GuestFacing),
        new("KHONG_HUT_THUOC", "Không hút thuốc", EAdvancedNoteType.GuestFacing),
        new("CUA_THONG", "Cửa thông phòng", EAdvancedNoteType.GuestFacing),
        new("CAN_DON_KY", "Cần dọn kỹ", EAdvancedNoteType.InternalOnly),
        new("UU_TIEN_VIP", "Ưu tiên khách VIP", EAdvancedNoteType.InternalOnly),
        new("KHONG_XEP_DOAN", "Không xếp khách đoàn", EAdvancedNoteType.InternalOnly),
        new("DIEU_HOA_ON", "Điều hoà ồn, chờ sửa", EAdvancedNoteType.InternalOnly),
        new("NUOC_NONG_YEU", "Nước nóng yếu, chờ sửa", EAdvancedNoteType.InternalOnly),
        new("MOI_SUA_CHUA", "Mới sửa, kiểm tra trước khi giao", EAdvancedNoteType.InternalOnly),
        new("GAN_THI_CONG", "Gần khu thi công", EAdvancedNoteType.InternalOnly),
    ];

    /// <summary>Loại khiếu nại: 12 dòng của script 2026-11-22 (MOD-13 cần ít nhất một loại đang dùng — R-01-06-11).</summary>
    public static readonly IReadOnlyList<CodeName> ComplaintCategories =
    [
        new("PHONG_OC", "Phòng ốc / cơ sở vật chất"),
        new("VE_SINH", "Vệ sinh / buồng phòng"),
        new("TIENG_ON", "Tiếng ồn"),
        new("TIEN_NGHI", "Tiện nghi (điều hoà, wifi, nước nóng)"),
        new("DICH_VU", "Chất lượng dịch vụ"),
        new("THAI_DO_NV", "Thái độ nhân viên"),
        new("AN_UONG", "Ăn uống"),
        new("HOA_DON", "Hoá đơn / thanh toán"),
        new("DAT_PHONG", "Đặt phòng / nhận trả phòng"),
        new("AN_NINH", "An ninh / mất đồ"),
        new("GIA_CA", "Giá cả"),
        new("KHAC", "Khác"),
    ];

    /// <summary>Hình thức thanh toán (bảng <c>Payment</c>): 3 dòng khởi tạo của SRS + 5 dòng của script 2026-11-22 = 8.</summary>
    public static readonly IReadOnlyList<CodeName> PaymentMethods =
    [
        new("TIEN_MAT", "Tiền mặt"),
        new("CHUYEN_KHOAN", "Chuyển khoản"),
        new("THE", "Thẻ"),
        new("QR", "Quét mã QR"),
        new("VI_DIEN_TU", "Ví điện tử"),
        new("CONG_NO", "Ghi nợ công ty"),
        new("VOUCHER", "Voucher / phiếu quà tặng"),
        new("OTA_THU_HO", "OTA thu hộ"),
    ];

    // ═══ (b) Bộ chuẩn A-106 ═══════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Kho BỔ SUNG (Kho chính <see cref="Warehouse.MainWarehouseCode"/> do <c>HotelService</c> nạp, không nằm ở đây).</summary>
    public static readonly IReadOnlyList<CodeName> ExtraWarehouses =
    [
        new("KHO_MINIBAR", "Kho minibar"),
        new("KHO_BUONG_PHONG", "Kho buồng phòng"),
    ];

    /// <summary>Mức VAT BỔ SUNG = các mức hợp lệ (<see cref="HotelDefaults.AllowedTaxRates"/>) trừ các mức <c>HotelService</c> đã nạp (<see cref="HotelDefaults.TaxPercentages"/>) = 0 và 5 — không ghi trùng (A-107).</summary>
    public static IReadOnlyList<decimal> ExtraTaxPercentages { get; } = HotelDefaults.AllowedTaxRates.Except(HotelDefaults.TaxPercentages).ToList();

    /// <summary>Khu vực (<c>Zone</c>): MỘT khu loại Khu phòng nghỉ — điều kiện sẵn sàng F-02-14.</summary>
    public static readonly CodeName HotelZone = new("KHOI_KHACH_SAN", "Khối khách sạn");

    /// <summary>Số tầng nạp trong <see cref="HotelZone"/> (mã <c>TANG_n</c>, tên «Tầng n», thứ tự n).</summary>
    public const int FloorCount = 5;

    /// <summary>Hàm làm gì: mã tầng thứ <paramref name="number"/>. Tham số: <paramref name="number"/> — 1…<see cref="FloorCount"/>. Trả về: <c>TANG_n</c>. Tác dụng phụ: không.</summary>
    /// <param name="number">Số tầng.</param>
    /// <returns>Mã tầng.</returns>
    public static string FloorCode(int number) => $"TANG_{number}";

    /// <summary>Hàm làm gì: tên tầng thứ <paramref name="number"/>. Tham số: <paramref name="number"/> — số tầng. Trả về: «Tầng n». Tác dụng phụ: không.</summary>
    /// <param name="number">Số tầng.</param>
    /// <returns>Tên tầng.</returns>
    public static string FloorName(int number) => $"Tầng {number}";

    /// <summary>Loại phòng: 5 loại (không có phòng mẫu — A-107).</summary>
    public static readonly IReadOnlyList<RoomTypeItem> RoomTypes =
    [
        new("STD_DON", "Standard đơn", 1, 1),
        new("STD_DOI", "Standard đôi", 2, 2),
        new("DELUXE", "Deluxe", 2, 3),
        new("FAMILY", "Family", 4, 4),
        new("SUITE", "Suite", 3, 5),
    ];

    /// <summary>Loại dịch vụ: 6 loại doanh thu + 4 loại thanh toán (thanh toán · đặt cọc · hoàn tiền · công nợ).</summary>
    public static readonly IReadOnlyList<ServiceTypeItem> ServiceTypes =
    [
        new("TIEN_PHONG", "Tiền phòng", EServiceTypeNature.Revenue, true, null),
        new("PHU_PHI", "Phụ phí và đền bù", EServiceTypeNature.Revenue, true, null),
        new("AN_UONG", "Ăn uống", EServiceTypeNature.Revenue, true, null),
        new("MINIBAR", "Minibar và đồ uống", EServiceTypeNature.Revenue, true, null),
        new("TIEN_ICH", "Tiện ích và vận chuyển", EServiceTypeNature.Revenue, true, null),
        new("GIAM_GIA", "Giảm giá", EServiceTypeNature.Revenue, true, null),
        new("THANH_TOAN", "Thanh toán", EServiceTypeNature.Payment, false, EServiceTypePaymentKind.Payment),
        new("DAT_COC", "Đặt cọc", EServiceTypeNature.Payment, false, EServiceTypePaymentKind.Deposit),
        new("HOAN_TIEN", "Hoàn tiền", EServiceTypeNature.Payment, false, EServiceTypePaymentKind.Refund),
        new("CONG_NO", "Công nợ", EServiceTypeNature.Payment, false, EServiceTypePaymentKind.Receivable),
    ];

    /// <summary>Dịch vụ: 14 dịch vụ doanh thu + 9 dịch vụ thanh toán (tiền mặt gắn ca; chuyển khoản / thẻ / QR bắt mã tham chiếu). Thuế suất dịch vụ MẶC ĐỊNH 8 % (phí dịch vụ 0 %, ăn uống 5 %), giá niêm yết đã gồm thuế — kế toán chỉnh.</summary>
    public static readonly IReadOnlyList<ServiceItem> Services =
    [
        new("TIEN_PHONG_NGAY", "Tiền phòng theo ngày", "TIEN_PHONG", "Đêm", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("TIEN_PHONG_GIO", "Tiền phòng theo giờ", "TIEN_PHONG", "Giờ", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("PHU_PHI_DEN_SOM", "Phụ phí nhận phòng sớm", "PHU_PHI", "Lần", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("PHU_PHI_VE_MUON", "Phụ phí trả phòng muộn", "PHU_PHI", "Lần", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("PHI_HUY_PHONG", "Phí huỷ phòng", "PHU_PHI", "Lần", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("DEN_BU", "Đền bù cho khách", "PHU_PHI", "Lần", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("PHU_THU_THEM_NGUOI", "Phụ thu thêm người", "PHU_PHI", "Người", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("AN_SANG", "Ăn sáng", "AN_UONG", "Phần", 8m, 5m, true, true, false, false, false, EBillType.Default, null),
        new("AN_UONG_KHAC", "Ăn uống tại phòng / nhà hàng", "AN_UONG", "Phần", 8m, 5m, true, true, false, false, false, EBillType.Default, null),
        new("MINIBAR", "Minibar", "MINIBAR", "Cái", 8m, 0m, true, false, false, false, false, EBillType.BillItems, "KHO_MINIBAR"),
        new("GIAT_UI", "Giặt ủi", "TIEN_ICH", "Kg", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("DUA_DON_SAN_BAY", "Đưa đón sân bay", "TIEN_ICH", "Chuyến", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("THUE_XE", "Thuê xe", "TIEN_ICH", "Ngày", 8m, 0m, true, true, false, false, false, EBillType.Default, null),
        new("GIAM_GIA_DON", "Giảm giá toàn đơn", "GIAM_GIA", "Lần", 0m, 0m, false, true, true, false, false, EBillType.Default, null),
        new("TT_TIEN_MAT", "Thanh toán tiền mặt", "THANH_TOAN", null, 0m, 0m, false, false, false, true, false, EBillType.Default, null),
        new("TT_CHUYEN_KHOAN", "Thanh toán chuyển khoản", "THANH_TOAN", null, 0m, 0m, false, false, false, false, false, EBillType.Default, null),
        new("TT_THE", "Thanh toán thẻ", "THANH_TOAN", null, 0m, 0m, false, false, false, false, false, EBillType.Default, null),
        new("TT_QR_VI", "Thanh toán QR / ví điện tử", "THANH_TOAN", null, 0m, 0m, false, false, false, false, false, EBillType.Default, null),
        new("DC_TIEN_MAT", "Đặt cọc tiền mặt", "DAT_COC", null, 0m, 0m, false, false, false, true, false, EBillType.Default, null),
        new("DC_CHUYEN_KHOAN", "Đặt cọc chuyển khoản", "DAT_COC", null, 0m, 0m, false, false, false, false, false, EBillType.Default, null),
        new("HT_TIEN_MAT", "Hoàn tiền mặt", "HOAN_TIEN", null, 0m, 0m, false, false, false, true, false, EBillType.Default, null),
        new("HT_CHUYEN_KHOAN", "Hoàn tiền chuyển khoản", "HOAN_TIEN", null, 0m, 0m, false, false, false, false, false, EBillType.Default, null),
        new("CN_CONG_TY", "Ghi nợ công ty", "CONG_NO", null, 0m, 0m, false, false, false, false, false, EBillType.Default, null),
    ];

    /// <summary>Gán dịch vụ cấu hình (ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT, CANCEL_FEE, COMPENSATION).</summary>
    public static readonly IReadOnlyList<BindingItem> Bindings =
    [
        new("ROOM_DAY", "TIEN_PHONG_NGAY"),
        new("ROOM_HOUR", "TIEN_PHONG_GIO"),
        new("EAL_IN", "PHU_PHI_DEN_SOM"),
        new("EAL_OUT", "PHU_PHI_VE_MUON"),
        new("CANCEL_FEE", "PHI_HUY_PHONG"),
        new("COMPENSATION", "DEN_BU"),
    ];

    /// <summary>Ca làm việc: ca sáng 06:00–14:00 · ca chiều 14:00–22:00 · ca đêm 22:00–06:00.</summary>
    public static readonly IReadOnlyList<ShiftItem> Shifts =
    [
        new("Ca sáng", new TimeOnly(6, 0), new TimeOnly(14, 0), 1),
        new("Ca chiều", new TimeOnly(14, 0), new TimeOnly(22, 0), 2),
        new("Ca đêm", new TimeOnly(22, 0), new TimeOnly(6, 0), 3),
    ];

    /// <summary>Nhóm đối tác: Khách lẻ · Công ty / Doanh nghiệp · Đại lý du lịch · OTA.</summary>
    public static readonly IReadOnlyList<PartnerGroupItem> PartnerGroups =
    [
        new("KHACH_LE", "Khách lẻ", false),
        new("DOANH_NGHIEP", "Công ty / Doanh nghiệp", false),
        new("DAI_LY", "Đại lý du lịch", false),
        new("OTA", "OTA (Booking, Agoda, Traveloka…)", true),
    ];

    /// <summary>Đối tác MẶC ĐỊNH «Khách lẻ» (<c>IsDefault</c>) — thuộc nhóm <see cref="DefaultPartnerGroupCode"/> (R-03-02-23, đổi theo A-107: hệ thống TỰ tạo khi tạo khách sạn).</summary>
    public static readonly CodeName DefaultPartner = new("KHACH_LE", "Khách lẻ");

    /// <summary>Mã nhóm đối tác của <see cref="DefaultPartner"/>.</summary>
    public const string DefaultPartnerGroupCode = "KHACH_LE";

    // ═══ (c) Thông báo: hai danh sách NotificationTemplates / NotificationRules nằm ở HotelStandardCatalog.Notifications.cs ═══
}
