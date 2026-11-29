using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using PartnerEntity = App.Modules.PMS.Domain.Partner;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>Ca Nhập / Xuất của đối tác (lessons #11, #15; R-03-02-33/34): lượt Kiểm tra và lượt Nhập cho cùng kết quả trên cùng tệp (kể cả ô SỐ thật), cảnh báo mềm vẫn nhập; «Xuất đã chọn» có tên nhóm; xuất khách sạn khác bị chặn.</summary>
public sealed class PartnerImportExportTests : IDisposable
{
    private readonly PartnerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ImportConsistency_KiemTraVaNhap_CungKetQuaTungDong_CanhBaoVanNhap()
    {
        var seed = await _rig.Request(PartnerServiceRig.Dept1).Service.Create(new CreatePartnerCommand
        {
            PartnerGroupId = 10, Code = "CU01", Name = "Cong ty Cu", TaxCode = "0101234567", Phone = "0901234567", Address = "Ha Noi",
        });
        seed.Status.Should().BeTrue(seed.Message);

        object?[][] file =
        [
            ["M01", "cong ty cu", "dai_ly", 101234567, "0909", "a@b.vn", "HN", 1],   // trùng tên; MST là ô SỐ (mất số 0 ⇒ 9 chữ số) ⇒ cảnh báo, vẫn nhập
            ["M02", "Moi 2", "DAI_LY", null, "0901234567", null, null, null],        // trùng điện thoại + thiếu MST / địa chỉ ⇒ cảnh báo
            ["M03", "Moi 2", "DAI_LY", "0312345678", null, null, "HN", 0],           // trùng tên dòng trên
            ["cu01", "Moi 4", "DAI_LY", null, null, null, null, 1],                  // trùng Mã CSDL ⇒ LỖI
            ["m01", "Moi 5", "DAI_LY", null, null, null, null, 1],                   // trùng Mã dòng trên ⇒ LỖI
            ["M06", "Moi 6", "NGUNG", null, null, null, null, 1],                    // nhóm đã Ngừng ⇒ LỖI
            ["M07", "Moi 7", "DAI_LY", null, null, "sai-email", null, 1],            // email sai ⇒ LỖI
            ["KHACH_LE", "Khach le", "DAI_LY", null, null, null, null, 0],           // mặc định mà Ngừng ⇒ LỖI
            ["KHACH_LE", "Khach le", "DAI_LY", null, null, null, null, 1],           // mặc định hợp lệ, không cảnh báo thiếu MST
        ];

        var checkRequest = _rig.Request(PartnerServiceRig.Dept1);
        using var first = PartnerServiceRig.ImportFile(checkRequest.Import, file);
        var check = await ((PTCore.Application.IImportService)checkRequest.Import).ImportAsync(first, dryRun: true);

        var writeRequest = _rig.Request(PartnerServiceRig.Dept1);
        using var second = PartnerServiceRig.ImportFile(writeRequest.Import, file);
        var write = await ((PTCore.Application.IImportService)writeRequest.Import).ImportAsync(second, dryRun: false);

        var expected = new[] { true, true, true, false, false, false, false, false, true };
        check.Data!.Rows.Select(r => r.Ok).Should().Equal(expected, string.Join(" ; ", check.Data.Rows.Select(r => r.Message)));
        write.Data!.Rows.Select(r => r.Ok).Should().Equal(expected, string.Join(" ; ", write.Data.Rows.Select(r => r.Message)) + writeRequest.Errors);
        Warnings(check.Data).Should().Equal(Warnings(write.Data), "cảnh báo hai lượt giống nhau");
        write.Data.Rows[0].Message.Should().Contain("trùng tên với đối tác đã có").And.Contain("10 hoặc 13 chữ số");
        write.Data.Rows[1].Message.Should().Contain("trùng điện thoại với đối tác đã có").And.Contain("thiếu mã số thuế").And.Contain("thiếu địa chỉ");
        write.Data.Rows[2].Message.Should().Contain($"trùng tên với dòng {write.Data.Rows[1].Row} trong tệp");
        write.Data.Rows[4].Message.Should().Contain("Mã đã tồn tại").And.Contain("trùng dòng");
        check.Data.Rows.Select(r => r.Message).Where((_, i) => !expected[i]).Should().Equal(write.Data.Rows.Select(r => r.Message).Where((_, i) => !expected[i]), "lỗi hai lượt giống nhau");
        write.Data.Rows[8].Message.Should().NotContain(PartnerImportService.WarningPrefix);
        _rig.Rows("SELECT Code, HotelId, IsDefault, Status FROM \"Partner\" WHERE Code <> 'CU01' ORDER BY Code")
            .Should().Equal("KHACH_LE|1|1|1", "M01|1|0|1", "M02|1|0|1", "M03|1|0|0");
    }

    [Fact]
    public async Task XuatDaChon_CoTenNhom_XuatKhachSanKhac_403()
    {
        var request = _rig.Request(PartnerServiceRig.Dept1);
        var created = await request.Service.Create(PartnerServiceRig.NewPartner(10, "P01"));
        created.Status.Should().BeTrue(created.Message + request.Errors);

        // Đường «Xuất đã chọn» của lõi: tải theo Id → ánh xạ thẳng → IExportRowsEnricher.
        var mapped = await request.Response.WithSearchPaged<PartnerEntity, PartnerDTO>(new APIResponse<List<PartnerEntity>> { Status = true, Data = await request.Repository.GetByIdsAsync([created.Data!.Id]) });
        mapped.Data![0].PartnerGroupName.Should().BeNullOrEmpty("ánh xạ thẳng không có tên nhóm");
        await ((PTCore.Application.IExportRowsEnricher<PartnerDTO>)request.Service).EnrichExportRowsAsync(mapped.Data);
        mapped.Data[0].PartnerGroupName.Should().Be("Nhom DAI_LY 1");

        var other = _rig.Request(PartnerServiceRig.Dept1);
        var act = () => other.Service.EnsureExportHotelAsync(2);
        await act.Should().ThrowAsync<HotelAccessDeniedException>("đang xem khách sạn khác thì không xuất (R-03-02-33)");
        other.Hotel.Violation.Should().NotBeNull();
        await _rig.Request(PartnerServiceRig.Dept1).Service.EnsureExportHotelAsync(1);
    }

    private static List<string> Warnings(ImportResultDTO result)
        => result.Rows
            .Select(r => r.Message.IndexOf(PartnerImportService.WarningPrefix, StringComparison.Ordinal) is var at and >= 0 ? r.Message[at..] : string.Empty)
            .ToList();
}
