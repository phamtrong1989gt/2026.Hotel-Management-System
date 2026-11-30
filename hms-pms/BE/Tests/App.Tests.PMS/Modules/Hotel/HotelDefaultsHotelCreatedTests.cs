using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Bên nhận EV-18 nạp BỘ CHUẨN cho khách sạn MỚI (A-107; F-02-01 R-02-01-33; ghi bằng đường H1b — rủi ro cao, BẮT BUỘC test hành vi): chạy <c>HotelService.CreateHotel</c> THẬT với bộ phát + HAI bên nhận đăng ký thật —
/// đủ dòng từng bảng, khách sạn thứ hai không lẫn dữ liệu, lỗi giữa chừng ⇒ không còn khách sạn và không còn dòng mồ côi, khách sạn ĐẦU TIÊN (ngữ cảnh rỗng) vẫn nạp được, bên nhận không dùng được ngoài giao dịch hay cho khách sạn có sẵn.
/// </summary>
public sealed class HotelDefaultsHotelCreatedTests : IDisposable
{
    /// <summary>Số dòng đúng của từng bảng cho MỘT khách sạn mới: MOD-01 = 8 / 19 / 14 / 15 / 12 / 8 (số dòng hiện có trên dev); kho 1 + 2; mức thuế phí 3 (K77) + 2 (VAT 0, 5); … (nguồn: HotelStandardCatalog + K77 + MOD-11).</summary>
    private static readonly (string Table, int Rows)[] PerHotel =
    [
        ("GuestClass", 8), ("Unit", 19), ("BookingStatus", 14), ("AdvancedNote", 15), ("ComplaintCategory", 12), ("Payment", 8),
        ("Warehouse", 3), ("TaxAndServiceCharge", 5), ("Zone", 1), ("Floor", 5), ("RoomType", 5), ("ServiceType", 10), ("Service", 23), ("HotelServiceBinding", 6),
        ("ShiftDefinition", 3), ("PartnerGroup", 4), ("Partner", 1), ("NotificationTemplate", 17), ("NotificationRule", 17), ("TimeSystem", 1),
    ];

    /// <summary>Bảng KHÔNG được nạp: phòng mẫu, bảng giá, các thiết lập để trống theo đặc tả (A-106 / A-107).</summary>
    private static readonly string[] MustStayEmpty =
        ["Room", "TicketPriceForDay", "TicketPriceForHour", "TicketPriceEALCheckIn", "ShiftSetting", "StayDeclarationSetting", "NotificationHotelSetting", "EInvoiceSetting"];

    private readonly HotelDefaultsRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void AssertNothingWritten(string? skipTable = null)
    {
        _rig.Rows("Hotel").Should().Be(0, "không tạo khách sạn");
        foreach (var (table, _) in PerHotel.Where(x => x.Table != skipTable))
            _rig.Rows(table).Should().Be(0, $"không còn dòng mồ côi ở {table}");
        _rig.Rows("Log").Should().Be(0, "không còn nhật ký (cùng giao dịch)");
    }

