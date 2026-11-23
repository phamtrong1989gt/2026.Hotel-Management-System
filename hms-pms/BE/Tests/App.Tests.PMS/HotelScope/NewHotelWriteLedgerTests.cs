using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// <see cref="NewHotelWriteLedger"/> — sổ ghi hẹp «khách sạn mới» của MỘT request (H1b). Đơn vị nhỏ nhất của quyết định bảo mật: ai được cấp phép, giấy phép còn hiệu lực khi nào. Các test dưới đây gọi thẳng hàm internal của sổ
/// (<c>InternalsVisibleTo</c>) — cách duy nhất để chứng minh từng điều kiện của <c>CheckGrant</c> / <c>Authorize</c> ĐỘC LẬP với hai lớp gọi nó.
/// </summary>
public sealed class NewHotelWriteLedgerTests
{
    private static readonly Guid Tx1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Tx2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void SoMoiTao_Rong_KhongCapPhepChoAi()
    {
        var ledger = new NewHotelWriteLedger();

        ledger.WasInsertedIn(7, Tx1).Should().BeFalse();
        FluentActions.Invoking(() => ledger.Authorize(new TestHotelEntity(), 7, Tx1)).Should().Throw<HotelAccessDeniedException>("mặc định ĐÓNG: chưa ghi nhận khách sạn nào");
        ledger.TryGetGrant(new TestHotelEntity(), out _).Should().BeFalse();
    }

    [Fact]
    public void GhiNhan_ChiDungGiaoDichDaGhi_IdKhongHopLeBiBoQua()
    {
        var ledger = new NewHotelWriteLedger();
        ledger.RecordInserted(7, Tx1);
        ledger.RecordInserted(0, Tx1);
        ledger.RecordInserted(-5, Tx1);
        ledger.RecordInserted(8, null);

        ledger.WasInsertedIn(7, Tx1).Should().BeTrue();
        ledger.WasInsertedIn(7, Tx2).Should().BeFalse("giao dịch khác");
        ledger.WasInsertedIn(7, null).Should().BeFalse("không có giao dịch hiện tại");
        ledger.WasInsertedIn(0, Tx1).Should().BeFalse();
        ledger.WasInsertedIn(-5, Tx1).Should().BeFalse();
        ledger.WasInsertedIn(8, Tx1).Should().BeFalse("khách sạn INSERT ngoài giao dịch không bao giờ khớp giao dịch nào");
        ledger.WasInsertedIn(8, null).Should().BeFalse("«ghi nhận không giao dịch» và «hiện không có giao dịch» KHÔNG được coi là khớp nhau (null ≠ null)");
    }

    [Fact]
    public void CapPhep_KhachSanChuaGhiNhan_HoacGiaoDichKhac_BiTuChoi_DungKhachSanDungGiaoDich_DuocCap()
    {
        var ledger = new NewHotelWriteLedger();
        ledger.RecordInserted(7, Tx1);

        FluentActions.Invoking(() => ledger.Authorize(new TestHotelEntity(), 8, Tx1)).Should().Throw<HotelAccessDeniedException>("khách sạn 8 chưa ghi nhận");
        FluentActions.Invoking(() => ledger.Authorize(new TestHotelEntity(), 7, Tx2)).Should().Throw<HotelAccessDeniedException>("sai giao dịch");
        var ok = new TestHotelEntity();
        ledger.Authorize(ok, 7, Tx1);
        ledger.TryGetGrant(ok, out var grant).Should().BeTrue();
        grant.HotelId.Should().Be(7);
        grant.TransactionId.Should().Be(Tx1);
    }

    [Fact]
    public void CapPhepHaiLanChoCungThamChieu_Nem_NhungHaiThucTheGiongGiaTriThiRiengBiet()
    {
        var ledger = new NewHotelWriteLedger();
        ledger.RecordInserted(7, Tx1);
        var a = new TestHotelEntity { Name = "giong", HotelId = 7 };
        var b = new TestHotelEntity { Name = "giong", HotelId = 7 };

        ledger.Authorize(a, 7, Tx1);
        FluentActions.Invoking(() => ledger.Authorize(a, 7, Tx1)).Should().Throw<InvalidOperationException>("một lần cho mỗi thực thể");
        FluentActions.Invoking(() => ledger.Authorize(b, 7, Tx1)).Should().NotThrow("so theo THAM CHIẾU — b là thực thể khác");
        ledger.TryGetGrant(new TestHotelEntity { Name = "giong", HotelId = 7 }, out _).Should().BeFalse("bản sao cùng giá trị KHÔNG thừa hưởng giấy phép");
    }

