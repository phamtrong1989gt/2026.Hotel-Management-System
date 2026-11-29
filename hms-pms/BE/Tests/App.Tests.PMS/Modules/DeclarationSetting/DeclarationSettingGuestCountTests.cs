namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>Ba số «khách theo loại» và quốc tịch nội tệ (R-07-05-12, 16, 17): loại trừ hồ sơ không còn hiệu lực / đã dọn / thiếu khách / khách sạn khác; mỗi khách một lần.</summary>
public sealed class DeclarationSettingGuestCountTests : IDisposable
{
    private readonly DeclarationSettingRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ChuaCoHoSo_BaSoBang0_CoQuocTichNoiTe()
    {
        var result = await _rig.Request().Service.GetGuestKindCountsAsync();

        result.Status.Should().BeTrue();
        result.Data.Should().BeEquivalentTo(new { VietnamCount = 0, ForeignCount = 0, UnknownCount = 0, DomesticNationalityCode = "VN", DomesticNationalityName = "Việt Nam" });
    }

    [Fact]
    public async Task DemTheoLoai_DungQuyTacLoaiTru_MoiKhachMotLan()
    {
        _rig.SeedDeclaration(1, 1, customerId: 1, nationalityId: 1);                    // VN, hai hồ sơ ⇒ một lần
        _rig.SeedDeclaration(1, 2, customerId: 1, nationalityId: 1);
        _rig.SeedDeclaration(1, 3, customerId: 2, nationalityId: 2);                    // nước ngoài
        _rig.SeedDeclaration(1, 4, customerId: 3, nationalityId: null);                 // không có quốc tịch ⇒ chưa xác định
        _rig.SeedDeclaration(1, 5, customerId: 4, nationalityId: 99);                   // không tra được ⇒ chưa xác định
        _rig.SeedDeclaration(1, 6, customerId: 5, nationalityId: 3);                    // quốc tịch ngừng dùng vẫn tra được ⇒ nước ngoài
        _rig.SeedDeclaration(1, 7, customerId: 6, nationalityId: 2, obsolete: true);    // không còn dùng ⇒ loại
        _rig.SeedDeclaration(1, 8, customerId: 7, nationalityId: 2, cleared: true);     // đã dọn ⇒ loại
        _rig.SeedDeclaration(1, 9, customerId: null, nationalityId: 2);                 // dòng thiếu khách ⇒ loại
        _rig.SeedDeclaration(2, 10, customerId: 8, nationalityId: 2);                   // khách sạn khác ⇒ loại
        _rig.SeedDeclaration(1, 11, customerId: 9, nationalityId: 1);                   // hồ sơ mới nhất còn hiệu lực quyết định loại
        _rig.SeedDeclaration(1, 12, customerId: 9, nationalityId: 2);
        _rig.SeedDeclaration(1, 13, customerId: 10, nationalityId: 1);                  // hồ sơ mới hơn nhưng không còn dùng ⇒ giữ VN
        _rig.SeedDeclaration(1, 14, customerId: 10, nationalityId: 2, obsolete: true);

        var result = await _rig.Request(DeclarationSettingRig.Dept1).Service.GetGuestKindCountsAsync();

        result.Status.Should().BeTrue();
        result.Data.VietnamCount.Should().Be(2, "khách 1 và 10");
        result.Data.ForeignCount.Should().Be(3, "khách 2, 5 và 9");
        result.Data.UnknownCount.Should().Be(2, "khách 3 và 4");

        var other = await _rig.Request(DeclarationSettingRig.Dept2).Service.GetGuestKindCountsAsync();
        other.Data.Should().BeEquivalentTo(new { VietnamCount = 0, ForeignCount = 1, UnknownCount = 0 }, o => o.ExcludingMissingMembers());
    }

    [Fact]
    public async Task KhongCoQuocTichNoiTe_MaTrong_KhachCoQuocTichLaNuocNgoai()
    {
        _rig.Nationalities[0].IsMainCurrency = false;
        _rig.SeedDeclaration(1, 1, customerId: 1, nationalityId: 1);

        var result = await _rig.Request().Service.GetGuestKindCountsAsync();

        result.Data.Should().BeEquivalentTo(new { VietnamCount = 0, ForeignCount = 1, UnknownCount = 0, DomesticNationalityCode = (string?)null, DomesticNationalityName = (string?)null });
    }
}
