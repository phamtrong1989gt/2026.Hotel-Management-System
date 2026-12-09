using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Đợt sửa A-145 (review toàn bộ danh mục — Lô 3, dev chốt 2026-12-03) cho Loại dịch vụ:
/// (1) lô «Đặt Ngừng sử dụng» chạy MỖI dòng một giao dịch SERIALIZABLE trong PerRow, ĐẾM LẠI dịch vụ đang Sử dụng — dịch vụ được bật CHEN VÀO giữa Validate và lúc ghi vẫn bị chặn HAS_ACTIVE_CHILD;
/// (2) mốc của lô = <c>CatalogEditStamp.Next(…, ctx.Now)</c>; (3) nhật ký Sửa từng trường đúng chữ (A-140 C5), kể cả nhánh Loại thanh toán «(trống)»; (4) Xoá gặp concurrency token: hàng còn ⇒ ERR-STATE, hàng mất ⇒ «Dữ liệu không tồn tại».
/// </summary>
public sealed class ServiceTypeReviewA145Tests : IDisposable
{
    private readonly ServiceTypeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private long LastLogId() => _rig.Count("SELECT IFNULL(MAX(Id), 0) FROM \"Log\"");

    private List<string> LogsAfter(long lastId) => _rig.Rows($"SELECT ObjectId, Action FROM \"Log\" WHERE Id > {lastId} ORDER BY Id");

    private DateTime StampOf(int id)
    {
        using var db = _rig.NewDb();
        return App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.ServiceType>(db, id)!.Value;
    }