    [Fact]
    public async Task KhachSanDauTien_NguCanhRong_NapDuDongTungBang_VaDuDieuKienSanSang()
    {
        using var request = _rig.Request();   // ngữ cảnh rỗng: chưa đơn vị nào có khách sạn

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        var hotel = response.Data!.Id;
        foreach (var (table, rows) in PerHotel)
            _rig.Rows(table, hotel).Should().Be(rows, $"bảng {table}");
        _rig.Rows("GuestClass").Should().Be(8);
        _rig.Rows("Log").Should().Be(1, "bộ chuẩn không có nhật ký riêng: chỉ dòng CreateHotel của K77");
        foreach (var table in MustStayEmpty)
        {
            _rig.TableExists(table).Should().BeTrue($"bảng {table} phải có trong schema thử (đổi tên bảng ⇒ đỏ, không lọc lặng lẽ)");
            _rig.Rows(table).Should().Be(0, $"{table} cố ý để trống (A-106 / A-107)");
        }
        request.HotelContext.Violation.Should().BeNull("đường ghi hẹp không phải vi phạm phạm vi");

        // 8 điều kiện bắt buộc của F-02-14: 7 đạt; ROOM «thiếu» CỐ Ý (A-107: không nạp phòng mẫu).
        _rig.Count($"SELECT COUNT(*) FROM \"Hotel\" WHERE SettingCheckInTime IS NOT NULL AND SettingCheckOutTime IS NOT NULL").Should().Be(1, "STD_TIMES");
        _rig.Count($"SELECT COUNT(*) FROM \"Zone\" WHERE HotelId = {hotel} AND Type = 0 AND Status = 1").Should().BeGreaterThan(0, "ZONE_HOTEL");
        _rig.Count($"SELECT COUNT(*) FROM \"RoomType\" WHERE HotelId = {hotel} AND Status = 1").Should().BeGreaterThan(0, "ROOM_TYPE");
        _rig.Rows("Room", hotel).Should().Be(0, "ROOM — thiếu có chủ ý");
        foreach (var (name, where) in new[] { ("PAY_CASH", "t.PaymentKind = 0 AND s.IsCash = 1"), ("PAY_DEPOSIT", "t.PaymentKind = 1"), ("PAY_REFUND", "t.PaymentKind = 2") })
            _rig.Count($"SELECT COUNT(*) FROM \"Service\" s JOIN \"ServiceType\" t ON t.Id = s.ServiceTypeId WHERE s.HotelId = {hotel} AND s.Status = 1 AND t.Nature = 1 AND {where}").Should().BeGreaterThan(0, name);
        _rig.Count($"SELECT COUNT(*) FROM \"HotelServiceBinding\" b JOIN \"Service\" s ON s.Id = b.ServiceId WHERE b.HotelId = {hotel} AND b.BindingCode = 'ROOM_DAY' AND s.Status = 1").Should().Be(1, "BIND_ROOM_DAY");
        _rig.Count($"SELECT COUNT(*) FROM \"HotelServiceBinding\" b JOIN \"Service\" s ON s.Id = b.ServiceId WHERE b.HotelId = {hotel} AND s.IsNET = 1 AND b.BindingCode IN ('CANCEL_FEE', 'COMPENSATION')").Should().Be(2, "CANCEL_FEE + COMPENSATION cần IsNET");
        _rig.Column($"SELECT BillType FROM \"Service\" WHERE HotelId = {hotel} AND WarehouseId IS NOT NULL").Should().BeEquivalentTo(new[] { "1" }, "dịch vụ có kho (Minibar) ghi bill theo từng sản phẩm — EBillType.BillItems");
        _rig.Count($"SELECT COUNT(*) FROM \"Service\" WHERE HotelId = {hotel} AND BillType <> 0").Should().Be(1, "chỉ Minibar khác kiểu bill mặc định");
        _rig.Count($"SELECT COUNT(*) FROM \"Partner\" WHERE HotelId = {hotel} AND IsDefault = 1 AND Code = 'KHACH_LE'").Should().Be(1, "đối tác mặc định «Khách lẻ» (R-03-02-23 đổi theo A-107)");
        _rig.Count($"SELECT COUNT(*) FROM \"NotificationRule\" WHERE HotelId = {hotel} AND IsActive = 1").Should().Be(11, "11 quy tắc hoạt động (R-14-02-19)");
    }