    [Fact]
    public void Consume_HuyGiayPhep_VaKhongNemKhiKhongCo()
    {
        var ledger = new NewHotelWriteLedger();
        ledger.RecordInserted(7, Tx1);
        var entity = new TestHotelEntity();
        ledger.Authorize(entity, 7, Tx1);

        ledger.Consume(entity);
        ledger.Consume(new TestHotelEntity());

        ledger.TryGetGrant(entity, out _).Should().BeFalse();
        FluentActions.Invoking(() => ledger.Authorize(entity, 7, Tx1)).Should().NotThrow("sau khi huỷ có thể cấp lại — nhưng chỉ khi khách sạn vẫn ghi nhận ở đúng giao dịch");
    }

    [Fact]
    public void CheckGrant_TungDieuKien_MoiDieuKienMotLyDoRieng()
    {
        var ledger = new NewHotelWriteLedger();
        ledger.RecordInserted(7, Tx1);
        var good = new NewHotelGrant(7, Tx1);

        ledger.CheckGrant(good, isAdded: true, entityHotelId: 7, currentTransactionId: Tx1).Should().BeNull("hợp lệ: Added, HotelId nguyên, đúng giao dịch, khách sạn còn ghi nhận");
        ledger.CheckGrant(good, isAdded: false, entityHotelId: 7, currentTransactionId: Tx1).Should().Contain("chỉ cho INSERT", "Modified / Deleted không bao giờ qua đường này");
        ledger.CheckGrant(good, isAdded: true, entityHotelId: 2, currentTransactionId: Tx1).Should().Contain("bị đổi", "HotelId bị đổi sau khi cấp phép");
        ledger.CheckGrant(good, isAdded: true, entityHotelId: null, currentTransactionId: Tx1).Should().Contain("bị đổi");
        ledger.CheckGrant(good, isAdded: true, entityHotelId: 7, currentTransactionId: Tx2).Should().Contain("giao dịch", "sang giao dịch khác");
        ledger.CheckGrant(good, isAdded: true, entityHotelId: 7, currentTransactionId: null).Should().Contain("giao dịch", "không còn giao dịch");
        ledger.CheckGrant(new NewHotelGrant(8, Tx1), isAdded: true, entityHotelId: 8, currentTransactionId: Tx1).Should().Contain("không còn ghi nhận", "khách sạn không có trong sổ");
    }

    [Fact]
    public void MoiRequestMotSo_RequestSauKhongThuaHuong()
    {
        var rig = new HotelScopeRig();
        try
        {
            var first = rig.NewContext(HotelScopeRig.Dept1);
            var second = rig.NewContext(HotelScopeRig.Dept1);
            first.NewHotelWrites.RecordInserted(7, Tx1);
            var entity = new TestHotelEntity();
            first.NewHotelWrites.Authorize(entity, 7, Tx1);

            second.NewHotelWrites.Should().NotBeSameAs(first.NewHotelWrites);
            second.NewHotelWrites.WasInsertedIn(7, Tx1).Should().BeFalse();
            second.NewHotelWrites.TryGetGrant(entity, out _).Should().BeFalse();
            ((IHotelContext)first).NewHotelWrites.Should().BeSameAs(first.NewHotelWrites, "cùng một sổ suốt request");
        }
        finally
        {
            rig.Dispose();
        }
    }

    [Fact]
    public async Task CapPhepSongSong_NhieuThucThe_KhongMatGiayPhep()
    {
        var ledger = new NewHotelWriteLedger();
        ledger.RecordInserted(7, Tx1);
        var entities = Enumerable.Range(0, 200).Select(_ => new TestHotelEntity()).ToList();

        await Task.WhenAll(entities.Select(e => Task.Run(() => ledger.Authorize(e, 7, Tx1))));

        entities.All(e => ledger.TryGetGrant(e, out _)).Should().BeTrue();
    }
}
