using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.Zone;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>
/// (A-145, review toàn bộ danh mục — PartnerService.cs:143 / :234) Thêm / Sửa đối tác ĐỌC LẠI nhóm nguồn khách TRONG giao dịch ghi SERIALIZABLE:
/// nhóm bị Ngừng / xoá chen giữa lúc kiểm và lúc ghi ⇒ cùng câu lỗi nhóm dưới ô <c>PartnerGroupId</c>, KHÔNG tạo / sửa đối tác, KHÔNG ghi nhật ký (không khoá ngoại — A-60).
/// Sửa GIỮ nguyên nhóm đang gắn thì không đòi nhóm Sử dụng (R-03-02-3). Bế tắc 1205 ở Thêm ⇒ CONCURRENT_WRITE, không ghi.
/// Người khác ghi chen = <see cref="PartnerServiceRig.InsideNextTransaction"/> (chạy ở đầu giao dịch kế tiếp, cùng kết nối SQLite).
/// </summary>
public sealed class PartnerGroupRereadInWriteTests : IDisposable
{
    private readonly PartnerServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private DateTime? StampOf(int id) => EditStampReader.Of<App.Modules.PMS.Domain.Partner>(_rig.Request(PartnerServiceRig.Dept1).Db, id);

    private List<string> LogsOf(int id) => _rig.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");

    private async Task<int> CreateAsync(string code, int groupId = 10)
    {
        var request = _rig.Request(PartnerServiceRig.Dept1);
        var response = await request.Service.Create(PartnerServiceRig.NewPartner(groupId, code));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data!.Id;
    }

    private static EditPartnerCommand Edit(int id, string code, string name, DateTime? stamp, int groupId) => new()
    {
        Id = id, PartnerGroupId = groupId, Code = code, Name = name, Status = true, ConfirmWarnings = true, ExpectedUpdatedDate = stamp,
    };

    /// <summary>Thêm: nhóm bị Ngừng (hoặc bị xoá) SAU bước kiểm nhóm, TRƯỚC khi ghi ⇒ từ chối dưới ô nhóm, không có dòng Partner / nhật ký; giao dịch ghi ở mức SERIALIZABLE.</summary>
    [Theory]
    [InlineData("UPDATE \"PartnerGroup\" SET Status = 0 WHERE Id = 10")]
    [InlineData("DELETE FROM \"PartnerGroup\" WHERE Id = 10")]
    public async Task Them_NhomBiNgungHoacXoaChenTruocKhiGhi_TuChoi_KhongTaoDoiTac(string raceSql)
    {
        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(raceSql);

        var response = await _rig.Request(PartnerServiceRig.Dept1).Service.Create(PartnerServiceRig.NewPartner(10, "P01"));

        (response.Status, response.Field, response.Message).Should().Be((false, nameof(CreatePartnerCommand.PartnerGroupId), PartnerRules.GroupInvalidMessage));
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "nhóm được đọc lại trong giao dịch ghi SERIALIZABLE (A-145)");
        _rig.Rows("SELECT COUNT(*) FROM \"Partner\" WHERE Code = 'P01'").Should().Equal("0");
        _rig.Rows("SELECT COUNT(*) FROM \"Log\"").Should().Equal(["0"], "từ chối thì không ghi nhật ký");
    }

    /// <summary>Thêm không bị chen ⇒ ghi bình thường trong giao dịch SERIALIZABLE; bế tắc 1205 ⇒ «ghi cùng lúc», không ghi.</summary>
    [Fact]
    public async Task Them_KhongChen_Ghi_Serializable_BeTac_ConcurrentWrite()
    {
        _rig.Isolations.Clear();
        var id = await CreateAsync("P01");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);
        _rig.Rows($"SELECT PartnerGroupId FROM \"Partner\" WHERE Id = {id}").Should().Equal("10");

        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var deadlock = await _rig.Request(PartnerServiceRig.Dept1).Service.Create(PartnerServiceRig.NewPartner(10, "P02"));
        (deadlock.Status, deadlock.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Rows("SELECT COUNT(*) FROM \"Partner\" WHERE Code = 'P02'").Should().Equal("0");
    }

    /// <summary>Sửa ĐỔI sang nhóm mới; nhóm mới bị Ngừng chen trước khi ghi ⇒ từ chối dưới ô nhóm, đối tác giữ nhóm cũ + tên cũ, mốc không đổi, không thêm dòng nhật ký.</summary>
    [Fact]
    public async Task Sua_DoiNhom_NhomMoiBiNgungChen_TuChoi_KhongGhi()
    {
        _rig.Execute("INSERT INTO \"PartnerGroup\" (Id, HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser) VALUES (12, 1, 'OTA', 'Nhom OTA 1', 1, 0, '2026-01-01 00:00:00', 0)");
        var id = await CreateAsync("P01");
        var stamp = StampOf(id);
        var logsBefore = LogsOf(id);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw("UPDATE \"PartnerGroup\" SET Status = 0 WHERE Id = 12");
        var response = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten moi", stamp, groupId: 12));

        (response.Status, response.Field, response.Message).Should().Be((false, nameof(EditPartnerCommand.PartnerGroupId), PartnerRules.GroupInvalidMessage));
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);
        _rig.Rows($"SELECT PartnerGroupId, Name FROM \"Partner\" WHERE Id = {id}").Should().Equal("10|Doi tac P01");
        StampOf(id).Should().Be(stamp, "từ chối thì mốc khoá lạc quan không đổi");
        LogsOf(id).Should().Equal(logsBefore, "từ chối thì không thêm dòng nhật ký");
    }

    /// <summary>Sửa GIỮ nguyên nhóm đang gắn: nhóm bị Ngừng chen ⇒ VẪN lưu (R-03-02-3 chỉ đòi Sử dụng khi đổi nhóm); nhóm bị xoá chen ⇒ từ chối (không để đối tác trỏ nhóm mồ côi).</summary>
    [Fact]
    public async Task Sua_GiuNhom_NhomBiNgungVanLuu_NhomBiXoaTuChoi()
    {
        var id = await CreateAsync("P01");

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw("UPDATE \"PartnerGroup\" SET Status = 0 WHERE Id = 10");
        var kept = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten 2", StampOf(id), groupId: 10));
        kept.Status.Should().BeTrue(kept.Message);
        LogsOf(id).Should().Contain(line => line.Contains("Ten 2"), "đổi tên ghi đúng một dòng «cũ → mới»");

        var stamp = StampOf(id);
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw("DELETE FROM \"PartnerGroup\" WHERE Id = 10");
        var gone = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten 3", stamp, groupId: 10));
        (gone.Status, gone.Field).Should().Be((false, nameof(EditPartnerCommand.PartnerGroupId)));
        _rig.Rows($"SELECT Name FROM \"Partner\" WHERE Id = {id}").Should().Equal("Ten 2");
    }
}
