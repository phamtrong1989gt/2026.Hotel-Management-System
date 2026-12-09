using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// HÀNH VI F-06-13 nhập danh sách khách (A-137 mục 5): mẫu tệp (sai mẫu cả tệp), xem trước Hợp lệ / Cảnh báo trùng / Lỗi theo thứ tự mã R-06-13-7, áp dụng bằng lô (mỗi dòng gọi AddGuest đơn lẻ),
/// Hold = Result 2 + HOLD, KHÔNG lưu số giấy tờ ở bảng MOD-06 / nhật ký / ParamsJson, chính sách trùng bắt buộc, xoá sớm tệp tạm, tệp đã xoá ⇒ TEP_DA_XOA khi Thử lại.
/// </summary>
public sealed class ReservationBatchImportTests : IDisposable
{
    private const string SecretId = "079188776655";
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    [Fact]
    public async Task TepSaiMau_TuChoiCaTep_KhongLuuTep()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        var (_, batch, _, _) = _rig.Request();

        var wrongOrder = System.Text.Encoding.UTF8.GetBytes("Họ tên,Mã phòng\r\nA,101\r\n");
        (await batch.UploadGuestImport(reservation, "x.csv", wrongOrder)).Message.Should().StartWith("File không đúng mẫu");
        (await batch.UploadGuestImport(reservation, "x.csv", ReservationBatchRig.Csv())).Message.Should().Contain("không có dòng dữ liệu");
        (await batch.UploadGuestImport(reservation, "x.csv", [0xC3, 0x28, 0x2C])).Message.Should().Contain("UTF-8");
        (await batch.UploadGuestImport(reservation, "x.txt", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,"))).Message.Should().Contain("xlsx hoặc csv");
        var tooMany = ReservationBatchRig.Csv(Enumerable.Range(1, 501).Select(i => $"101,,Khách {i},Nam,VN,,,,").ToArray());
        (await batch.UploadGuestImport(reservation, "x.csv", tooMany)).Message.Should().Contain("quá 500 dòng", "trần cứng 500 dòng (R-06-13-4)");
        Directory.Exists(_rig.FileRoot).Should().BeFalse("sai mẫu ⇒ không lưu gì");
    }

    [Fact]
    public async Task XemTruoc_HopLe_Trung_Loi_TheoThuTuMa_KhongGhiGi()
    {
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        var r2 = Rig.SeedRoom(reservation);   // chưa xếp phòng ⇒ thứ tự 2
        var (r, batch, _, _) = _rig.Request();
        var csv = ReservationBatchRig.Csv(
            $"101,,Nguyễn Văn A,Nam,VN,{SecretId},0,01/01/1990,",
            $",2,Trần Thị B,Nữ,Việt Nam,{SecretId},CitizenId,,",
            "101,2,Lê C,Nam,VN,,,,",
            "101,,,Nam,VN,,,,",
            "101,,Phạm D,X,VN,,,,",
            "101,,Phạm E,Nam,ZZ,,,,",
            "101,,Phạm F,Nam,VN,,,31/02/1990,",
            "101,,Phạm G,Nam,VN,123,,,",
            ",1,Phạm H,Nam,VN,,,,");

        var upload = await batch.UploadGuestImport(reservation, "khach.csv", csv);

        upload.Status.Should().BeTrue(upload.Message);
        var rows = upload.Data!.Rows;
        rows.Select(x => x.Code).Should().Equal(null, "TRUNG_TRONG_FILE", "PHONG_KHONG_XAC_DINH", "THIEU_HO_TEN", "SAI_GIOI_TINH", "SAI_QUOC_TICH", "SAI_NGAY_SINH", "THIEU_LOAI_GIAY_TO", "PHONG_KHONG_XAC_DINH");
        rows[0].ReservationRoomId.Should().Be(r1);
        rows[1].ReservationRoomId.Should().Be(r2);
        rows[1].Message.Should().Contain("dòng 2", "số dòng như Excel hiện (tiêu đề = dòng 1)").And.NotContain(SecretId, "thông điệp không chứa số giấy tờ");
        (upload.Data.ValidCount, upload.Data.WarningCount, upload.Data.ErrorCount).Should().Be((1, 1, 7));
        r.CustomerCommands.Created.Should().OnlyContain(x => x.Mode == ECustomerCommandMode.Check, "xem trước chỉ gọi CMD-04 Check");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoomCustomer\"").Should().Be(0);

        var page = await batch.PreviewGuestImport(new ReservationGuestImportPreviewCommand { ReservationId = reservation, FileKey = upload.Data.FileKey, Level = EReservationBatchRowLevel.Warning });
        page.Data!.Rows.Should().ContainSingle().Which.RowNo.Should().Be(3, "RowNo = số dòng của tệp (review R3 minor)");
    }

