using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Danh mục mã <see cref="HotelStandardCatalog"/> phải HỢP LỆ theo chính bộ kiểm của máy chủ (mẫu: <c>NotificationTemplateRules</c>; quy tắc: <c>NotificationRuleRules</c>; mã / tên: quy tắc mã của MOD-01…) và tự nhất quán: mọi tham chiếu theo mã / tên
/// tìm được dòng đích TRONG chính bộ chuẩn (nếu không, bên nhận ném lỗi lập trình lúc tạo khách sạn), không trùng Mã / Tên (chỉ mục duy nhất theo khách sạn), không nạp trùng với phần <c>HotelService</c> đã nạp (A-95).
/// </summary>
public sealed class HotelStandardCatalogRulesTests
{
    private static readonly Regex CodePattern = new(@"^[A-Za-z0-9_-]{1,50}$", RegexOptions.CultureInvariant);

    private static string? Bad(string code, string name)
        => !CodePattern.IsMatch(code) ? $"mã «{code}» sai quy tắc mã (chữ không dấu / số / _ / -, ≤ 50)"
         : name.Length is 0 or > 200 || name != name.Trim() ? $"tên «{name}» rỗng / quá 200 / còn khoảng trắng đầu cuối"
         : null;

    private static IEnumerable<(string Group, string Code, string Name)> AllCodeNames()
    {
        foreach (var x in HotelStandardCatalog.GuestClasses) yield return ("GuestClass", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.Units) yield return ("Unit", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.BookingSources) yield return ("BookingStatus", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.AdvancedNotes) yield return ("AdvancedNote", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.ComplaintCategories) yield return ("ComplaintCategory", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.PaymentMethods) yield return ("Payment", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.ExtraWarehouses) yield return ("Warehouse", x.Code, x.Name);
        yield return ("Zone", HotelStandardCatalog.HotelZone.Code, HotelStandardCatalog.HotelZone.Name);
        foreach (var n in Enumerable.Range(1, HotelStandardCatalog.FloorCount)) yield return ("Floor", HotelStandardCatalog.FloorCode(n), HotelStandardCatalog.FloorName(n));
        foreach (var x in HotelStandardCatalog.RoomTypes) yield return ("RoomType", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.ServiceTypes) yield return ("ServiceType", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.Services) yield return ("Service", x.Code, x.Name);
        foreach (var x in HotelStandardCatalog.PartnerGroups) yield return ("PartnerGroup", x.Code, x.Name);
        yield return ("Partner", HotelStandardCatalog.DefaultPartner.Code, HotelStandardCatalog.DefaultPartner.Name);
        foreach (var x in HotelStandardCatalog.NotificationTemplates) yield return ("NotificationTemplate", x.Code, x.Name);
    }