    [Fact]
    public async Task ThamChieuNoiBo_TroDungBanGhiCuaChinhKhachSanMoi_KhongMoCoi()
    {
        using var request = _rig.Request();
        var hotel = (await request.CreateHotelAsync()).Data!.Id;

        // mỗi khoá «ảo» (không có khoá ngoại vật lý) phải trỏ tới dòng CÙNG khách sạn
        _rig.Count("SELECT COUNT(*) FROM \"Floor\" f WHERE NOT EXISTS (SELECT 1 FROM \"Zone\" z WHERE z.Id = f.ZoneId AND z.HotelId = f.HotelId)").Should().Be(0, "Floor → Zone");
        _rig.Count("SELECT COUNT(*) FROM \"Service\" s WHERE NOT EXISTS (SELECT 1 FROM \"ServiceType\" t WHERE t.Id = s.ServiceTypeId AND t.HotelId = s.HotelId)").Should().Be(0, "Service → ServiceType");
        _rig.Count("SELECT COUNT(*) FROM \"Service\" s WHERE s.UnitId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM \"Unit\" u WHERE u.Id = s.UnitId AND u.HotelId = s.HotelId)").Should().Be(0, "Service → Unit");
        _rig.Count("SELECT COUNT(*) FROM \"Service\" s WHERE s.WarehouseId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM \"Warehouse\" w WHERE w.Id = s.WarehouseId AND w.HotelId = s.HotelId)").Should().Be(0, "Service → Warehouse");
        _rig.Count("SELECT COUNT(*) FROM \"HotelServiceBinding\" b WHERE NOT EXISTS (SELECT 1 FROM \"Service\" s WHERE s.Id = b.ServiceId AND s.HotelId = b.HotelId)").Should().Be(0, "HotelServiceBinding → Service");
        _rig.Count("SELECT COUNT(*) FROM \"Partner\" p WHERE NOT EXISTS (SELECT 1 FROM \"PartnerGroup\" g WHERE g.Id = p.PartnerGroupId AND g.HotelId = p.HotelId)").Should().Be(0, "Partner → PartnerGroup");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationRule\" r WHERE NOT EXISTS (SELECT 1 FROM \"NotificationTemplate\" t WHERE t.Id = r.TemplateId AND t.HotelId = r.HotelId)").Should().Be(0, "NotificationRule → NotificationTemplate");
        _rig.Count("SELECT COUNT(*) FROM \"Service\" WHERE Code = 'MINIBAR' AND WarehouseId = (SELECT Id FROM \"Warehouse\" WHERE Code = 'KHO_MINIBAR')").Should().Be(1, "dịch vụ Minibar xuất từ Kho minibar");