    [Fact]
    public async Task ApDung_MoiDongGoiAddGuest_HoldLaBoQuaHold_KhongLuuSoGiayTo_XoaSomTep()
    {
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        var (r, batch, _, log) = _rig.Request();
        r.Customers.Add(1, 900, "Nguyễn Văn A");
        var upload = await batch.UploadGuestImport(reservation, "khach.csv", ReservationBatchRig.Csv($"101,,Nguyễn Văn A,Nam,VN,{SecretId},0,01/01/1990,"));
        var key = upload.Data!.FileKey;

        (await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = key, RequestId = "im-0" }, ReservationBatchPermissions.All))
            .Data!.ResultCode.Should().Be(ReservationBatchRules.CodePolicyRequired, "chính sách trùng bắt buộc, KHÔNG mặc định");

        var applied = await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = key, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-1" }, ReservationBatchPermissions.All);

        applied.Status.Should().BeTrue(applied.Message + r.Errors + string.Join("|", log.Entries.Select(x => x.Message)));
        applied.Data!.Processed.Should().Be(1);
        var id = applied.Data.BatchIds.Single();
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {r1} AND CustomerId = 900").Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'B{id}-2'").Should().Be(1, "dòng gọi ĐÚNG lệnh AddGuest đơn lẻ (TX-10); ItemNo = số dòng tệp");
        r.CustomerCommands.Created.Should().Contain(x => x.Mode == ECustomerCommandMode.Apply && x.DuplicatePolicy == ECustomerDuplicatePolicy.UseExisting && x.RequestId == $"B{id}-2-C");
        r.Events.Published.Should().Contain(x => x.Event is ReservationGuestChangedEvent);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND CustomerId = 900 AND Result = 1").Should().Be(1);
        NoSecretStored();
        Directory.EnumerateFiles(_rig.FileRoot, "*", SearchOption.AllDirectories).Where(x => !x.EndsWith(".expires", StringComparison.Ordinal)).Should().BeEmpty("mọi dòng ở kết quả cuối ⇒ xoá sớm tệp tạm (R-06-13-18)");
    }

    [Fact]
    public async Task Hold_LuuResult2VaHold_TepGiuLai_ThuLaiKhiTepDaXoa_TepDaXoa()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        var (r, batch, _, _) = _rig.Request();
        var upload = await batch.UploadGuestImport(reservation, "khach.csv", ReservationBatchRig.Csv(
            $"101,,Nguyễn Văn A,Nam,VN,{SecretId},0,01/01/1990,",
            "101,,,Nam,VN,,,,"));
        r.CustomerCommands.NextOutcome = ECustomerCommandOutcome.Duplicate;

        var applied = await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = upload.Data!.FileKey, DuplicatePolicy = ECustomerDuplicatePolicy.Hold, RequestId = "im-2" }, ReservationBatchPermissions.All);

        applied.Status.Should().BeTrue(applied.Message + r.Errors);
        var id = applied.Data!.BatchIds.Single();
        (applied.Data.Held, applied.Data.Skipped, applied.Data.Errors).Should().Be((1, 0, 1), "HOLD tách thành «Chờ quyết định», không đếm vào Bỏ qua");
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND ItemNo = 2 AND Result = 2 AND ResultCode = 'HOLD'").Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND ItemNo = 3 AND Result = 3 AND ResultCode = 'THIEU_HO_TEN'").Should().Be(1);
        Directory.EnumerateFiles(_rig.FileRoot, "*.csv", SearchOption.AllDirectories).Should().ContainSingle("còn HOLD / Lỗi ⇒ giữ tệp tới hết CF-15");
        (await batch.GetBatch(id)).Data!.Items.Single(x => x.ItemNo == 2).HoldContent.Should().Contain("Nguyễn Văn A");
        NoSecretStored();

        foreach (var file in Directory.EnumerateFiles(_rig.FileRoot, "*", SearchOption.AllDirectories))
            File.Delete(file);
        var retry = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-im" }, ReservationBatchPermissions.All);
        retry.Status.Should().BeTrue(retry.Message);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND ItemNo = 3 AND Result = 3 AND ResultCode = 'TEP_DA_XOA'").Should().Be(1, "tệp đã xoá ⇒ Lỗi TEP_DA_XOA, không chạy (R-06-13-25)");
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND ItemNo = 2 AND ResultCode = 'HOLD'").Should().Be(1, "HOLD không chạy lại");
        (await batch.GetBatch(id)).Data!.Items.Single(x => x.ItemNo == 2).HoldContent.Should().Contain("hết hạn lưu");
    }

    [Fact]
    public async Task TepLonHonCf10_ChiaNhieuLoXacDinh_GopMotBang_GuiLaiKhongTaoLoMoi()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        Rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 2 WHERE Id = 1");
        var (r, batch, _, _) = _rig.Request();
        r.Customers.Add(1, 900, "Khách");
        var upload = await batch.UploadGuestImport(reservation, "k.csv", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,", "101,,B,Nam,VN,,,,", "101,,C,Nam,VN,,,,"));
        var command = new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = upload.Data!.FileKey, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-3" };

        var applied = await batch.ApplyGuestImport(command, ReservationBatchPermissions.All);

        applied.Data!.BatchIds.Should().HaveCount(2, "tệp lớn hơn CF-10 dòng tự chia lô (R-06-13-21) — trần CF-10 KHÔNG áp cho lô nhập");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\" WHERE RequestId IN ('im-3', 'im-3#2')").Should().Be(2);
        applied.Data.Items.Select(x => x.ItemNo).Should().Equal(2, 3, 4);
        (await batch.ApplyGuestImport(command, ReservationBatchPermissions.All)).Data!.IsDuplicate.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(2);
    }

    [Fact]
    public async Task TaoLoCon_MotGiaoDich_LoiLoConThu2_KhongDeLaiLoConThu1()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        Rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 1 WHERE Id = 1");
        Rig.Base.SeedRaw("BatchOperation", ("HotelId", 1), ("OperationType", "M05-HOUSEKEEPING_UPDATE"), ("Status", 2), ("RequestId", "im-4#2"), ("CreatedDate", "2026-11-21 00:00:00"));   // chiếm mã lô con 2
        var (r, batch, _, _) = _rig.Request();
        r.Customers.Add(1, 900, "Khách");
        var upload = await batch.UploadGuestImport(reservation, "k.csv", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,", "101,,B,Nam,VN,,,,"));

        var applied = await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = upload.Data!.FileKey, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-4" }, ReservationBatchPermissions.All);

        applied.Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\" WHERE OperationType = 'M06-BATCH_IMPORT_GUESTS'").Should().Be(0, "mọi lô con tạo trong MỘT giao dịch — lỗi lô 2 lùi cả lô 1 (review major 3)");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId NOT IN (SELECT BatchId FROM \"BatchOperation\")").Should().Be(0);
    }

    [Fact]
    public async Task TepCuaDonKhac_KhongXemTruocKhongApDungDuoc()
    {
        var (a, _) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        var (b, _) = Rig.SeedBooking("BK-2026-00002", roomId: Rig.Room102);
        var (_, batch, _, _) = _rig.Request();
        var key = (await batch.UploadGuestImport(a, "k.csv", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,"))).Data!.FileKey;

        (await batch.PreviewGuestImport(new ReservationGuestImportPreviewCommand { ReservationId = b, FileKey = key })).Message.Should().Be(ReservationBatchRules.MsgFileGone);
        (await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = b, FileKey = key, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-5" }, ReservationBatchPermissions.All))
            .Data!.ResultCode.Should().Be(ReservationBatchRules.CodeFileGone, "khoá tệp gắn mã đơn (review minor 9)");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
    }

    /// <summary>Số giấy tờ KHÔNG ở bất kỳ cột chữ nào của bảng lô / nhật ký / CommandRequest (R-06-13-19, R-06-13-26).</summary>
    private void NoSecretStored()
    {
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperation\" WHERE IFNULL(ParamsJson,'') LIKE '%{SecretId}%' OR IFNULL(AcknowledgedWarnings,'') LIKE '%{SecretId}%' OR IFNULL(RequestId,'') LIKE '%{SecretId}%'").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE IFNULL(ResultCode,'') LIKE '%{SecretId}%' OR CAST(TargetId AS TEXT) LIKE '%{SecretId}%'").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE IFNULL(Action,'') LIKE '%{SecretId}%' OR IFNULL(Action,'') LIKE '%Nguyễn Văn A%'").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"CommandRequest\" WHERE IFNULL(ResultJson,'') LIKE '%{SecretId}%'").Should().Be(0);
    }

    public void Dispose() => _rig.Dispose();
}
