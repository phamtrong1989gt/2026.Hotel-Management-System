using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>
/// Đợt sửa A-140 cho mức thuế phí (#17 — ảnh hưởng TIỀN): (C2) lệnh Sửa mang <c>ExpectedUpdatedDate</c> — lệch mốc / người khác ghi chen ⇒ ERR-STATE, KHÔNG ghi;
/// (C3) xoá đơn SERIALIZABLE; xoá / ngừng hàng loạt đọc mức mặc định của Hotel TRONG giao dịch của lô — khách sạn đổi mức mặc định sau bước nạp nhưng trước giao dịch vẫn chặn được.
/// «Người khác» = câu SQL thô chạy qua <c>CatalogTransactionProbe.BeforeTransaction</c> (sau khi dịch vụ / bộ chạy lô đã nạp và kiểm ngoài giao dịch).
/// </summary>
public sealed class TaxAndServiceChargeConcurrencyTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Mở hộp ⇒ người khác Ngừng hàng loạt ⇒ lưu bằng mốc cũ ⇒ ERR-STATE, Mức KHÔNG đổi; thiếu mốc ⇒ từ chối; mốc mới ⇒ lưu và phản hồi mang mốc mới dùng được cho lần lưu kế («Lưu» giữ hộp).</summary>
    [Fact]
    public async Task Sua_MocCu_ErrState_KhongDoiMuc_MocMoiLuuDuocHaiLan()
    {
        var id = _rig.SeedLevel(1, 1, 6m);
        var opened = _rig.StampOf(id);
        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);

        var stale = _rig.EditLevel(id, ETaxServiceChargeType.ServiceCharge, 6.5m);
        stale.ExpectedUpdatedDate = opened;
        var rejected = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(stale);
        (rejected.Status, rejected.Message, rejected.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT CAST(Percentage AS REAL), Status FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal(["6|0"], "lệch mốc ⇒ không đổi Mức, không bật lại");

        var missing = _rig.EditLevel(id, ETaxServiceChargeType.ServiceCharge, 6.5m);
        missing.ExpectedUpdatedDate = null;
        var noStamp = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(missing);
        (noStamp.Status, noStamp.Message, noStamp.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));

        var first = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(_rig.EditLevel(id, ETaxServiceChargeType.ServiceCharge, 6.5m));
        first.Status.Should().BeTrue(first.Message);
        var second = _rig.EditLevel(id, ETaxServiceChargeType.ServiceCharge, 7.25m);
        second.ExpectedUpdatedDate = first.Data!.UpdatedDate;   // «Lưu» giữ hộp: lần hai dùng mốc của phản hồi lần một
        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(second)).Status.Should().BeTrue();
        _rig.Rows($"SELECT CAST(Percentage AS REAL) FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal("7.25");
    }

    /// <summary>Người khác đổi Mức CHEN giữa bước kiểm mốc và lần lưu ⇒ concurrency token ⇒ ERR-STATE, Mức của người khác giữ nguyên.</summary>
    [Fact]
    public async Task Sua_NguoiKhacGhiChenTruocGiaoDich_ErrState_KhongGhiDe()
    {
        var id = _rig.SeedLevel(1, 1, 6m);
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var command = _rig.EditLevel(id, ETaxServiceChargeType.ServiceCharge, 6.5m);
        request.Transactions.BeforeTransaction = () => _rig.Execute($"UPDATE \"TaxAndServiceCharge\" SET Percentage = 9, UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var result = await request.Service.Edit(command);

        (result.Status, result.Message, result.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT CAST(Percentage AS REAL) FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal("9");
    }

    /// <summary>Xoá đơn: đọc mức mặc định + xoá trong MỘT giao dịch SERIALIZABLE (lessons #26).</summary>
    [Fact]
    public async Task XoaDon_GiaoDichSerializable()
    {
        var id = _rig.SeedLevel(1, 0, 8m);
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);

        (await request.Service.Delete(id)).Status.Should().BeTrue();

        request.Transactions.Requested.Should().Equal(IsolationLevel.Serializable);
    }

    /// <summary>
    /// Xoá hàng loạt: khách sạn đổi mức thuế mặc định sang 8 SAU bước nạp lô nhưng TRƯỚC giao dịch ⇒ phép kiểm TRONG giao dịch thấy ⇒ DEFAULT_LEVEL_LOCKED, mức 8 còn nguyên; mức khác vẫn xoá; lô SERIALIZABLE.
    /// (Kiểm ở <c>Validate</c> ngoài giao dịch như trước ⇒ ca này đỏ.)
    /// </summary>
    [Fact]
    public async Task XoaLo_MacDinhDoiChenTruocGiaoDich_VanChan()
    {
        var tax8 = _rig.SeedLevel(1, 0, 8m);
        var charge6 = _rig.SeedLevel(1, 1, 6m);
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.SetHotelDefaults(1, 8m, 5m);

        var result = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [tax8, charge6], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(charge6);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((tax8, "DEFAULT_LEVEL_LOCKED"));
        _rig.Count($"SELECT COUNT(*) FROM \"TaxAndServiceCharge\" WHERE Id = {tax8}").Should().Be(1);
        request.Transactions.Requested.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>Ngừng hàng loạt: cùng kịch bản — mức vừa thành mặc định giữa chừng KHÔNG bị tắt; lô nay atomic SERIALIZABLE (A-140 C3).</summary>
    [Fact]
    public async Task NgungLo_MacDinhDoiChenTruocGiaoDich_VanChan_Serializable()
    {
        var tax8 = _rig.SeedLevel(1, 0, 8m);
        var charge6 = _rig.SeedLevel(1, 1, 6m);
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.SetHotelDefaults(1, 8m, 5m);

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [tax8, charge6] });

        result.Data!.SuccessIds.Should().Equal(charge6);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((tax8, "DEFAULT_LEVEL_LOCKED"));
        _rig.Rows($"SELECT Id, Status FROM \"TaxAndServiceCharge\" WHERE Id IN ({tax8}, {charge6}) ORDER BY Id").Should().Equal([$"{tax8}|1", $"{charge6}|0"]);
        request.Transactions.Requested.Should().Equal(IsolationLevel.Serializable);
    }

    /// <summary>
    /// Ngừng lô (atomic SERIALIZABLE): người khác sửa một dòng giữa lúc nạp lô và lúc lưu ⇒ concurrency token làm cả lô huỷ; lý do là câu nghiệp vụ «Dữ liệu đã được người khác thay đổi…» mã ERR-STATE
    /// (MapFailure = HotelCatalogWriteErrors.MapBatchFailure — A-145, thay helper tự viết), KHÔNG «Rollback do lỗi khi lưu»; không dòng nào bị tắt. Bỏ MapFailure ⇒ ca này ĐỎ.
    /// </summary>
    [Fact]
    public async Task NgungLo_NguoiKhacSuaChen_HuyCaLo_CauTaiLai()
    {
        var charge6 = _rig.SeedLevel(1, 1, 6m);
        var charge7 = _rig.SeedLevel(1, 1, 7m);
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.Execute($"UPDATE \"TaxAndServiceCharge\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {charge7}");

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [charge6, charge7] });

        result.Data!.SuccessIds.Should().BeEmpty("lô atomic: một dòng hỏng ⇒ cả lô huỷ");
        result.Data.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeErrState && f.Message == CatalogEditStamp.StateChangedMessage);
        _rig.Rows($"SELECT Status FROM \"TaxAndServiceCharge\" WHERE Id IN ({charge6}, {charge7}) ORDER BY Id").Should().Equal("1", "1");
    }

    /// <summary>
    /// A-145 (phía Tax của cặp Tax ↔ Hotel): Sửa tắt mức 8 — khách sạn ĐẶT mức 8 làm thuế mặc định SAU bước nạp nhưng TRƯỚC giao dịch ghi ⇒ phép kiểm mặc định TRONG giao dịch thấy ⇒ DEFAULT_LEVEL_LOCKED dưới ô Status,
    /// mức 8 vẫn Sử dụng; giao dịch Sửa là SERIALIZABLE (hàng Hotel vừa đọc bị khoá tới khi commit). Chiều ngược: <c>HotelDefaultRateRecheckTests</c>.
    /// </summary>
    [Fact]
    public async Task Sua_MacDinhDoiChenTruocGiaoDich_VanChan_Serializable()
    {
        var tax8 = _rig.SeedLevel(1, 0, 8m);
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.SetHotelDefaults(1, 8m, 5m);

        var result = await request.Service.Edit(_rig.EditLevel(tax8, ETaxServiceChargeType.Tax, 8m, status: false));

        (result.Status, result.Message, result.Field).Should().Be((false, TaxAndServiceChargeRules.DefaultLockedMessage(ETaxServiceChargeType.Tax), "Status"), request.Errors);
        _rig.Rows($"SELECT Status FROM \"TaxAndServiceCharge\" WHERE Id = {tax8}").Should().Equal("1");
        request.Transactions.Requested.Should().Equal(IsolationLevel.Serializable);
    }

    /// <summary>Sửa bật lại / tắt mức KHÔNG phải mặc định: vẫn MỘT giao dịch SERIALIZABLE (A-145), ghi bình thường.</summary>
    [Fact]
    public async Task Sua_ThanhCong_GiaoDichSerializable()
    {
        var charge6 = _rig.SeedLevel(1, 1, 6m);
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);

        (await request.Service.Edit(_rig.EditLevel(charge6, ETaxServiceChargeType.ServiceCharge, 6m, status: false))).Status.Should().BeTrue(request.Errors);

        request.Transactions.Requested.Should().Equal(IsolationLevel.Serializable);
        _rig.Rows($"SELECT Status FROM \"TaxAndServiceCharge\" WHERE Id = {charge6}").Should().Equal("0");
    }

    /// <summary>
    /// A-145: nạn nhân bế tắc 1205 ở giao dịch SERIALIZABLE của Sửa / Xoá ⇒ câu «ghi cùng lúc — thử lại» (<see cref="ResponseMessages.ConcurrentWrite"/>), KHÔNG «lỗi hệ thống», không ghi Error; bản ghi còn nguyên.
    /// «Bế tắc» = <c>SqlException</c> số 1205 ném ngay khi mở giao dịch. Bỏ catch IsDeadlockVictim ⇒ ca này ĐỎ (rơi vào LogErrorAndReturn).
    /// </summary>
    [Fact]
    public async Task SuaVaXoa_BeTac1205_ConcurrentWrite_KhongGhi()
    {
        var charge6 = _rig.SeedLevel(1, 1, 6m);
        var editRequest = _rig.Request(TaxAndServiceChargeRig.Dept1);
        editRequest.Transactions.BeforeTransaction = () => throw App.Tests.PMS.Modules.Hotel.SqlExceptionFactory.Create(1205);

        var edit = await editRequest.Service.Edit(_rig.EditLevel(charge6, ETaxServiceChargeType.ServiceCharge, 6.5m));

        var deleteRequest = _rig.Request(TaxAndServiceChargeRig.Dept1);
        deleteRequest.Transactions.BeforeTransaction = () => throw App.Tests.PMS.Modules.Hotel.SqlExceptionFactory.Create(1205);
        var delete = await deleteRequest.Service.Delete(charge6);

        (edit.Status, edit.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        (delete.Status, delete.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Rows($"SELECT CAST(Percentage AS REAL) FROM \"TaxAndServiceCharge\" WHERE Id = {charge6}").Should().Equal("6");
        editRequest.ServiceLog.Entries.Concat(deleteRequest.ServiceLog.Entries).Should().NotContain(e => e.Level >= Microsoft.Extensions.Logging.LogLevel.Error);
    }

    /// <summary>
    /// A-145: lô Đặt Sử dụng (non-atomic) — dòng bị người khác sửa giữa lúc nạp và lúc lưu (giả bằng trigger SQLite bỏ qua UPDATE ⇒ 0 dòng ⇒ concurrency) ⇒ lỗi DÒNG ERR-STATE «đã được người khác thay đổi», KHÔNG «Lỗi xử lý bản ghi»;
    /// dòng khác vẫn bật. Bỏ MapFailure ⇒ ca này ĐỎ (EXECUTION_FAILED).
    /// </summary>
    [Fact]
    public async Task BatLo_DongBiSuaChen_ErrStateTungDong_DongKhacVanBat()
    {
        var charge6 = _rig.SeedLevel(1, 1, 6m, active: false);
        var charge7 = _rig.SeedLevel(1, 1, 7m, active: false);
        _rig.Execute($"CREATE TRIGGER skip_charge7 BEFORE UPDATE ON \"TaxAndServiceCharge\" WHEN OLD.Id = {charge7} BEGIN SELECT RAISE(IGNORE); END");

        var result = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [charge6, charge7] });

        result.Data!.SuccessIds.Should().Equal(charge6);
        result.Data.Failed.Select(f => (f.Id, f.Code, f.Message)).Should().Equal((charge7, HotelCatalogWriteErrors.CodeErrState, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Id, Status FROM \"TaxAndServiceCharge\" WHERE Id IN ({charge6}, {charge7}) ORDER BY Id").Should().Equal([$"{charge6}|1", $"{charge7}|0"]);
    }

    /// <summary>
    /// A-145: mốc mới của lô = <c>CatalogEditStamp.Next(…, ctx.Now)</c> — mốc đang lưu ở TƯƠNG LAI (đồng hồ máy khác lệch) ⇒ mốc mới = mốc cũ + 1 tick (LUÔN tăng), KHÔNG lùi về giờ hiện tại
    /// (lùi ⇒ hộp Sửa mở trước đó có thể trùng mốc và vượt khoá lạc quan). Áp cho cả lô Đặt Sử dụng và lô Đặt Ngừng sử dụng. Dùng <c>ctx.Now</c> trần ⇒ ca này ĐỎ.
    /// </summary>
    [Fact]
    public async Task Lo_MocLuonTang_KhiMocDangLuuOTuongLai()
    {
        var charge6 = _rig.SeedLevel(1, 1, 6m, active: false);
        _rig.Execute($"UPDATE \"TaxAndServiceCharge\" SET UpdatedDate = '2999-01-01 00:00:00' WHERE Id = {charge6}");
        var future = new DateTime(2999, 1, 1);

        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [charge6] })).Data!.SuccessIds.Should().Equal(charge6);
        _rig.StampOf(charge6).Should().Be(future.AddTicks(1));

        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [charge6] })).Data!.SuccessIds.Should().Equal(charge6);
        _rig.StampOf(charge6).Should().Be(future.AddTicks(2));
    }
}