    /// <summary>«Đặt Ngừng sử dụng» hàng loạt: dịch vụ được BẬT chen vào sau Validate ⇒ phép đếm lại trong giao dịch PerRow chặn HAS_ACTIVE_CHILD, loại vẫn Sử dụng; dòng khác vẫn ngừng; mỗi dòng MỘT giao dịch SERIALIZABLE. Bế tắc ⇒ CONCURRENT_WRITE.</summary>
    [Fact]
    public async Task NgungLo_DichVuBatChenVao_DemLaiTrongPerRowChan_BeTatConcurrentWrite()
    {
        int blocked, free;
        using (var setup = _rig.As(ServiceTypeRig.Dept1))
        {
            blocked = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu 1"));
            free = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT02", "Doanh thu 2"));
        }
        _rig.AddService(ServiceTypeRig.Hotel1, blocked, "S1", active: false);   // Validate: 0 dịch vụ đang Sử dụng ⇒ cho qua

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Service\" SET Status = 1 WHERE ServiceTypeId = {blocked}");
        using (var request = _rig.As(ServiceTypeRig.Dept1))
        {
            var batch = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [blocked, free] });
            batch.Data!.SuccessIds.Should().Equal(free);
            batch.Data.Failed.Should().ContainSingle(f => f.Id == blocked && f.Code == "HAS_ACTIVE_CHILD"
                && f.Message == "Không thể ngừng sử dụng vì còn 1 dịch vụ đang Sử dụng; hãy ngừng sử dụng từng dịch vụ trước");
        }
        _rig.Rows("SELECT Code, Status FROM ServiceType ORDER BY Code").Should().Equal("DT01|1", "DT02|0");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "mỗi dòng MỘT giao dịch SERIALIZABLE (khuôn ServiceService.BatchDeactivate)");

        _rig.Execute($"UPDATE \"Service\" SET Status = 0 WHERE ServiceTypeId = {blocked}");
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        using (var request = _rig.As(ServiceTypeRig.Dept1))
        {
            var deadlock = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [blocked] });
            deadlock.Data!.Failed.Should().ContainSingle(f => f.Id == blocked && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        }
        _rig.Rows($"SELECT Status FROM ServiceType WHERE Id = {blocked}").Should().Equal("1");
    }

    /// <summary>Bật / Ngừng hàng loạt: mốc đang lưu Ở TƯƠNG LAI ⇒ mốc mới = mốc cũ + 1 tick (<c>Next(…, ctx.Now)</c>, không lùi về ctx.Now); hộp Sửa mở trước bị ERR-STATE.</summary>
    /// <param name="activate">true = Đặt Sử dụng; false = Đặt Ngừng sử dụng.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BatTatLo_MocCuTuongLai_MocMoiVanTangNghiemNgat_HopSuaCuBiERR_STATE(bool activate)
    {
        int id;
        using (var setup = _rig.As(ServiceTypeRig.Dept1))
            id = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu"));
        _rig.Execute($"UPDATE ServiceType SET Status = {(activate ? 0 : 1)}, UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}");
        var openedStamp = StampOf(id);

        using (var request = _rig.As(ServiceTypeRig.Dept1))
        {
            var batchRequest = new BatchActionRequest { SelectedIds = [id] };
            var batch = activate ? await request.Service.BatchActivateAsync(batchRequest) : await request.Service.BatchDeactivateAsync(batchRequest);
            batch.Data!.SuccessIds.Should().Equal(id);
        }
        StampOf(id).Should().Be(openedStamp.AddTicks(1), "mốc cũ ≥ ctx.Now ⇒ Next cộng đúng 1 tick, không lùi / không đứng yên");

        using var edit = _rig.As(ServiceTypeRig.Dept1);
        var stale = await edit.UnchangedEditAsync(id);
        stale.Name = "Doanh thu 2";
        stale.ExpectedUpdatedDate = openedStamp;
        var rejected = await edit.Service.Edit(stale);
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
    }

    /// <summary>(A-140 C5) Sửa đổi HAI trường (Tên, Trạng thái) ⇒ đúng HAI dòng nhật ký «trường: cũ → mới» gắn ObjectId của loại; gửi lại y nguyên ⇒ 0 dòng, không UPDATE.</summary>
    [Fact]
    public async Task NhatKySua_DoiHaiTruong_DungHaiDong_KhongDoi_KhongDongNao()
    {
        int id;
        using (var setup = _rig.As(ServiceTypeRig.Dept1))
            id = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu"));

        var last = LastLogId();
        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var command = await a.UnchangedEditAsync(id);
            command.Name = "Doanh thu phong";
            command.Status = false;
            var changed = await a.EditStamped(command);
            changed.Status.Should().BeTrue(changed.Message);
        }
        LogsAfter(last).Should().Equal($"{id}|Tên: 'Doanh thu' → 'Doanh thu phong'", $"{id}|Trạng thái: Sử dụng → Ngừng sử dụng");

        last = LastLogId();
        var before = _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM ServiceType WHERE Id = {id}");
        using (var b = _rig.As(ServiceTypeRig.Dept1))
        {
            var same = await b.EditStamped(await b.UnchangedEditAsync(id));
            same.Status.Should().BeTrue(same.Message);
        }
        LogsAfter(last).Should().BeEmpty("không trường nào đổi ⇒ 0 dòng nhật ký");
        _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM ServiceType WHERE Id = {id}").Should().Equal(before, "không đổi gì ⇒ không UPDATE");
    }

    /// <summary>(A-140 C5) Nhánh Loại thanh toán TRỐNG của nhật ký (<c>KindText(null)</c> = «(trống)»): Doanh thu → Thanh toán / Đặt cọc và Thanh toán / Hoàn tiền → Doanh thu — mỗi lần đúng HAI dòng (Bản chất + Loại thanh toán).</summary>
    [Fact]
    public async Task NhatKySua_LoaiThanhToanTrong_HaiChieu_DungChu()
    {
        int revenue, payment;
        using (var setup = _rig.As(ServiceTypeRig.Dept1))
        {
            revenue = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu"));
            payment = await setup.CreateAsync(ServiceTypeRequest.Payment("TT01", "Hoan tien", EServiceTypePaymentKind.Refund));
        }

        var last = LastLogId();
        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var toPayment = await a.UnchangedEditAsync(revenue);
            toPayment.Nature = EServiceTypeNature.Payment;
            toPayment.PaymentKind = EServiceTypePaymentKind.Deposit;
            var saved = await a.EditStamped(toPayment);
            saved.Status.Should().BeTrue(saved.Message);
        }
        LogsAfter(last).Should().Equal($"{revenue}|Bản chất: Doanh thu → Thanh toán", $"{revenue}|Loại thanh toán: (trống) → Đặt cọc");

        last = LastLogId();
        using (var b = _rig.As(ServiceTypeRig.Dept1))
        {
            var toRevenue = await b.UnchangedEditAsync(payment);
            toRevenue.Nature = EServiceTypeNature.Revenue;
            toRevenue.PaymentKind = null;
            var saved = await b.EditStamped(toRevenue);
            saved.Status.Should().BeTrue(saved.Message);
        }
        LogsAfter(last).Should().Equal($"{payment}|Bản chất: Thanh toán → Doanh thu", $"{payment}|Loại thanh toán: Hoàn tiền → (trống)");
    }

    /// <summary>Xoá: người khác SỬA chen giữa lúc nạp và lúc xoá (đã commit) ⇒ hàng CÒN ⇒ ERR-STATE, không xoá; người khác XOÁ chen ⇒ «Dữ liệu không tồn tại».</summary>
    [Fact]
    public async Task Xoa_HangBiSuaChen_ERR_STATE_HangBiXoaChen_NotFound()
    {
        int edited, deleted;
        using (var setup = _rig.As(ServiceTypeRig.Dept1))
        {
            edited = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu 1"));
            deleted = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT02", "Doanh thu 2"));
        }

        _rig.BeforeNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE ServiceType SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {edited}");
        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var raced = await a.Service.Delete(edited);
            (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage), "hàng CÒN ⇒ ERR-STATE, giao diện nạp lại");
        }
        _rig.Rows($"SELECT Name FROM ServiceType WHERE Id = {edited}").Should().Equal("Nguoi khac");

        _rig.BeforeNextTransaction = db => db.Database.ExecuteSqlRaw($"DELETE FROM ServiceType WHERE Id = {deleted}");
        using (var b = _rig.As(ServiceTypeRig.Dept1))
        {
            var gone = await b.Service.Delete(deleted);
            (gone.Status, gone.Message).Should().Be((false, ResponseMessages.NotFound));
        }
    }
}
