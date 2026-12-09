using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// dev 2026-12-03 — review hộp vệ tinh NHÓM A, G7: bảng kết quả lô NHẬP khách hiện HỌ TÊN khách đã gán (VW-09, chỉ cột Id + FullName) thay mã khách; không số giấy tờ.
/// Đột biến (bản sao ngoài git): bỏ <c>CustomerName = …</c> ở <c>BuildResultAsync</c> ⇒ test đỏ; đọc cả cột IdentificationCard ⇒ dòng «không chứa số giấy tờ» vẫn xanh vì DTO không có cột đó (đã kiểm DTO).
/// </summary>
public sealed class ReservationSatelliteABatchTests : IDisposable
{
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    [Fact]
    public async Task KetQuaLoNhap_CoHoTenKhachDaGan()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        var (r, batch, _, log) = _rig.Request();
        r.Customers.Add(1, 900, "Nguyễn Văn A");
        var upload = await batch.UploadGuestImport(reservation, "khach.csv", ReservationBatchRig.Csv("101,,Nguyễn Văn A,Nam,VN,079188776655,0,01/01/1990,"));

        var applied = await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = upload.Data!.FileKey, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "sa-1" }, ReservationBatchPermissions.All);

        applied.Status.Should().BeTrue(applied.Message + r.Errors + string.Join("|", log.Entries.Select(x => x.Message)));
        var item = applied.Data!.Items.Single(x => x.CustomerId == 900);
        item.CustomerName.Should().Be("Nguyễn Văn A");
        var reread = await batch.GetBatch(applied.Data.BatchIds.Single());
        reread.Data!.Items.Single(x => x.CustomerId == 900).CustomerName.Should().Be("Nguyễn Văn A", "mở lại từ tab Lịch sử cũng có họ tên");
    }

    public void Dispose() => _rig.Dispose();
}
