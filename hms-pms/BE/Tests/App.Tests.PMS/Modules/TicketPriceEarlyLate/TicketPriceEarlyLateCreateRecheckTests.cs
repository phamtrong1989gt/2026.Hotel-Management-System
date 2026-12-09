using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.TicketPriceForHour;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>
/// A-145 (Lô 9): lệnh Thêm tiêu đề phụ phí đến sớm / về muộn đọc lại Loại phòng / Nhóm nguồn khách TRONG giao dịch Serializable cùng INSERT (không có khoá ngoại ⇒ xoá chen giữa không được để tiêu đề mồ côi);
/// bế tắc 1205 ⇒ ConcurrentWrite, không ghi; tham chiếu hỏng vẫn từ chối đúng ô, không ghi.
/// </summary>
public sealed class TicketPriceEarlyLateCreateRecheckTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Them_DocLaiLoaiPhongVaNhom_TrongGiaoDichSerializable()
    {
        var probe = new TicketPriceReferenceReadProbe();
        var isolation = new TicketPriceEarlyLateIsolationRecorder();
        var request = _rig.Request(interceptors: [probe, isolation]);

        var response = await request.Service.Create(new CreateTicketPriceEALCheckInCommand { Name = "A", RoomTypeId = Rig.Deluxe, PartnerGroupId = Rig.Walkin });

        response.Status.Should().BeTrue(request.Errors);
        probe.Reads.Should().Contain(x => x.Sql.Contains("INSERT INTO \"TicketPriceEALCheckIn\"", StringComparison.Ordinal), "mốc cắt: câu INSERT đi qua reader");
        isolation.Last.Should().Be(IsolationLevel.Serializable);
        probe.Touching("RoomType", "TicketPriceEALCheckIn").Should().NotBeEmpty().And.OnlyContain(x => x.InTransaction, "kiểm loại phòng phải nằm trong giao dịch ghi (A-145)");
        probe.Touching("PartnerGroup", "TicketPriceEALCheckIn").Should().NotBeEmpty().And.OnlyContain(x => x.InTransaction, "kiểm nhóm đối tác phải nằm trong giao dịch ghi (A-145)");
    }

    [Fact]
    public async Task Them_ThamChieuHong_TuChoiDungO_KhongGhi()
    {
        var request = _rig.Request();

        var badRoomType = await request.Service.Create(new CreateTicketPriceEALCheckInCommand { Name = "A", RoomTypeId = 9999, PartnerGroupId = Rig.Walkin });
        var badGroup = await _rig.Request().Service.Create(new CreateTicketPriceEALCheckInCommand { Name = "B", RoomTypeId = Rig.Deluxe, PartnerGroupId = 9999 });

        (badRoomType.Status, badRoomType.Message).Should().Be((false, TicketPriceEALRules.MsgRoomTypeInvalid));
        (badGroup.Status, badGroup.Message).Should().Be((false, TicketPriceEALRules.MsgPartnerGroupInvalid));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    [Fact]
    public async Task Them_Deadlock_ConcurrentWrite_KhongGhi()
    {
        var deadlock = new TicketPriceDeadlockInterceptor { When = t => t.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Added) };
        var request = _rig.Request(interceptors: deadlock);

        var response = await request.Service.Create(new CreateTicketPriceEALCheckInCommand { Name = "A", RoomTypeId = Rig.Deluxe, PartnerGroupId = Rig.Walkin });

        deadlock.Fired.Should().BeTrue();
        response.Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
    }
}