    [Fact]
    public void MaVaTen_DungQuyTac_KhongTrungMaHoacTenTrongMotBang()
    {
        var all = AllCodeNames().ToList();

        all.Select(x => (x.Group, Problem: Bad(x.Code, x.Name))).Where(x => x.Problem != null).Should().BeEmpty();
        foreach (var group in all.GroupBy(x => x.Group))
        {
            group.Select(x => x.Code.ToUpperInvariant()).Should().OnlyHaveUniqueItems($"UX_(HotelId, Code) của {group.Key}");
            if (group.Key != "NotificationTemplate")   // mẫu chỉ duy nhất theo (HotelId, Code): «Chào mừng Check-in» có cả bản Email lẫn SMS
                group.Select(x => x.Name.ToUpperInvariant()).Should().OnlyHaveUniqueItems($"UX_(HotelId, Name) của {group.Key}");
        }
        HotelStandardCatalog.Shifts.Select(x => x.Name).Should().OnlyHaveUniqueItems("UX_(HotelId, Name) của ShiftDefinition");
        HotelStandardCatalog.RoomTypes.Select(x => x.Order).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void KhongNapTrungPhanHotelServiceDaNap_KhoChinhVaMucThueGoc()
    {
        HotelStandardCatalog.ExtraWarehouses.Select(x => x.Code).Should().NotContain(App.Modules.PMS.Domain.Warehouse.MainWarehouseCode);
        HotelStandardCatalog.ExtraWarehouses.Select(x => x.Name).Should().NotContain(App.Modules.PMS.Domain.Warehouse.MainWarehouseName);
        HotelStandardCatalog.ExtraTaxPercentages.Should().BeEquivalentTo([0m, 5m]);
        HotelStandardCatalog.ExtraTaxPercentages.Intersect(HotelDefaults.TaxPercentages).Should().BeEmpty("HotelService đã nạp VAT 8 và 10");
        HotelStandardCatalog.ExtraTaxPercentages.Concat(HotelDefaults.TaxPercentages).Order().Should().Equal(HotelDefaults.AllowedTaxRates.Order(), "đủ bốn mức VAT hợp lệ (D92) — không thừa, không thiếu");
        HotelStandardCatalog.Units.Select(x => x.Name).Should().Contain(["Đêm", "Giờ", "Lần", "Người", "Phần", "Kg", "Chuyến", "Cái"], "đơn vị nền mà script A-106 đòi (52801)");
    }

    [Fact]
    public void ThamChieuTheoMaHoacTen_TroDungDongTrongChinhBoChuan()
    {
        var types = HotelStandardCatalog.ServiceTypes.ToDictionary(x => x.Code);
        var unitNames = HotelStandardCatalog.Units.Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var warehouses = HotelStandardCatalog.ExtraWarehouses.Select(x => x.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var services = HotelStandardCatalog.Services.ToDictionary(x => x.Code);

        HotelStandardCatalog.Services.Should().OnlyContain(x => types.ContainsKey(x.TypeCode), "Service.TypeCode → ServiceType");
        HotelStandardCatalog.Services.Where(x => x.UnitName != null).Should().OnlyContain(x => unitNames.Contains(x.UnitName!), "Service.UnitName → Unit");
        HotelStandardCatalog.Services.Where(x => x.WarehouseCode != null).Should().OnlyContain(x => warehouses.Contains(x.WarehouseCode!), "Service.WarehouseCode → kho BỔ SUNG");
        HotelStandardCatalog.Bindings.Should().OnlyContain(x => services.ContainsKey(x.ServiceCode), "Binding → Service");
        HotelStandardCatalog.Bindings.Select(x => x.BindingCode).Should().OnlyHaveUniqueItems().And.BeEquivalentTo("ROOM_DAY", "ROOM_HOUR", "EAL_IN", "EAL_OUT", "CANCEL_FEE", "COMPENSATION");
        HotelStandardCatalog.Bindings.Select(x => x.ServiceCode).Should().OnlyHaveUniqueItems("một dịch vụ chỉ gán một mã (script: NOT EXISTS theo ServiceId)");
        HotelStandardCatalog.PartnerGroups.Select(x => x.Code).Should().Contain(HotelStandardCatalog.DefaultPartnerGroupCode);
    }

    [Fact]
    public void DichVuVaLoaiDichVu_ThoaRangBuocBang()
    {
        // ServiceType: PaymentKind chỉ có ở loại Thanh toán; Thanh toán không bắt buộc phòng; ít nhất đủ bốn dấu thanh toán.
        HotelStandardCatalog.ServiceTypes.Where(x => x.Nature == EServiceTypeNature.Revenue).Should().OnlyContain(x => x.PaymentKind == null);
        HotelStandardCatalog.ServiceTypes.Where(x => x.Nature == EServiceTypeNature.Payment).Should().OnlyContain(x => x.PaymentKind != null && !x.RequireRoom);
        HotelStandardCatalog.ServiceTypes.Where(x => x.PaymentKind != null).Select(x => x.PaymentKind!.Value).Should().BeEquivalentTo(Enum.GetValues<EServiceTypePaymentKind>());

        // Service: thuế suất hợp lệ; CANCEL_FEE + COMPENSATION cần IsNET; dịch vụ thanh toán có IsCash / RequirePaymentRef hợp lệ; Minibar xuất kho.
        var byCode = HotelStandardCatalog.Services.ToDictionary(x => x.Code);
        HotelStandardCatalog.Services.Select(x => x.TaxRate).Should().OnlyContain(r => HotelDefaults.AllowedTaxRates.Contains(r));
        foreach (var binding in HotelStandardCatalog.Bindings.Where(b => b.BindingCode is "CANCEL_FEE" or "COMPENSATION"))
            byCode[binding.ServiceCode].IsNet.Should().BeTrue($"{binding.BindingCode} cần dịch vụ IsNET");
        var paymentTypes = HotelStandardCatalog.ServiceTypes.Where(x => x.Nature == EServiceTypeNature.Payment).Select(x => x.Code).ToHashSet();
        HotelStandardCatalog.Services.Where(x => paymentTypes.Contains(x.TypeCode)).Should().OnlyContain(x => x.UnitName == null && x.TaxRate == 0 && x.ServiceCharge == 0 && !x.IsNet && !(x.IsCash && x.RequirePaymentRef));
        HotelStandardCatalog.Services.Where(x => x.IsCash).Select(x => x.Code).Should().Equal("TT_TIEN_MAT", "DC_TIEN_MAT", "HT_TIEN_MAT");
        HotelStandardCatalog.Services.Single(x => x.Code == "MINIBAR").WarehouseCode.Should().Be("KHO_MINIBAR");
        HotelStandardCatalog.Services.Where(x => x.WarehouseCode != null).Should().ContainSingle();

        // 8 điều kiện bắt buộc của F-02-14 mà bộ chuẩn đáp ứng (ROOM cố ý không nạp): khu Hotel, loại phòng, thanh toán tiền mặt / đặt cọc / hoàn tiền, gán ROOM_DAY.
        var types = HotelStandardCatalog.ServiceTypes.ToDictionary(x => x.Code);
        bool Has(EServiceTypePaymentKind kind, bool cash = false) => HotelStandardCatalog.Services.Any(s => types[s.TypeCode].PaymentKind == kind && (!cash || s.IsCash));
        Has(EServiceTypePaymentKind.Payment, cash: true).Should().BeTrue("PAY_CASH");
        Has(EServiceTypePaymentKind.Deposit).Should().BeTrue("PAY_DEPOSIT");
        Has(EServiceTypePaymentKind.Refund).Should().BeTrue("PAY_REFUND");
        HotelStandardCatalog.Bindings.Should().Contain(b => b.BindingCode == "ROOM_DAY");
        HotelStandardCatalog.RoomTypes.Should().NotBeEmpty();
    }

    [Fact]
    public void MauThongBao_MoiMauQuaBoKiemCuaMayChu_VaKhongThieuOptOut()
    {
        HotelStandardCatalog.NotificationTemplates.Should().HaveCount(17);
        HotelStandardCatalog.NotificationTemplates.GroupBy(x => x.Channel).ToDictionary(g => g.Key, g => g.Count()).Should().BeEquivalentTo(new Dictionary<ENotificationChannel, int>
        {
            [ENotificationChannel.Email] = 7, [ENotificationChannel.Sms] = 4, [ENotificationChannel.Internal] = 6,
        });
        foreach (var row in HotelStandardCatalog.NotificationTemplates)
        {
            var trigger = NotificationTriggerCodes.FromCode(row.TriggerCode);
            var error = NotificationTemplateRules.CheckCode(row.Code) ?? NotificationTemplateRules.CheckName(row.Name) ?? NotificationTemplateRules.CheckContent(trigger, row.Channel, row.Subject, row.Body);
            error.Should().BeNull($"{row.Code}: {error?.Message}");
            NotificationTemplateRules.IsMissingOptOut(trigger, row.Body).Should().BeFalse($"{row.Code} thiếu OptOutText");
        }
        HotelStandardCatalog.NotificationTemplates.Where(x => x.Channel == ENotificationChannel.Sms).Should().OnlyContain(x => x.Subject == null);
    }

    [Fact]
    public void QuyTacThongBao_MoiQuyTacQuaBoKiem_TroDungMauCungLoaiVaKenh_QuyTacHoatDongKhongTroMauTat()
    {
        HotelStandardCatalog.NotificationRules.Should().HaveCount(17);
        var templates = HotelStandardCatalog.NotificationTemplates.ToDictionary(x => x.Code);   // Code mẫu duy nhất (UX)
        foreach (var rule in HotelStandardCatalog.NotificationRules)
        {
            var trigger = NotificationRuleRules.TriggerOf(rule.TriggerCode);
            trigger.Should().NotBeNull($"{rule.TriggerCode}: loại lạ");
            var sendAt = rule.SendAtTime is { } t ? t.ToString("HH:mm", CultureInfo.InvariantCulture) : null;
            var error = NotificationRuleRules.CheckChannel(trigger!.Value, rule.Channel)
                        ?? NotificationRuleRules.CheckLeadOffset(trigger.Value, rule.LeadOffset)
                        ?? NotificationRuleRules.CheckSendAt(trigger.Value, sendAt, out _);
            error.Should().BeNull($"{rule.TriggerCode}/{rule.Channel}: {error?.Message}");

            templates.Should().ContainKey(rule.TemplateCode);
            var template = templates[rule.TemplateCode];
            template.TriggerCode.Should().Be(rule.TriggerCode, "mẫu cùng loại");
            template.Channel.Should().Be(rule.Channel, "mẫu cùng kênh");
        }
        HotelStandardCatalog.NotificationRules.Select(x => (x.TriggerCode, x.Channel)).Should().OnlyHaveUniqueItems("UX_(HotelId, TriggerCode, Channel)");
        HotelStandardCatalog.NotificationRules.Select(x => x.TemplateCode).Should().OnlyHaveUniqueItems().And.BeEquivalentTo(HotelStandardCatalog.NotificationTemplates.Select(x => x.Code));
    }
}
