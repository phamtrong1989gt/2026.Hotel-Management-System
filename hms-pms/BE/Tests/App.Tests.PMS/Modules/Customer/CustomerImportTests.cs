using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Import;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Nhập Excel khách (R-03-03-63): chỉ thêm; trùng số giấy tờ / điện thoại (CSDL hoặc trong tệp, sau chuẩn hoá) = LỖI dòng; lượt Kiểm tra và lượt Nhập cùng kết quả; lời nhắn không chứa dữ liệu cá nhân.</summary>
public sealed class CustomerImportTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ImportConsistency_TrungLaLoi_HaiLuotCungKetQuaTungDong()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Cu", "AB123456", "0901000111"));
        // Khách của khách sạn KHÁC không tính là trùng.
        await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Khach Hai", "CD999999", "0905000555"));

        // Cột: Họ tên · Giới tính · Quốc tịch · Loại giấy tờ · Số giấy tờ · Điện thoại · Email · Địa chỉ · Ngày sinh · Hạng khách · Ghi chú
        object?[][] file =
        [
            ["Moi 1", "Nam", "VN", "Hộ chiếu", "cd 999-999", "0905000555", null, null, "20/11/1990", "VIP", null],   // 0 hợp lệ
            ["Moi 2", "Nữ", "Việt Nam", "Hộ chiếu", "ab-123 456", null, null, null, null, null, null],               // 1 trùng giấy tờ CSDL
            ["Moi 3", "Nữ", "VN", null, null, "+84 901.000.111", null, null, null, null, null],                      // 2 trùng điện thoại CSDL
            ["Moi 4", "Nam", "US", "Hộ chiếu", "CD999999", null, null, null, null, null, null],                      // 3 trùng giấy tờ dòng 0 (dù khác quốc tịch)
            ["Moi 5", "Nam", "VN", null, null, "84905000555", null, null, null, null, null],                          // 4 trùng điện thoại dòng 0
            ["Moi 6", "Nam", "VN", null, null, 905111222d, null, null, null, null, null],                             // 5 điện thoại là ô SỐ
            ["Moi 7", "Nam", "XX", null, null, null, null, null, null, null, null],                                   // 6 quốc tịch đã ngừng
            ["Moi 8", "Nam", "VN", null, "ZZ000001", null, null, null, null, null, null],                             // 7 thiếu loại giấy tờ
            ["Moi 9", "Nam", "VN", null, null, null, "sai-email", null, null, null, null],                            // 8 email sai
            ["Moi 10", "Nam", "VN", null, null, null, null, null, "01/01/1899", null, null],                          // 9 ngày sinh ngoài miền
            ["Moi 11", "Nam", "VN", null, null, null, null, null, null, "CU", null],                                  // 10 hạng đã ngừng
            ["Moi 12", "Nam", "VN", "Hộ chiếu", "ZZ000001", "0906000666", null, null, null, null, null],             // 11 hợp lệ (dòng 7 lỗi không «giữ chỗ»)
            ["Moi 13", "Khác", "VN", null, null, null, null, null, null, null, "ghi chu"],                            // 12 hợp lệ
        ];

        var checkRequest = _rig.Request(CustomerServiceRig.Dept1);
        using var first = CustomerServiceRig.ImportFile(checkRequest.Import, file);
        var check = await ((IImportService)checkRequest.Import).ImportAsync(first, dryRun: true);
        _rig.Rows("SELECT COUNT(*) FROM \"Customer\"").Should().Equal(["2"], "lượt Kiểm tra không ghi");

        var writeRequest = _rig.Request(CustomerServiceRig.Dept1);
        using var second = CustomerServiceRig.ImportFile(writeRequest.Import, file);
        var write = await ((IImportService)writeRequest.Import).ImportAsync(second, dryRun: false);

        var expected = new[] { true, false, false, false, false, false, false, false, false, false, false, true, true };
        check.Data!.Rows.Select(r => r.Ok).Should().Equal(expected, string.Join(" ; ", check.Data.Rows.Select(r => r.Message)));
        write.Data!.Rows.Select(r => r.Ok).Should().Equal(expected, string.Join(" ; ", write.Data.Rows.Select(r => r.Message)) + writeRequest.Errors);
        check.Data.Rows.Select(r => r.Message).Where((_, i) => !expected[i]).Should().Equal(write.Data.Rows.Select(r => r.Message).Where((_, i) => !expected[i]), "lỗi hai lượt giống nhau");

        var messages = write.Data.Rows.Select(r => r.Message).ToList();
        messages[1].Should().Be(CustomerImportService.ExistingDuplicateMessage);
        messages[2].Should().Be(CustomerImportService.ExistingDuplicateMessage);
        messages[3].Should().Be($"Trùng số giấy tờ với dòng {write.Data.Rows[0].Row} trong tệp");
        messages[4].Should().Be($"Trùng điện thoại với dòng {write.Data.Rows[0].Row} trong tệp");
        messages[5].Should().Contain(CustomerImportService.NumericCellMessage);
        messages[7].Should().Be(CustomerRules.IdTypeRequiredMessage);
        messages[8].Should().Be(CustomerRules.EmailInvalidMessage);
        messages[9].Should().Be(CustomerRules.BirthdayInvalidMessage);
        messages.Should().NotContain(m => m.Contains("AB123456") || m.Contains("901.000") || m.Contains("905000555") || m.Contains("sai-email"));

        _rig.Rows("SELECT FullName, HotelId, IdentificationCard, Phone FROM \"Customer\" WHERE FullName LIKE 'Moi%' ORDER BY Id")
            .Should().Equal("Moi 1|1|CD999999|0905000555", "Moi 12|1|ZZ000001|0906000666", "Moi 13|1||");
        _rig.Rows("SELECT COUNT(*) FROM \"CustomerChannelConsent\" WHERE IsAllowed = 1").Should().Equal(["0"], "nhập không ghi đồng ý");
    }
}
