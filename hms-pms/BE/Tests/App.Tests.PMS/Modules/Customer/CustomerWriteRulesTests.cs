using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Vài luật ghi / đọc có hậu quả không đảo được hoặc chạy bằng câu truy vấn tự dựng: chặn trùng, tìm nhanh theo điện thoại chuẩn hoá, mốc đồng thời, đếm tham chiếu khi xoá, đồng ý nhận thông báo, CMD-04 và phạm vi cột VW-09 / VW-18.
/// </summary>
public sealed class CustomerWriteRulesTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task TrungGiayToVaQuocTich_ChanCaKhiXacNhan_TrungKhac_CanhBaoRoiChoTao()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Goc", "AB123456", "+84 901.000-111"));

        var same = CustomerServiceRig.NewCustomer("Trung", "ab 123-456");
        same.ConfirmWarnings = true;
        var blocked = await _rig.Request(CustomerServiceRig.Dept1).Service.CreateCustomer(same);
        (blocked.Status, blocked.Message).Should().Be((false, CustomerRules.DuplicateIdAndNationalityMessage));

        var phone = CustomerServiceRig.NewCustomer("Trung so", phone: "0901000111");
        var warned = await _rig.Request(CustomerServiceRig.Dept1).Service.CreateCustomer(phone);
        (warned.Status, warned.Field).Should().Be((false, "ConfirmWarnings"));
        _rig.Rows("SELECT COUNT(*) FROM \"Customer\"").Should().Equal("1");

        var found = await _rig.Request(CustomerServiceRig.Dept1).Service.FindDuplicates(new FindCustomerDuplicatesCommand { IdentificationCard = "AB123456", NationalityId = CustomerServiceRig.Usa, Phone = "84901000111" });
        found.Data!.Should().ContainSingle().Which.Should().Match<CustomerDuplicateDTO>(x => x.MatchType == ECustomerDuplicateType.IdOtherNationality && !x.IsBlocking);

        phone.ConfirmWarnings = true;
        (await _rig.Request(CustomerServiceRig.Dept1).Service.CreateCustomer(phone)).Status.Should().BeTrue();
    }

    [Theory]
    [InlineData("0901000111", "Plus,Plain")]
    [InlineData("+84 901", "Plus,Plain")]
    [InlineData("901.000", "Plus,Plain,Bare")]
    [InlineData("bimat@", "Plain")]
    [InlineData("b123", "Plus")]
    [InlineData("b12", "")]
    [InlineData("khach plus", "Plus")]
    [InlineData("...", "")]
    public async Task TimNhanh_HoTen_Email_DienThoaiChuanHoa_SoGiayTo(string keyword, string expected)
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Plus", "B123456", "+84 (901) 000-111"));
        var plain = CustomerServiceRig.NewCustomer("Khach Plain", phone: "0901.000.111");
        plain.Email = "bimat@vidu.vn";
        plain.ConfirmWarnings = true;
        await _rig.CreateAsync(CustomerServiceRig.Dept1, plain);
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Bare", phone: "1901000"));

        var request = _rig.Request(CustomerServiceRig.Dept1);
        var result = await request.Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1, Keyword = keyword });

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.Select(x => x.FullName.Replace("Khach ", string.Empty)).Should().BeEquivalentTo(expected.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [Theory]
    [InlineData("name", "khach pla", "Plain")]
    [InlineData("name", "0901000111", "")]
    [InlineData("name", "bimat@", "")]
    [InlineData("phone", "+84 901", "Plus,Plain")]
    [InlineData("phone", "khach", "")]
    [InlineData("email", "BIMAT@", "Plain")]
    [InlineData("email", "0901", "")]
    [InlineData("card", "b123", "Plus")]
    [InlineData("card", "b12", "")]
    [InlineData("card", "...", "")]
    [InlineData("card", "khach", "")]
    public async Task OLocTungCot_ChiKhopDungCotCuaMinh(string column, string keyword, string expected)
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Plus", "B123456", "+84 (901) 000-111"));
        var plain = CustomerServiceRig.NewCustomer("Khach Plain", phone: "0901.000.111");
        plain.Email = "bimat@vidu.vn";
        plain.ConfirmWarnings = true;
        await _rig.CreateAsync(CustomerServiceRig.Dept1, plain);

        var command = new CustomerSearchPagedCommand
        {
            PageIndex = 1,
            NameKeyword = column == "name" ? keyword : null,
            PhoneKeyword = column == "phone" ? keyword : null,
            EmailKeyword = column == "email" ? keyword : null,
            CardKeyword = column == "card" ? keyword : null,
        };
        var request = _rig.Request(CustomerServiceRig.Dept1);
        var result = await request.Service.SearchPagedAsync(command);

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.Select(x => x.FullName.Replace("Khach ", string.Empty)).Should().BeEquivalentTo(expected.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task OLocNhieuCot_GhepVoiNhauBangVa()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", phone: "0901000111"));
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Nguoi Hai", phone: "0902000222"));

        var result = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1, NameKeyword = "khach", PhoneKeyword = "0902" });

        result.Data.Should().BeEmpty("tên khớp người này, điện thoại khớp người kia ⇒ không ai khớp cả hai");
    }

    [Fact]
    public async Task Count_ChipHangKhach_TongVaTungHangDangDung_BoQuaHangDangChon_CungBoLocVoiLuoi()
    {
        var vip = CustomerServiceRig.NewCustomer("Khach Vip", phone: "0901000111");
        vip.GuestClassId = CustomerServiceRig.Vip;
        await _rig.CreateAsync(CustomerServiceRig.Dept1, vip);
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Thuong", phone: "0902000222"));
        await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Khach Khach San Hai"));

        async Task<List<(int? Status, int Count)>> Count(CustomerCountCommand command, int department = CustomerServiceRig.Dept1)
        {
            var request = _rig.Request(department);
            var result = await request.Service.Count(command);
            result.Status.Should().BeTrue(result.Message + request.Errors);
            return result.Data!.Select(x => (x.Status, x.Count)).ToList();
        }

        (await Count(new CustomerCountCommand())).Should().Equal([(null, 2), (CustomerServiceRig.Vip, 1)], "hạng đã Ngừng không có chip; khách sạn khác không tính");
        (await Count(new CustomerCountCommand { GuestClassId = CustomerServiceRig.Vip })).Should().Equal([(null, 2), (CustomerServiceRig.Vip, 1)], "chiều của chip bị bỏ qua");
        (await Count(new CustomerCountCommand { PhoneKeyword = "0902" })).Should().Equal([(null, 1), (CustomerServiceRig.Vip, 0)]);
        (await Count(new CustomerCountCommand { HotelId = 1 }, CustomerServiceRig.Dept2)).Should().Equal([(null, 2), (CustomerServiceRig.Vip, 1)], "đọc chéo đếm đúng khách sạn đang xem");
    }

    [Fact]
    public async Task BoLocNangCao_NhanTruongHoTenDienThoai_ApDungVaoLuoi()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", phone: "0901000111"));
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Nguoi Hai"));

        var request = _rig.Request(CustomerServiceRig.Dept1);
        var result = await request.Service.SearchPagedAsync(new CustomerSearchPagedCommand
        {
            PageIndex = 1,
            FilterMeta = true,
            Filter = """{"op":"and","items":[{"field":"phone","operator":"empty"}]}""",
        });

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.Select(x => x.FullName).Should().Equal("Nguoi Hai");
        SearchFilterBuilder.FieldsOf<App.Modules.PMS.Domain.Customer, CustomerSearchPagedCommand>().Select(x => x.Name).Should().Contain(
            ["fullName", "identificationCard", "phone", "email", "address", "note", "birthday", "createdDate", "updatedDate", "nationalityId", "sex", "careStaffId"])
            .And.NotContain(["identificationType", "isAnonymized", "hotelId", "mergedIntoId"]);
    }

    [Fact]
    public async Task BoLocCot_QuocTichNhieu_HangKhach_GioiTinh_DongY_ThuTuIdGiamDan_CaKhiDocCheo()
    {
        var first = CustomerServiceRig.NewCustomer("A");
        first.GuestClassId = CustomerServiceRig.Vip;
        first.AllowNotification = true;
        await _rig.CreateAsync(CustomerServiceRig.Dept1, first);
        var second = CustomerServiceRig.NewCustomer("B", nationalityId: CustomerServiceRig.Usa);
        second.Sex = ESex.Female;
        second.CareStaffId = CustomerServiceRig.ActorId;
        await _rig.CreateAsync(CustomerServiceRig.Dept1, second);
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("C"));

        async Task<List<string>> Names(CustomerSearchPagedCommand command, int department = CustomerServiceRig.Dept1)
        {
            command.PageIndex = 1;
            var request = _rig.Request(department);
            var result = await request.Service.SearchPagedAsync(command);
            result.Status.Should().BeTrue(result.Message + request.Errors);
            return result.Data!.Select(x => x.FullName).ToList();
        }

        (await Names(new CustomerSearchPagedCommand())).Should().Equal("C", "B", "A");
        (await Names(new CustomerSearchPagedCommand { HotelId = 1 }, CustomerServiceRig.Dept2)).Should().Equal(["C", "B", "A"], "đọc chéo cùng thứ tự mặc định");
        (await Names(new CustomerSearchPagedCommand { NationalityId = [CustomerServiceRig.Usa] })).Should().Equal("B");
        (await Names(new CustomerSearchPagedCommand { NationalityId = [CustomerServiceRig.Usa, CustomerServiceRig.Vietnam] })).Should().HaveCount(3);
        (await Names(new CustomerSearchPagedCommand { GuestClassId = CustomerServiceRig.Vip })).Should().Equal("A");
        (await Names(new CustomerSearchPagedCommand { Sex = ESex.Female })).Should().Equal("B");
        (await Names(new CustomerSearchPagedCommand { CareStaffId = CustomerServiceRig.ActorId })).Should().Equal("B");
        (await Names(new CustomerSearchPagedCommand { ConsentSms = true })).Should().Equal("A");
        (await Names(new CustomerSearchPagedCommand { ConsentEmail = false })).Should().Equal("C", "B");

        var row = (await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1, Sex = ESex.Female })).Data!.Single();
        (row.NationalityName, row.CareStaffName, row.ConsentEmail).Should().Be(("Hoa Kỳ", "Lễ tân 1", false));
    }

    [Fact]
    public async Task Sua_MocCu_ErrState_Va_Xoa_ConThamChieu_BiChan()
    {
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Goc"));
        var edit = new EditCustomerCommand { Id = id, FullName = "Lan mot", Sex = ESex.Male, NationalityId = CustomerServiceRig.Vietnam, ExpectedUpdatedDate = _rig.Stamp(id) };
        var first = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(edit);
        first.Status.Should().BeTrue(first.Message);

        edit.FullName = "Lan hai voi moc cu";
        var stale = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(edit);
        (stale.Status, stale.Message).Should().Be((false, CustomerRules.StateChangedMessage));
        edit.ExpectedUpdatedDate = first.Data!.UpdatedDate;
        var second = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(edit);
        second.Status.Should().BeTrue(second.Message);
        _rig.Rows($"SELECT FullName, IdDocRevision FROM \"Customer\" WHERE Id = {id}").Should().Equal("Lan hai voi moc cu|2");

        _rig.SeedRoomGuest(1, id);
        var inUse = await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(id);
        (inUse.Status, inUse.Message).Should().Be((false, CustomerRules.InUseMessage(1)));
        _rig.Rows("SELECT COUNT(*) FROM \"Customer\"").Should().Equal("1");
        _rig.Rows("SELECT COUNT(*) FROM \"CustomerChannelConsent\"").Should().Equal("2");
    }

    [Fact]
    public async Task DongY_FormTick_HopThoai_VaCmd09_GuiLai_KhachAnDanh()
    {
        var command = CustomerServiceRig.NewCustomer("Dong Y");
        command.AllowNotification = true;
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, command);
        _rig.Rows("SELECT Channel, IsAllowed, ConsentSource FROM \"CustomerChannelConsent\" ORDER BY Channel").Should().Equal("0|1|FORM_KHACH", "1|1|FORM_KHACH");

        var save = await _rig.Request(CustomerServiceRig.Dept1).Service.SaveConsents(new SaveCustomerConsentsCommand
        {
            CustomerId = id, Channels = [new() { Channel = ENotificationChannel.Email, IsAllowed = false }, new() { Channel = ENotificationChannel.Sms, IsAllowed = true }],
        });
        save.Status.Should().BeTrue(save.Message);
        _rig.Rows("SELECT Channel, IsAllowed, ConsentSource FROM \"CustomerChannelConsent\" ORDER BY Channel").Should().Equal("0|0|", "1|1|FORM_KHACH");

        var grant = new GrantCustomerConsentCommand { HotelId = 1, CustomerId = id, Channel = ENotificationChannel.Email, IsAllowed = true, ConsentSource = EConsentSource.CheckIn, RequestId = "grant-1" };
        var once = await _rig.Request(CustomerServiceRig.Dept1).Commands.GrantConsentAsync(grant);
        var twice = await _rig.Request(CustomerServiceRig.Dept1).Commands.GrantConsentAsync(grant);
        (once.Status, once.Data!.IsDuplicate, twice.Status, twice.Data!.IsDuplicate).Should().Be((true, false, true, true));
        _rig.Rows("SELECT Channel, IsAllowed, ConsentSource FROM \"CustomerChannelConsent\" ORDER BY Channel").Should().Equal("0|1|CHECK_IN", "1|1|FORM_KHACH");

        _rig.MarkAnonymized(id);
        grant.RequestId = "grant-2";
        var refused = await _rig.Request(CustomerServiceRig.Dept1).Commands.GrantConsentAsync(grant);
        (refused.Status, refused.Data!.ResultCode).Should().Be((false, CommandRequestGuard.CodeErrState));
        (await _rig.Request(CustomerServiceRig.Dept1).Service.GetConsents(id)).Data!.Channels.Should().BeEmpty();
    }

    [Fact]
    public async Task Cmd04_CheckKhongGhi_ApplyGuiLaiTraKetQuaCu_ExistingVaDuplicate()
    {
        var command = new FindOrCreateCustomerCommand
        {
            HotelId = 1, RequestId = "cmd-1", FullName = "Qua Lenh", Sex = ESex.Female, NationalityId = CustomerServiceRig.Vietnam, IdentificationCard = "AA111111", IdentificationType = EIdentificationType.Passport,
        };
        var check = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(command);
        (check.Data!.Outcome, check.Data.CustomerId).Should().Be((ECustomerCommandOutcome.Created, (int?)null));
        _rig.Rows("SELECT (SELECT COUNT(*) FROM \"Customer\"), (SELECT COUNT(*) FROM \"CommandRequest\")").Should().Equal("0|0");

        command.Mode = ECustomerCommandMode.Apply;
        var created = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(command);
        var replay = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(command);
        replay.Data!.IsDuplicate.Should().BeTrue();
        replay.Data.CustomerId.Should().Be(created.Data!.CustomerId);

        command.RequestId = "cmd-2";
        command.FullName = "Ten Khac";
        command.ForceCreate = true;
        var existing = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(command);
        (existing.Data!.Outcome, existing.Data.CustomerId, existing.Data.NameMismatch).Should().Be((ECustomerCommandOutcome.Existing, created.Data.CustomerId, true));

        command.RequestId = "cmd-3";
        command.ForceCreate = false;
        command.NationalityId = CustomerServiceRig.Usa;
        var held = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(command);
        held.Data!.Outcome.Should().Be(ECustomerCommandOutcome.Duplicate);
        held.Data.CandidateIds.Should().Equal(created.Data.CustomerId!.Value);
        _rig.Rows("SELECT COUNT(*) FROM \"Customer\"").Should().Equal("1");
    }

    [Fact]
    public async Task Vw09_CotNgoaiPhamVi_TuChoiCaLenh_Vw18_ChiHaiModule()
    {
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Doc Qua Hop Dong", "AA111111"));
        var foreign = await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Hai", "BB222222"));
        var directory = _rig.Request(CustomerServiceRig.Dept1).Directory;
        CustomerDirectoryQuery Query(ECustomerReader reader, params string[] columns) => new() { HotelId = 1, Reader = reader, Columns = [.. columns] };

        (await directory.SearchAsync(Query(ECustomerReader.Mod06, "FullName", "Note"), "Doc")).Status.Should().BeFalse("Note không công bố");
        (await directory.SearchAsync(Query(ECustomerReader.Mod14, "IdentificationCard"), "Doc")).Status.Should().BeFalse();
        (await directory.SearchAsync(Query(ECustomerReader.Mod15, "Phone"), "Doc")).Status.Should().BeFalse();
        (await directory.SearchAsync(Query(ECustomerReader.Mod08, "FullName"), "Doc")).Status.Should().BeFalse();
        (await directory.SearchAsync(Query(ECustomerReader.Mod06), "Doc")).Status.Should().BeFalse("thiếu danh sách cột");

        var rows = await directory.GetByIdsAsync(Query(ECustomerReader.Mod14, "FullName", "Consents"), [id, foreign, 999]);
        rows.Data!.Should().ContainSingle().Which.Columns.Keys.Should().BeEquivalentTo("FullName", "Consents", "IsAnonymized");

        (await directory.GetIdentityNumbersAsync(1, ECustomerReader.Mod06, [id])).Status.Should().BeFalse();
        var numbers = await directory.GetIdentityNumbersAsync(1, ECustomerReader.Mod07, [id, id, foreign]);
        numbers.Data!.Select(x => (x.CustomerId, x.IdentificationCard, x.Message)).Should().Equal((id, "AA111111", (string?)null), (foreign, (string?)null, "Dữ liệu không tồn tại"));
    }
}
