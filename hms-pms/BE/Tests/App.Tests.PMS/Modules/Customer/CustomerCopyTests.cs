using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// F-03-08 sao chép hồ sơ khách từ khách sạn khác (K69) — test HÀNH VI (A-121 mục 6): đúng mười cột, hạng khách ánh xạ theo Code, KHÔNG Note / CareStaffId / đồng ý của nguồn,
/// năm kết quả Xem trước, Cảnh báo trùng chỉ ghi khi «Vẫn tạo», kiểm nguồn / đích cả lệnh (IDOR), không ghi vào nguồn, RequestId, nhật ký không số giấy tờ.
/// </summary>
public sealed class CustomerCopyTests
{
    private static CopyCustomersCommand Command(params int[] ids) => new() { SourceHotelId = 2, CustomerIds = [.. ids], RequestId = "copy-1" };

    [Fact]
    public async Task Copy_DungMuoiCot_HangKhachTheoCode_DongYMacDinh_KhongGhiNguon()
    {
        using var rig = new CustomerServiceRig();
        var source = await CustomerAnonymizeTests.SeedFullAsync(rig, CustomerServiceRig.Dept2);   // hạng VIP của khách sạn 2, có Note + CareStaff
        rig.Rows($"UPDATE \"CustomerChannelConsent\" SET IsAllowed = 1, ConsentSource = 'HOP_THOAI' WHERE CustomerId = {source}");
        var sourceBefore = rig.Rows($"SELECT * FROM \"Customer\" WHERE Id = {source}");
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var result = await h.Copy.Copy(Command(source));

        result.Status.Should().BeTrue(result.Message);
        var row = result.Data!.Rows.Single();
        row.Result.Should().Be(ECustomerCopyResult.Copied);
        row.FullName.Should().Be("Nguyễn Văn Bí Mật", "bảng kết quả hiện họ tên nguyên văn (R-03-08-11)");
        var copy = row.TargetCustomerId!.Value;
        rig.Rows($"SELECT HotelId, FullName, Sex, NationalityId, IdentificationCard, IdentificationType, Phone, Email, Address, GuestClassId, IFNULL(Note, '-'), IFNULL(CareStaffId, '-'), IsAnonymized, IdDocRevision, IFNULL(MergedIntoId, '-'), IFNULL(UpdatedUser, '-') FROM \"Customer\" WHERE Id = {copy}")
            .Should().Equal($"1|Nguyễn Văn Bí Mật|{(int)ESex.Male}|{CustomerServiceRig.Vietnam}|079123456789|{(int)EIdentificationType.CitizenId}|0912345678|bimat@example.com|12 Đường Riêng Tư|{CustomerServiceRig.Vip}|-|-|0|0|-|-");
        rig.Rows($"SELECT HotelId, IsAllowed, IFNULL(ConsentSource, '-') FROM \"CustomerChannelConsent\" WHERE CustomerId = {copy}").Should().Equal("1|0|-", "1|0|-");
        rig.Rows($"SELECT * FROM \"Customer\" WHERE Id = {source}").Should().Equal(sourceBefore, "KHÔNG ghi gì vào khách sạn nguồn (R-03-08-5)");
        var log = string.Join("\n", rig.ActivityLog().Where(x => x.Contains("CopyCustomer", StringComparison.Ordinal)));
        log.Should().Contain($"khách #{source}").And.Contain($"khách #{copy}").And.NotContain("079123456789", "dòng sao chép KHÔNG ghi số giấy tờ (R-03-08-23)");
        rig.Rows("SELECT ResultJson FROM \"CommandRequest\"").Should().HaveCount(2, "kết quả cả lệnh + kết quả dòng (A-129 mục 6)").And.OnlyContain(x => !x.Contains("079123456789") && !x.Contains("Bí Mật"));
    }

    [Fact]
    public async Task Copy_HangKhongCoOdich_DeTrong()
    {
        using var rig = new CustomerServiceRig();
        var command = CustomerServiceRig.NewCustomer("Khách KS2", "KS2000001");
        command.GuestClassId = CustomerServiceRig.OnlyHotel2;
        var source = await rig.CreateAsync(CustomerServiceRig.Dept2, command);

        var result = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.Copy(Command(source));

        rig.Rows($"SELECT IFNULL(GuestClassId, '-') FROM \"Customer\" WHERE Id = {result.Data!.Rows.Single().TargetCustomerId}").Should().Equal("-");
    }

