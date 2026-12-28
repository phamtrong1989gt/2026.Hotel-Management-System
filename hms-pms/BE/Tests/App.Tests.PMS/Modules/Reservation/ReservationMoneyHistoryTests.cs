using System.Globalization;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using PTCore.Modules.AuditLog.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Mục «Tiền» của tab Lịch sử hộp chi tiết đơn (decisions #157): dựng thao tác từ nhật ký Folio đã có, hiện đúng Folio / trang / phòng LÚC làm thao tác, lọc phòng, tải thêm, quyền.
/// </summary>
public sealed class ReservationMoneyHistoryTests : IDisposable
{
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static Log Line(int id, string target, int objectId, string action) => new()
    {
        Id = id, Object = target, ObjectId = objectId.ToString(CultureInfo.InvariantCulture), Action = action, CreatedDate = D.AddHours(8).AddMinutes(id), SystemUserId = ReservationRig.ActorId,
    };

    private static FolioLedgerRow Row(int id, int? folio, int? use, decimal total, byte nature = 0, byte? kind = null, int page = 1, string name = "Ăn sáng")
        => new(id, folio, use, page, nature, kind, name, null, 1, total, 0, 0, total, D, D, ReservationRig.ActorId, null, 0, 0);

    private static List<ReservationMoneyOperation> Build(IEnumerable<Log> lines, params FolioLedgerRow[] rows) => ReservationMoneyHistory.Build(lines, rows.ToDictionary(x => x.Id), new PmsRoomLabels(new Dictionary<int, string> { [12] = "101", [13] = "102" }));

    [Fact]
    public void GhiRoiChuyen_MucCuGiuFolioLucDo_MucChuyenGhiTuDenDi()
    {
        // Giao dịch 3 ghi ở Folio 12 trang 1, sau đó chuyển sang Folio 13 trang 2 (vị trí hiện tại).
        var operations = Build(
            [
                Line(1, "Transaction", 3, "PostService"), Line(2, "Transaction", 3, "Folio: 12, trang 1"), Line(3, "Transaction", 3, "Total: 1,000,000"),
                Line(4, "Folio", 5, "MoveTransaction"),
                Line(5, "Transaction", 3, "Page: 1 → 2 · ghi chú: 'gộp bill'"), Line(6, "Transaction", 3, "FolioReservationRoomId: 12 → 13 · ghi chú: 'gộp bill'"),
                Line(7, "Folio", 5, "ReceiptPrint: đơn 5, Folio 13, trang 2"),
            ],
            Row(3, 13, 12, 1_000_000, page: 2));

        operations.Select(x => x.Title).Should().Equal("Chuyển giao dịch", "Ghi dịch vụ");
        operations[0].Detail.Should().Be("Ăn sáng · 1.000.000 · Folio phòng 101, trang 1 → Folio phòng 102, trang 2");
        operations[0].Reason.Should().Be("gộp bill");
        operations[0].Id.Should().Be(4);
        operations[1].Detail.Should().Be("Ăn sáng · 1.000.000 · Folio phòng 101, trang 1");
        operations[1].ReservationRoomId.Should().Be(12);
    }

    [Fact]
    public void DongViTriCuVaMoi_CungGiaoDich_DocDuocCaHai()
    {
        var operations = Build(
            [
                Line(1, "Transaction", 3, "PostService"), Line(2, "Transaction", 3, "Folio: 12, trang 1"),
                Line(3, "Folio", 5, "MoveTransaction"), Line(4, "Transaction", 3, "Page: 1 → 2"), Line(5, "Transaction", 3, "FolioReservationRoomId: 12 → 13"),
                Line(6, "Folio", 5, "MoveTransaction"),
                Line(7, "Transaction", 3, $"Trang: 2 → 1 · ghi chú: 'xem [page=9]' {PmsText.PlaceMark("page", 2)}"),
                Line(8, "Transaction", 3, $"Folio: phòng 102 → phòng 101 {PmsText.PlaceMark("folio", 13)}"),
            ],
            Row(3, 12, 12, 1_000_000));

        operations.Select(x => x.Detail).Should().Equal(
            "Ăn sáng · 1.000.000 · Folio phòng 102, trang 2 → Folio phòng 101, trang 1",
            "Ăn sáng · 1.000.000 · Folio phòng 101, trang 1 → Folio phòng 102, trang 2",
            "Ăn sáng · 1.000.000 · Folio phòng 101, trang 1");
    }

    [Fact]
    public void HuyVaThuTien_SoDuong_SoQuyChung_LyDo()
    {
        var operations = Build(
            [
                Line(1, "Transaction", 8, "PostPayment"), Line(2, "Transaction", 8, "Loại 0: -5,000,000, Folio MAIN trang 1, ca 1"),
                Line(3, "Transaction", 8, "CancelTransaction"), Line(4, "Transaction", 8, "Page: 1 → 100"), Line(5, "Transaction", 8, "Giao dịch đảo dấu 9: 5,000,000, HasRealCash 1, lý do: 'thu nhầm'"),
            ],
            Row(8, null, null, -5_000_000, nature: 1, kind: 0, page: 100, name: "Tiền mặt"),
            Row(9, null, null, 5_000_000, nature: 1, kind: 0, page: 100, name: "Tiền mặt"));

        operations.Select(x => x.Title).Should().Equal("Huỷ giao dịch", "Thu tiền");
        operations.Should().OnlyContain(x => x.Detail == "Tiền mặt · 5.000.000 · Sổ quỹ chung, trang 1" && x.ReservationRoomId == null);
        operations[0].Reason.Should().Be("thu nhầm");
        operations[1].Reason.Should().BeNull();
    }

    [Fact]
    public void LoaiThaoTac_TenViec_ThayGiaoDichChiMotMuc()
    {
        var operations = Build(
            [
                Line(1, "Transaction", 1, "PostPayment"), Line(2, "Transaction", 2, "PostPayment"), Line(3, "Transaction", 3, "PostService"), Line(4, "Transaction", 3, "Đền bù: bill Folio 12 trang 1, số tiền 100,000, lý do: 'vỡ ly'"),
                Line(5, "Transaction", 4, "PostRoomCharge"), Line(6, "Transaction", 5, "ReplaceTransaction"), Line(7, "Transaction", 5, "Page: 1 → 100"),
                Line(8, "Transaction", 6, "ReplaceTransaction"), Line(9, "Transaction", 6, "Thay thế giao dịch 5, lý do: 'sai số'"),
                Line(10, "Transaction", 7, "SplitPayment"), Line(11, "Transaction", 7, "Page: 1 → 100"), Line(12, "Transaction", 7, "Chia thành giao dịch 20 (Folio 12, trang 1): 1,000"), Line(13, "Transaction", 7, "Chia thành giao dịch 21 (Folio 13, trang 1): 1,000"),
            ],
            Row(1, 12, 12, -1_000, nature: 1, kind: 1), Row(2, 12, 12, 2_000, nature: 1, kind: 2), Row(3, 12, 12, -100_000), Row(4, 12, 12, 800_000),
            Row(5, 12, 12, -1_000, nature: 1, kind: 0, page: 100), Row(6, 12, 12, -2_000, nature: 1, kind: 0), Row(7, 12, 12, -2_000, nature: 1, kind: 0, page: 100));

        operations.OrderBy(x => x.Id).Select(x => x.Title).Should().Equal("Thu đặt cọc", "Hoàn tiền", "Ghi đền bù", "Ghi tiền phòng", "Thay giao dịch", "Tách khoản thu");
        operations.Single(x => x.Title == "Hoàn tiền").Detail.Should().Contain("· 2.000 ·");
        operations.Single(x => x.Title == "Ghi đền bù").Detail.Should().Contain("· -100.000 ·", "đền bù là dịch vụ âm");
        operations.Single(x => x.Title == "Tách khoản thu").Detail.Should().EndWith("· Folio phòng 101, trang 1 · chia 2 phần");
    }

    private void SeedMoneyLog(string target, int objectId, string action, DateTime at)
        => _rig.Base.SeedRaw("Log", ("Action", action), ("Object", target), ("ObjectId", objectId.ToString(CultureInfo.InvariantCulture)), ("ObjectType", "x"),
            ("CreatedDate", ReservationRig.Text(at)), ("SystemUserId", ReservationRig.ActorId), ("DepartmentId", ReservationRig.Dept1), ("Type", 0));

    [Fact]
    public async Task GetHistory_MucTien_LocPhong_TaiThem_TheoQuyen_ChiGiaoDichCuaDon()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101, checkIn: D.AddHours(14), days: 2);
        var other = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2);
        var (stranger, strangerRoom) = _rig.SeedBooking("BK-2026-00002", checkIn: D.AddHours(14), days: 2);
        var t0 = D.AddHours(8);
        var service = _rig.SeedTransaction(reservation, room, room, 500_000);
        var payment = _rig.SeedTransaction(reservation, other, other, -300_000, nature: 1, paymentKind: 0);
        var foreign = _rig.SeedTransaction(stranger, strangerRoom, strangerRoom, 900_000);
        SeedMoneyLog("Transaction", service, "PostService", t0);
        SeedMoneyLog("Transaction", payment, "PostPayment", t0.AddHours(1));
        SeedMoneyLog("Transaction", foreign, "PostService", t0.AddHours(2));
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        var first = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, Kinds = "MONEY", Take = 1 }, true, true)).Data;
        first.Items.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.ReservationHistoryItemDTO>(x => x.Kind == "MONEY" && x.Title == "Thu tiền" && x.ReservationRoomId == other && x.CreatedUser == ReservationRig.ActorId);
        first.HasMore.Should().BeTrue();
        var next = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, Kinds = "MONEY", Take = 1, Cursor = first.NextCursor }, true, true)).Data;
        next.Items.Should().ContainSingle().Which.Title.Should().Be("Ghi dịch vụ");
        next.Items[0].RoomLabel.Should().Be("P.101");
        next.HasMore.Should().BeFalse();

        var byRoom = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, ReservationRoomId = room }, true, true)).Data;
        byRoom.Items.Should().ContainSingle().Which.Title.Should().Be("Ghi dịch vụ");
        byRoom.AllowedKinds.Should().Equal("LOG", "MONEY", "PRICE", "MOVE", "BATCH");

        var noLog = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation }, canReadLog: false, canReadBatch: false)).Data;
        noLog.Items.Select(x => x.Title).Should().Equal(["Thu tiền", "Ghi dịch vụ"], "mục Tiền chỉ cần quyền xem đơn, không cần quyền Nhật ký hành động");
        noLog.AllowedKinds.Should().Equal("MONEY", "MOVE");
    }

    [Fact]
    public async Task GetHistory_PhongChuaXep_GhiTenLoaiVaSoThuTu_KhongHienId()
    {
        var (reservation, assigned) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101, checkIn: D.AddHours(14), days: 2);
        var unassigned = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2);
        var type = _rig.Base.Rows($"SELECT Name FROM \"RoomType\" WHERE Id = {_rig.Type}").Single();
        SeedMoneyLog("Transaction", _rig.SeedTransaction(reservation, assigned, assigned, 500_000), "PostService", D.AddHours(8));
        SeedMoneyLog("Transaction", _rig.SeedTransaction(reservation, unassigned, unassigned, 300_000), "PostService", D.AddHours(9));
        SeedMoneyLog("Reservation", reservation, $"NoShow: phòng chưa xếp [#{unassigned}] của đơn BK-2026-00001: Trạng thái: Booked → No-show", D.AddHours(10));
        SeedMoneyLog("Reservation", reservation, "NoShow: phòng 999 [#987654] của đơn BK-2026-00001: Trạng thái: Booked → No-show", D.AddHours(11));   // phòng không còn trong đơn

        var items = (await ReservationDetailFactory.Detail(_rig.Request()).GetHistory(new ReservationHistoryQuery { ReservationId = reservation }, true, true)).Data.Items;

        items.Select(x => x.RoomLabel).Should().Equal(null, $"Chưa xếp · {type} · 2", $"Chưa xếp · {type} · 2", "P.101");
    }
}