        // kiểm toán: người đang tạo + giờ của K77 trên MỌI dòng (R-02-01-49)
        foreach (var (table, _) in PerHotel.Where(x => x.Table != "TimeSystem"))
        {
            _rig.Count($"SELECT COUNT(*) FROM \"{table}\" WHERE HotelId = {hotel} AND (CreatedUser <> {HotelDefaultsRequest.UserId} OR CreatedDate <> (SELECT CreatedDate FROM \"Hotel\" WHERE Id = {hotel}))").Should().Be(0, $"{table}: CreatedUser / CreatedDate");
            _rig.Count($"SELECT COUNT(*) FROM \"{table}\" WHERE HotelId = {hotel} AND UpdatedUser IS NOT NULL").Should().Be(0, $"{table}: chưa ai sửa");
        }
    }

    [Fact]
    public async Task KhachSanThuHai_DungDongCuaMinh_KhongLanDuLieu_KhachSanDauNguyenVen()
    {
        int first;
        using (var request = _rig.Request())
            first = (await request.CreateHotelAsync("KS01", 21)).Data!.Id;
        var before = PerHotel.Select(x => _rig.Rows(x.Table, first)).ToList();

        int second;
        using (var admin = _rig.Request(departmentId: 21, map: new() { [21] = first }))   // quản trị đang đứng ở khách sạn ĐẦU
        {
            var response = await admin.CreateHotelAsync("KS02", 22);
            response.Status.Should().BeTrue(response.Message + " " + admin.Errors);
            second = response.Data!.Id;
            admin.HotelContext.Violation.Should().BeNull();
        }

        second.Should().NotBe(first);
        foreach (var (table, rows) in PerHotel)
        {
            _rig.Rows(table, second).Should().Be(rows, $"{table} của khách sạn thứ hai");
            _rig.Rows(table).Should().Be(rows * 2, $"{table}: chỉ hai khách sạn, không dòng nào mang khách sạn khác");
        }
        PerHotel.Select(x => _rig.Rows(x.Table, first)).Should().Equal(before, "khách sạn đầu không bị đụng");
        _rig.Count($"SELECT COUNT(*) FROM \"Service\" s JOIN \"HotelServiceBinding\" b ON b.ServiceId = s.Id WHERE s.HotelId <> b.HotelId").Should().Be(0, "gán dịch vụ không chéo khách sạn");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationRule\" r JOIN \"NotificationTemplate\" t ON t.Id = r.TemplateId WHERE t.HotelId <> r.HotelId").Should().Be(0, "quy tắc không trỏ mẫu của khách sạn khác");
    }

    [Fact]
    public async Task LoiGiuaChung_ChuaLuotHai_RollbackToanBo_KhongKhachSanKhongDongMoCoi()
    {
        _rig.Execute("DROP TABLE \"NotificationRule\"");   // lượt 1 (mẫu, danh mục…) đã lưu rồi lượt 2 gãy
        using var request = _rig.Request();

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeFalse("bên nhận lỗi ⇒ K77 không thành công — lỗi KHÔNG bị nuốt");
        AssertNothingWritten(skipTable: "NotificationRule");
    }

    [Fact]
    public async Task LoiOLuotBa_GanDichVuCauHinh_RollbackSach_LuotMotVaHaiDaLuuCungBiHuy()
    {
        _rig.Execute("DROP TABLE \"HotelServiceBinding\"");   // lượt 1 (danh mục, mẫu) và lượt 2 (tầng, dịch vụ, đối tác, quy tắc) đã lưu rồi lượt 3 gãy
        using var request = _rig.Request();

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeFalse("lỗi ở lượt ba KHÔNG bị nuốt");
        AssertNothingWritten(skipTable: "HotelServiceBinding");
    }

    [Fact]
    public async Task LoiSauKhiBenNhanXong_NhatKyLoi_RollbackCaBoChuan()
    {
        using var request = _rig.Request();
        request.Log.Fail = true;   // nhật ký CreateHotel gãy SAU bước phát sự kiện: mọi dòng của hai bên nhận cũng phải biến mất

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeFalse();
        AssertNothingWritten();
        _rig.Rows("TimeSystem").Should().Be(0);
    }

    [Fact]
    public async Task DuLieuTrungMaCuaBoChuan_TuChoiDungCau_RollbackToanBo_DongCuGiuNguyen()
    {
        // dòng mồ côi trùng Id khách sạn sắp cấp (1) và trùng mã «CAI» của bộ chuẩn
        _rig.Execute("INSERT INTO \"Unit\" (HotelId, Code, Name, Status, CreatedDate, CreatedUser) VALUES (1, 'CAI', 'Cai cu', 1, '2020-01-01 00:00:00', 0)");
        using var request = _rig.Request();

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeFalse();
        response.Message.Should().Be(HotelDefaultsHotelCreatedHandler.DefaultsConflictMessage, "bên nhận từ chối bằng EventRejectedException — không rơi vào câu trùng Mã / Tên của K77");
        _rig.Rows("Hotel").Should().Be(0);
        foreach (var (table, _) in PerHotel.Where(x => x.Table != "Unit"))
            _rig.Rows(table).Should().Be(0, $"không còn dòng mồ côi ở {table}");
        _rig.Column("SELECT Name FROM \"Unit\"").Should().Equal("Cai cu");
    }

    [Fact]
    public async Task BenNhan_KhongDungDuocNgoaiGiaoDich_VaKhongChoKhachSanCoSan()
    {
        int existing;
        using (var first = _rig.Request())
            existing = (await first.CreateHotelAsync()).Data!.Id;
        var rowsBefore = PerHotel.Select(x => _rig.Rows(x.Table)).ToList();

        using var request = _rig.Request(departmentId: 21, map: new() { [21] = existing });
        var handler = request.Handlers.Single(h => h is HotelDefaultsHotelCreatedHandler);

        // (1) ngoài giao dịch: đường ghi hẹp đòi MỘT giao dịch đang mở
        var outside = () => handler.HandleAsync(new HotelCreatedEvent(existing, DateTime.Today));
        await outside.Should().ThrowAsync<InvalidOperationException>();

        // (2) trong giao dịch nhưng khách sạn KHÔNG phải khách sạn vừa INSERT trong giao dịch này ⇒ bị chặn (403)
        await using (await request.Db.Database.BeginTransactionAsync())
        {
            var inside = () => handler.HandleAsync(new HotelCreatedEvent(existing, DateTime.Today));
            await inside.Should().ThrowAsync<HotelAccessDeniedException>();
        }

        // (3) khách sạn không tồn tại
        var missing = () => handler.HandleAsync(new HotelCreatedEvent(9999, DateTime.Today));
        await missing.Should().ThrowAsync<InvalidOperationException>();

        PerHotel.Select(x => _rig.Rows(x.Table)).Should().Equal(rowsBefore, "không ghi thêm dòng nào");
    }
}
