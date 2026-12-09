using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.RoomConnection;

/// <summary>
/// Review danh mục đợt 2 — Lô 5: các nhánh chen của Phòng thông nhau — Thêm ĐỌC LẠI hai phòng + trùng TRONG giao dịch SERIALIZABLE (decisions #13), bế tắc 1205 ⇒ ConcurrentWrite;
/// khoá chính ghép (RoomId nhỏ trước) trùng khi hai request đua nhau ⇒ DUPLICATE; Gỡ gặp 0 dòng ⇒ «Dữ liệu không tồn tại»; phòng CHỦ Ngừng sử dụng bị chặn (R-02-07-5, A-141 (6), decisions #7). Mỗi ca ghi rõ ĐỘT BIẾN nào làm nó đỏ. Giàn thử <see cref="RoomServiceRig"/> (chỉ dùng, không sửa).
/// </summary>
public sealed class RoomConnectionRaceTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private (int Low, int High) SeedTwoRooms()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        return (_rig.SeedRoom(1, zone, floor, type, "101"), _rig.SeedRoom(1, zone, floor, type, "102"));
    }

    private long Logs(string prefix) => _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '{prefix}%'");

    private static void Deadlock(ProbeOperationalContext _) => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();

    /// <summary>
    /// Hàm làm gì: dựng dịch vụ Phòng thông nhau trên DbContext / khách sạn của MỘT yêu cầu của giàn, với repository bảng nối có móc chạy <paramref name="beforeAdd"/> ngay TRƯỚC lần thêm
    /// (sau lần đọc lại trong giao dịch) — giàn Room không có móc này và test không sửa giàn. Trả về: dịch vụ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="request">Yêu cầu của giàn (DbContext + ngữ cảnh khách sạn).</param>
    /// <param name="beforeAdd">Việc chen vào trước INSERT.</param>
    /// <returns>Dịch vụ có móc.</returns>
    private static RoomConnectionService HookedService(RoomRequest request, Action<ProbeOperationalContext> beforeAdd)
    {
        var db = request.Db;
        var cache = new MemoryCache(new MemoryCacheOptions());
        var user = new FakeCurrentUserService(RoomServiceRig.Dept1) { UserId = RoomServiceRig.ActorId };
        return new RoomConnectionService(
            NullLogger<RoomConnectionService>.Instance,
            new HookedConnectionRepository(db, cache, () => beforeAdd(db)),
            new RoomRepository(db, cache, request.Hotel), new ZoneRepository(db, cache, request.Hotel), new FloorRepository(db, cache, request.Hotel), new RoomTypeRepository(db, cache, request.Hotel),
            new LogService(new LogRepository(db, cache), user),
            new TransactionExecutor(db));
    }

    /// <summary>Repository bảng nối có móc: chạy <c>before</c> trước mỗi lần thêm (ghi chen cùng cặp).</summary>
    private sealed class HookedConnectionRepository(ProbeOperationalContext db, IMemoryCache cache, Action before) : RoomConnectionRepository(db, cache)
    {
        /// <inheritdoc />
        public override Task AddAsync(App.Modules.PMS.Domain.RoomConnection entity, CancellationToken cancellationToken = default)
        {
            before();
            return base.AddAsync(entity, cancellationToken);
        }
    }

    /// <summary>
    /// Hai request đua nhau: cặp được ghi CHEN sau lần đọc lại, ngay trước INSERT ⇒ khoá chính ghép chặn ⇒ DUPLICATE dưới ô phòng thông nhau, nhật ký rollback. Gọi từ phòng LỚN hơn (thứ tự ngược)
    /// (đột biến: bỏ nhánh <c>IsUniqueViolation</c> ⇒ lỗi hệ thống ⇒ đỏ; bỏ sắp nhỏ-trước ⇒ ghi (lớn, nhỏ) không đụng khoá ⇒ thành công ⇒ đỏ).
    /// </summary>
    [Fact]
    public async Task Them_KhoaChinhTrungKhiDuaNhau_ThuTuNguoc_DUPLICATE_KhongNhatKy()
    {
        var (low, high) = SeedTwoRooms();
        var service = HookedService(_rig.Request(RoomServiceRig.Dept1), db => db.Database.ExecuteSqlRaw($"INSERT INTO \"RoomConnection\" (RoomId, ConnectedRoomId) VALUES ({low}, {high})"));

        var result = await service.Create(new CreateRoomConnectionCommand { RoomId = high, ConnectedRoomId = low });

        (result.Status, result.Message, result.Field).Should().Be((false, "Hai phòng này đã thông nhau", "ConnectedRoomId"));
        Logs("Thêm phòng thông nhau:").Should().Be(0, "dòng nhật ký cùng giao dịch bị rollback");
    }

    /// <summary>Thêm xin SERIALIZABLE (đột biến: bỏ tham số mức cô lập ⇒ RepeatableRead ⇒ đỏ).</summary>
    [Fact]
    public async Task Them_GiaoDichSerializable()
    {
        var (low, high) = SeedTwoRooms();
        _rig.Isolations.Clear();
        (await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = low, ConnectedRoomId = high })).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "đọc lại hai phòng + trùng và ghi trong MỘT giao dịch SERIALIZABLE");
    }

    /// <summary>
    /// Phòng bị xoá / bị Ngừng sử dụng, cặp bị thêm CHEN sau bước kiểm trước ⇒ lần đọc lại TRONG giao dịch chặn, không ghi dòng nối mồ côi, không nhật ký
    /// (đột biến: bỏ lần đọc lại ⇒ ghi được / lỗi khoá chính khác câu ⇒ đỏ).
    /// </summary>
    [Theory]
    [InlineData("deleteOther", "Phòng không tồn tại", "ConnectedRoomId")]
    [InlineData("deleteHost", "Phòng không tồn tại", "RoomId")]
    [InlineData("stopOther", "Chỉ chọn được phòng đang sử dụng", "ConnectedRoomId")]
    [InlineData("stopHost", "Chỉ chọn được phòng đang sử dụng", "RoomId")]
    public async Task Them_ThayDoiChenSauKiemTruoc_DocLaiTrongGiaoDichChan_KhongGhi(string race, string message, string field)
    {
        var (low, high) = SeedTwoRooms();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(race switch
        {
            "deleteOther" => $"DELETE FROM \"Room\" WHERE Id = {high}",
            "deleteHost" => $"DELETE FROM \"Room\" WHERE Id = {low}",
            "stopOther" => $"UPDATE \"Room\" SET Status = 0 WHERE Id = {high}",
            _ => $"UPDATE \"Room\" SET Status = 0 WHERE Id = {low}",
        });

        var result = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = low, ConnectedRoomId = high });

        (result.Status, result.Message, result.Field).Should().Be((false, message, field));
        _rig.Count("SELECT COUNT(*) FROM \"RoomConnection\"").Should().Be(0, "không để lại dòng nối mồ côi");
        Logs("Thêm phòng thông nhau:").Should().Be(0);
    }

    /// <summary>Cặp được thêm chen sau bước kiểm trước ⇒ lần kiểm trùng TRONG giao dịch trả DUPLICATE (không chạm khoá chính).</summary>
    [Fact]
    public async Task Them_CapDuocThemChenTruocKhiDocLai_DUPLICATE()
    {
        var (low, high) = SeedTwoRooms();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"RoomConnection\" (RoomId, ConnectedRoomId) VALUES ({low}, {high})");

        var result = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = high, ConnectedRoomId = low });

        (result.Status, result.Message, result.Field).Should().Be((false, "Hai phòng này đã thông nhau", "ConnectedRoomId"));
        Logs("Thêm phòng thông nhau:").Should().Be(0);
    }

    /// <summary>Bế tắc 1205 trong giao dịch Thêm ⇒ ConcurrentWrite «thử lại», không ghi (đột biến: bỏ nhánh bế tắc ⇒ lỗi hệ thống ⇒ đỏ).</summary>
    [Fact]
    public async Task Them_BeTac_ConcurrentWrite_KhongGhi()
    {
        var (low, high) = SeedTwoRooms();
        _rig.InsideNextTransaction = Deadlock;

        var result = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = low, ConnectedRoomId = high });

        (result.Status, result.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Count("SELECT COUNT(*) FROM \"RoomConnection\"").Should().Be(0);
        Logs("Thêm phòng thông nhau:").Should().Be(0);
    }

    /// <summary>Gỡ: cặp bị người khác gỡ SAU khi đã nạp ⇒ DELETE ảnh hưởng 0 dòng ⇒ «Dữ liệu không tồn tại», không nhật ký (đột biến: bỏ nhánh <c>DbUpdateConcurrencyException</c> ⇒ lỗi hệ thống ⇒ đỏ).</summary>
    [Fact]
    public async Task Go_CapBiGoChen_0Dong_NotFound_KhongNhatKy()
    {
        var (low, high) = SeedTwoRooms();
        (await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = low, ConnectedRoomId = high })).Status.Should().BeTrue();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"DELETE FROM \"RoomConnection\" WHERE RoomId = {low} AND ConnectedRoomId = {high}");

        var result = await _rig.Request(RoomServiceRig.Dept1).Connection.Delete(high, low);

        (result.Status, result.Message).Should().Be((false, ResponseMessages.NotFound));
        Logs("Gỡ phòng thông nhau:").Should().Be(0);
    }

    /// <summary>Phòng CHỦ (đang mở hộp) Ngừng sử dụng ⇒ «Chỉ chọn được phòng đang sử dụng» dưới ô RoomId, không ghi (đột biến: bỏ kiểm <c>current.Status</c> ⇒ ghi được ⇒ đỏ).</summary>
    [Fact]
    public async Task Them_PhongChuNgung_BiChan_LoiOPhongChu_KhongGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var host = _rig.SeedRoom(1, zone, floor, type, "101", active: false);
        var other = _rig.SeedRoom(1, zone, floor, type, "102");

        var result = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = host, ConnectedRoomId = other });

        (result.Status, result.Message, result.Field).Should().Be((false, "Chỉ chọn được phòng đang sử dụng", "RoomId"));
        _rig.Count("SELECT COUNT(*) FROM \"RoomConnection\"").Should().Be(0);
        Logs("Thêm phòng thông nhau:").Should().Be(0);
    }
}