    [Fact]
    public async Task PreviewCopy_NamKetQua_TheoThuTu()
    {
        using var rig = new CustomerServiceRig();
        var merged = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Gộp", "M0000001"));
        var keeper = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Giữ", "M0000002"));
        rig.MarkMerged(merged, keeper);
        var anonymized = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Ẩn", "A0000001"));
        rig.MarkAnonymized(anonymized);
        var exists = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Có rồi", "E0000001"));
        await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Có rồi ở đích", "E0000001"));
        var dup = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Trùng điện thoại", "D0000001", "0988000111"));
        await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Người khác", "X0000009", "0988000111"));
        var valid = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Mới", "V0000001"));

        var preview = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.PreviewCopy(Command(merged, anonymized, exists, dup, valid));

        preview.Status.Should().BeTrue(preview.Message);
        preview.Data!.Rows.Select(x => (x.SourceCustomerId, x.Outcome)).Should().Equal(
            (merged, ECustomerCopyOutcome.SourceMerged), (anonymized, ECustomerCopyOutcome.SourceAnonymized), (exists, ECustomerCopyOutcome.AlreadyExists),
            (dup, ECustomerCopyOutcome.DuplicateWarning), (valid, ECustomerCopyOutcome.Valid));
        preview.Data.Rows.Single(x => x.SourceCustomerId == exists).ExistingCustomerId.Should().NotBeNull();
        preview.Data.Rows.Single(x => x.SourceCustomerId == dup).Duplicates.Should().ContainSingle(x => x.MatchType == ECustomerDuplicateType.Phone);
        rig.Rows("SELECT COUNT(*) FROM \"Customer\" WHERE HotelId = 1").Should().Equal(["2"], "Xem trước không ghi gì");
    }

    [Fact]
    public async Task Copy_CanhBaoTrung_ChiGhiKhiVanTao_DongKhongSaoDuoc_KhongBaoGioGhi()
    {
        using var rig = new CustomerServiceRig();
        var dup = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Trùng", "D1000001", "0977000222"));
        await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khác", "X1000001", "0977000222"));
        var anonymized = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Ẩn", "A1000001"));
        rig.MarkAnonymized(anonymized);

        var skip = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.Copy(Command(dup, anonymized));
        skip.Data!.Rows.Select(x => (x.Result, x.Code)).Should().Equal((ECustomerCopyResult.Skipped, CustomerCopyRules.CodeDuplicateWarning), (ECustomerCopyResult.Skipped, CustomerCopyRules.CodeSourceAnonymized));

        var force = Command(dup, anonymized);
        force.RequestId = "copy-2";
        force.ForceCreateIds = [dup, anonymized];
        var forced = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.Copy(force);
        forced.Data!.Rows.Select(x => x.Result).Should().Equal(ECustomerCopyResult.Copied, ECustomerCopyResult.Skipped);
        rig.Rows("SELECT COUNT(*) FROM \"Customer\" WHERE HotelId = 1").Should().Equal("2");
    }

    [Fact]
    public async Task Copy_NguonTrungDich_MaKhachKhongThuocNguon_DichKhac_TuChoiCaLenh()
    {
        using var rig = new CustomerServiceRig();
        var own = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Của tôi", "O0000001"));
        var source = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Nguồn", "S0000001"));
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var same = Command(own);
        same.SourceHotelId = 1;
        (await h.Copy.Copy(same)).Field.Should().Be(nameof(CopyCustomersCommand.SourceHotelId));
        var mixed = await h.Copy.Copy(Command(source, own));
        mixed.Status.Should().BeFalse();
        mixed.Field.Should().Be(nameof(CopyCustomersCommand.CustomerIds), "mã khách không thuộc nguồn ⇒ từ chối CẢ lệnh (R-03-08-4)");
        (await h.Copy.PreviewCopy(new CopyCustomersCommand { SourceHotelId = 2 })).Field.Should().Be(nameof(CopyCustomersCommand.CustomerIds));
        rig.Rows("SELECT COUNT(*) FROM \"Customer\" WHERE HotelId = 1").Should().Equal("1");

        var cross = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        var wrong = Command(source);
        wrong.HotelId = 2;
        (await cross.Copy.Copy(wrong)).Status.Should().BeFalse();
        cross.Request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đích khác khách sạn của vai trò ⇒ 403");
    }

    [Fact]
    public async Task Copy_VuotCf11_TuChoi()
    {
        using var rig = new CustomerServiceRig();
        rig.Rows("UPDATE Hotel SET BatchChunkSize = 1 WHERE Id = 1");
        var a = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("A", "L0000001"));
        var b = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("B", "L0000002"));

        var result = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.PreviewCopy(Command(a, b));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(CustomerCopyRules.LimitMessage(1));
    }

    [Fact]
    public async Task Copy_GuiLaiCungRequestId_TraBangCu_KhongSaoLanHai()
    {
        using var rig = new CustomerServiceRig();
        var source = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Một lần", "R0000001"));
        (await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.Copy(Command(source))).Status.Should().BeTrue();

        var replay = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.Copy(Command(source));

        replay.Data!.IsDuplicate.Should().BeTrue();
        replay.Data.Rows.Single().FullName.Should().Be("Một lần", "phát lại dựng lại họ tên từ nguồn");
        rig.Rows("SELECT COUNT(*) FROM \"Customer\" WHERE HotelId = 1").Should().Equal("1");
    }
}
