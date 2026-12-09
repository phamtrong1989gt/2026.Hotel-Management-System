using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OfficeOpenXml;
using PTCore.Modules.Platform.Application.Excel;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// HÀNH VI nhập khách sau review R3 (A-146): xlsx THẬT dựng bằng EPPlus đọc ô theo GIÁ TRỊ THÔ (ô ngày m/d/yyyy, ô số giấy tờ số nguyên, giờ làm tròn phút), số dạng mũ bị từ chối,
/// «Dòng n» = số dòng của tệp; kho tệp tạm: hết hạn / tác vụ dọn / tệp mốc cũ / tệp mồ côi, xoá tệp cũ của cùng người khi tải mới, trần theo khách sạn; Xem trước kiểm Open + bộ nhớ đệm;
/// Áp dụng tra RequestId trước kiểm Open; lần gửi song song «raced» trả bảng của lô vừa tạo.
/// </summary>
public sealed class ReservationGuestImportFileTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 11, 21, 10, 0, 0);
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    /// <summary>Tệp xlsx thật: dòng 1 tiêu đề chuẩn; <paramref name="fill"/> điền các dòng dữ liệu.</summary>
    private static byte[] Xlsx(Action<ExcelWorksheet> fill)
    {
        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add("DanhSachKhach");
        for (var i = 0; i < ReservationBatchRules.ImportHeaders.Length; i++)
            sheet.Cells[1, i + 1].Value = ReservationBatchRules.ImportHeaders[i];
        fill(sheet);
        return package.GetAsByteArray();
    }

    private static ReservationGuestImportReader Reader() => new(new ExcelImportService(NullLogger<ExcelImportService>.Instance));

    [Fact]
    public async Task Xlsx_ODateVaOSoThat_DocGiaTriTho_SoDongTheoTep()
    {
        var bytes = Xlsx(sheet =>
        {
            sheet.Cells[2, 1].Value = 101d;                               // ô SỐ «101»
            sheet.Cells[2, 1].Style.Numberformat.Format = "0.00";         // chữ hiển thị «101.00»
            sheet.Cells[2, 3].Value = "Nguyễn Văn A";
            sheet.Cells[2, 4].Value = "Nam";
            sheet.Cells[2, 5].Value = "VN";
            sheet.Cells[2, 6].Value = 79188776655d;                       // số giấy tờ là ô SỐ
            sheet.Cells[2, 6].Style.Numberformat.Format = "0.00E+00";     // chữ hiển thị «7.92E+10» — đã mất chữ số
            sheet.Cells[2, 7].Value = 0d;
            sheet.Cells[2, 8].Value = new DateTime(1990, 3, 4);           // ô NGÀY thật 04/03/1990
            sheet.Cells[2, 8].Style.Numberformat.Format = "m/d/yyyy";     // chữ hiển thị «3/4/1990» — đọc chữ sẽ thành 03/04
            sheet.Cells[2, 9].Value = new DateTime(2026, 11, 21, 14, 29, 59, 900);
            sheet.Cells[2, 9].Style.Numberformat.Format = "m/d/yyyy h:mm";
            sheet.Cells[4, 1].Value = "102";                              // dòng 3 trống ⇒ dòng dữ liệu kế là dòng 4 của tệp
            sheet.Cells[4, 3].Value = "Trần Thị B";
            sheet.Cells[4, 6].Value = "079188776655";                     // ô CHỮ giữ số 0 đầu
            sheet.Cells[4, 8].Value = 1990d;                              // ô SỐ thường (không định dạng ngày) ở cột ngày ⇒ giữ chữ, kiểm ô báo sai
        });

        var (lines, error) = await Reader().ReadAsync(bytes, ".xlsx", CancellationToken.None);

        error.Should().BeNull();
        lines.Should().NotBeNull();
        lines!.Select(x => x.RowNo).Should().Equal([2, 4], "RowNo = số dòng Excel hiện (review R3 minor)");
        var first = lines[0];
        first.RoomCode.Should().Be("101", "ô số nguyên ⇒ đủ chữ số, không theo định dạng hiển thị");
        first.IdentificationCard.Should().Be("79188776655", "giá trị thô của ô số, không phải «7.92E+10» (review R3 major 3)");
        first.IdentificationType.Should().Be("0");
        first.Birthday.Should().Be("04/03/1990", "ô ngày thật đọc theo giá trị, không theo chữ m/d/yyyy");
        first.CheckInTime.Should().Be("21/11/2026 14:30", "giờ làm tròn phút");
        lines[1].IdentificationCard.Should().Be("079188776655");
        lines[1].Birthday.Should().Be("1990", "số thường không bị đoán thành ngày sê-ri");
        ReservationBatchRules.ParseDay(first.Birthday).Should().Be(new DateTime(1990, 3, 4));
    }

    [Fact]
    public async Task Xlsx_QuaDichVu_Cmd04NhanNgaySinhVaSoGiayToDung_SoMuBiTuChoi()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00041", roomId: Rig.Room101);
        var (r, batch, _, _) = _rig.Request();
        var bytes = Xlsx(sheet =>
        {
            sheet.Cells[2, 1].Value = "101";
            sheet.Cells[2, 3].Value = "Nguyễn Văn A";
            sheet.Cells[2, 4].Value = "Nam";
            sheet.Cells[2, 5].Value = "VN";
            sheet.Cells[2, 6].Value = 79188776655d;
            sheet.Cells[2, 6].Style.Numberformat.Format = "0.00E+00";
            sheet.Cells[2, 7].Value = "0";
            sheet.Cells[2, 8].Value = new DateTime(1990, 3, 4);
            sheet.Cells[2, 8].Style.Numberformat.Format = "m/d/yyyy";
            sheet.Cells[3, 1].Value = "101";
            sheet.Cells[3, 3].Value = "Lê C";
            sheet.Cells[3, 4].Value = "Nam";
            sheet.Cells[3, 5].Value = "VN";
            sheet.Cells[3, 6].Value = "1.09E+11";                          // CSV / ô chữ đã ở dạng mũ
            sheet.Cells[3, 7].Value = "0";
        });

        var upload = await batch.UploadGuestImport(reservation, "khach.xlsx", bytes);

        upload.Status.Should().BeTrue(upload.Message);
        upload.Data!.Rows.Select(x => x.RowNo).Should().Equal(2, 3);
        upload.Data.Rows[0].Code.Should().BeNull();
        upload.Data.Rows[1].Code.Should().Be(ReservationBatchRules.CodeIdNumberInvalid, "số dạng mũ đã mất chữ số ⇒ dòng Lỗi");
        var probe = r.CustomerCommands.Created.Should().ContainSingle().Subject;
        (probe.Birthday, probe.IdentificationCard).Should().Be((new DateTime(1990, 3, 4), "79188776655"));
    }

    [Fact]
    public async Task Csv_SoDongTheoTep_DongTrongVanTinh()
    {
        var csv = System.Text.Encoding.UTF8.GetBytes(string.Join(",", ReservationBatchRules.ImportHeaders) + "\r\n101,,A,Nam,VN,,,,\r\n\r\n101,,B,Nam,VN,,,,\r\n");

        var (lines, _) = await Reader().ReadAsync(csv, ".csv", CancellationToken.None);

        lines!.Select(x => x.RowNo).Should().Equal([2, 4], "tiêu đề = dòng 1, dòng trống vẫn tính (review R3 minor)");
    }

    [Fact]
    public async Task KhoTep_HetHan_TacVuDon_TepMocCu_TepMoCoi()
    {
        var root = Path.Combine(_rig.FileRoot, "store-a");
        var store = new ReservationGuestImportFileStore(root);
        const string live = "r1-0123456789abcdef0123456789abcdef.csv";
        const string expired = "r1-fedcba9876543210fedcba9876543210.csv";
        (await store.SaveAsync(1, live, [1, 2, 3], Now.AddHours(24), "u7", Now)).Should().BeTrue();
        (await store.SaveAsync(1, expired, [4, 5], Now.AddHours(1), "u7", Now)).Should().BeTrue();
        const string legacy = "r2-00000000000000000000000000000000.csv";
        Directory.CreateDirectory(Path.Combine(root, "1"));
        await File.WriteAllBytesAsync(Path.Combine(root, "1", legacy), [9]);
        await File.WriteAllTextAsync(Path.Combine(root, "1", legacy + ReservationGuestImportFileStore.ExpiresSuffix), Now.AddHours(1).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));   // mốc cũ: chỉ ticks
        var orphan = Path.Combine(root, "1", "r3-11111111111111111111111111111111.csv");
        await File.WriteAllBytesAsync(orphan, [7]);
        File.SetLastWriteTimeUtc(orphan, DateTime.UtcNow.AddHours(-80));

        (await store.ReadAsync(1, expired, Now)).Should().Equal([4, 5]);
        (await store.ReadAsync(1, expired, Now.AddHours(2))).Should().BeNull("quá CF-15 ⇒ coi như đã xoá (TEP_DA_XOA)");
        (await store.ReadAsync(1, legacy, Now.AddHours(2))).Should().BeNull("tệp mốc cũ (chỉ ticks) vẫn đọc được hạn");

        var sweeper = new ReservationGuestImportFileSweeper(store, Options.Create(new ReservationGuestImportFileOptions()), new ServiceCollection().BuildServiceProvider(),
            NullLogger<ReservationGuestImportFileSweeper>.Instance);
        sweeper.SweepOnce(Now.AddHours(2)).Should().Be(3, "tệp hết hạn + tệp mốc cũ hết hạn + tệp mồ côi quá 73 giờ");

        File.Exists(Path.Combine(root, "1", expired)).Should().BeFalse();
        File.Exists(Path.Combine(root, "1", expired + ReservationGuestImportFileStore.ExpiresSuffix)).Should().BeFalse("tệp mốc dọn cùng");
        File.Exists(orphan).Should().BeFalse();
        (await store.ReadAsync(1, live, Now.AddHours(2))).Should().Equal([1, 2, 3], "tệp còn hạn giữ nguyên");
        sweeper.SweepOnce(Now.AddHours(2)).Should().Be(0);
    }

    [Fact]
    public async Task KhoTep_XoaTepCuCungNguoi_GiuTepNguoiKhacVaTepLoDaDung_TranTheoKhachSan()
    {
        var root = Path.Combine(_rig.FileRoot, "store-b");
        var store = new ReservationGuestImportFileStore(root, maxFilesPerHotel: 3);
        const string mineOld = "r5-0123456789abcdef0123456789abcdef.csv";
        const string mineUsed = "r5-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.csv";
        const string theirs = "r5-bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.csv";
        const string otherOrder = "r6-cccccccccccccccccccccccccccccccc.csv";
        (await store.SaveAsync(1, mineOld, [1], Now.AddHours(24), "u7", Now)).Should().BeTrue();
        (await store.SaveAsync(1, mineUsed, [1], Now.AddHours(24), "u7", Now)).Should().BeTrue();
        (await store.SaveAsync(1, theirs, [1], Now.AddHours(24), "u8", Now)).Should().BeTrue();
        (await store.SaveAsync(1, otherOrder, [1], Now.AddHours(24), "u7", Now)).Should().BeFalse("đủ trần 3 tệp còn hạn của khách sạn ⇒ không ghi (review R3 minor)");
        (await store.SaveAsync(2, otherOrder, [1], Now.AddHours(24), "u7", Now)).Should().BeTrue("trần tính THEO khách sạn");

        store.DeleteSuperseded(1, ReservationBatchRules.FileKeyPrefix(5), "u7", [mineUsed]).Should().Be(1);

        (await store.ReadAsync(1, mineOld, Now)).Should().BeNull("tệp cũ của cùng người + cùng đơn chưa áp dụng ⇒ xoá");
        (await store.ReadAsync(1, mineUsed, Now)).Should().NotBeNull("tệp lô đã dùng giữ cho HOLD / Thử lại");
        (await store.ReadAsync(1, theirs, Now)).Should().NotBeNull("tệp của người khác (hộp đang mở nơi khác) không đụng");
        (await store.SaveAsync(1, otherOrder, [1], Now.AddHours(24), "u7", Now)).Should().BeTrue("đã dưới trần");
        (await store.SaveAsync(1, "r6-dddddddddddddddddddddddddddddddd.csv", [1], Now.AddHours(24), "u7", Now.AddHours(25))).Should().BeTrue("tệp hết hạn không tính vào trần");
    }

    [Fact]
    public async Task TaiLenLan2_XoaTepCuCuaHop_GiuTepLoDaApDung()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00042", roomId: Rig.Room101);
        var (r, batch, _, _) = _rig.Request();
        r.Customers.Add(1, 900, "Khách");
        var applied = (await batch.UploadGuestImport(reservation, "a.csv", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,", "101,,,Nam,VN,,,,"))).Data!.FileKey;
        (await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = applied, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-f-1" },
            ReservationBatchPermissions.All)).Status.Should().BeTrue();   // còn dòng Lỗi ⇒ tệp giữ lại cho Thử lại
        var first = (await batch.UploadGuestImport(reservation, "b.csv", ReservationBatchRig.Csv("101,,B,Nam,VN,,,,"))).Data!.FileKey;

        var second = await batch.UploadGuestImport(reservation, "c.csv", ReservationBatchRig.Csv("101,,C,Nam,VN,,,,"));

        second.Status.Should().BeTrue(second.Message);
        Keys().Should().BeEquivalentTo([applied, second.Data!.FileKey], "tải tệp mới xoá tệp cũ của CÙNG hộp chưa áp dụng (review R3 minor), giữ tệp lô đã dùng");
        (await batch.PreviewGuestImport(new ReservationGuestImportPreviewCommand { ReservationId = reservation, FileKey = first })).Message.Should().Be(ReservationBatchRules.MsgFileGone);
    }

    [Fact]
    public async Task XemTruoc_DoiTrangKhongGoiLaiCmd04_DonDaDongThiTuChoi()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00043", roomId: Rig.Room101);
        var (r, batch, _, _) = _rig.Request();
        var upload = await batch.UploadGuestImport(reservation, "k.csv", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,", "101,,B,Nam,VN,,,,"));
        var probes = r.CustomerCommands.Created.Count;
        probes.Should().Be(2);

        var page = await batch.PreviewGuestImport(new ReservationGuestImportPreviewCommand { ReservationId = reservation, FileKey = upload.Data!.FileKey, Level = EReservationBatchRowLevel.Valid });

        page.Data!.FilteredRows.Should().Be(2);
        r.CustomerCommands.Created.Count.Should().Be(probes, "đổi trang / lọc mức dùng bảng đã phân loại, không gọi lại CMD-04 (review R3 minor)");

        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 2 WHERE Id = {reservation}");
        (await batch.PreviewGuestImport(new ReservationGuestImportPreviewCommand { ReservationId = reservation, FileKey = upload.Data.FileKey })).Message
            .Should().Be(ReservationBatchRules.MsgReadOnlyOrder, "Xem trước kiểm đơn còn mở như Tải lên");
    }

    [Fact]
    public async Task ApDung_GuiLaiSauKhiDonDong_VanTraBang_TraRequestIdTruocOpen()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00044", roomId: Rig.Room101);
        var (r, batch, _, _) = _rig.Request();
        r.Customers.Add(1, 900, "Khách");
        var key = (await batch.UploadGuestImport(reservation, "k.csv", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,"))).Data!.FileKey;
        var command = new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = key, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-f-2" };
        (await batch.ApplyGuestImport(command, ReservationBatchPermissions.All)).Status.Should().BeTrue();
        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 2 WHERE Id = {reservation}");

        var again = await batch.ApplyGuestImport(command, ReservationBatchPermissions.All);

        again.Status.Should().BeTrue(again.Message);
        again.Data!.IsDuplicate.Should().BeTrue("gửi lại cùng RequestId tra lô TRƯỚC kiểm đơn còn mở (review R3 minor)");
        (await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = key, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-f-3" },
            ReservationBatchPermissions.All)).Data!.ResultCode.Should().Be("ERR-STATE", "lệnh MỚI trên đơn đã đóng vẫn bị chặn");
    }

    [Fact]
    public async Task ApDung_LanGuiSongSongVuaTaoLo_Raced_TraBangCuaLoDo_KhongTaoLoThuHai()
    {
        var (reservation, _) = Rig.SeedBooking("BK-2026-00045", roomId: Rig.Room101);
        var (r, batch, _, _) = _rig.Request();
        var key = (await batch.UploadGuestImport(reservation, "k.csv", ReservationBatchRig.Csv("101,,A,Nam,VN,,,,"))).Data!.FileKey;
        var fired = false;
        var raced = 0;
        _rig.OnNationalities = () =>
        {
            if (fired)
                return;
            fired = true;   // lần gửi song song tạo lô cùng RequestId ngay sau khi lần này tra «chưa có»
            raced = Rig.Base.SeedRaw("BatchOperation", ("HotelId", 1), ("OperationType", "M06-BATCH_IMPORT_GUESTS"), ("Status", 2), ("RequestId", "im-f-4"), ("ReservationId", reservation),
                ("ExpectedDate", "2026-11-21 00:00:00"), ("ParamsJson", "{\"FileKey\":\"" + key + "\"}"), ("CreatedDate", "2026-11-21 00:00:00"));
            Rig.Base.SeedRaw("BatchOperationItem", ("BatchId", raced), ("ItemNo", 2), ("TargetId", 0), ("Result", 1));
        };

        var applied = await batch.ApplyGuestImport(new ReservationGuestImportApplyCommand { ReservationId = reservation, FileKey = key, DuplicatePolicy = ECustomerDuplicatePolicy.UseExisting, RequestId = "im-f-4" },
            ReservationBatchPermissions.All);

        applied.Status.Should().BeTrue(applied.Message);
        applied.Data!.IsDuplicate.Should().BeTrue("vỡ khoá duy nhất (HotelId, RequestId) ⇒ trả bảng của lô vừa tạo");
        applied.Data.BatchIds.Should().Equal([raced]);
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\" WHERE OperationType = 'M06-BATCH_IMPORT_GUESTS'").Should().Be(1);
        r.CustomerCommands.Created.Should().NotContain(x => x.Mode == ECustomerCommandMode.Apply, "lần này không chạy dòng nào");
    }

    private List<string> Keys()
        => Directory.EnumerateFiles(_rig.FileRoot, "*", SearchOption.AllDirectories).Where(x => !x.EndsWith(ReservationGuestImportFileStore.ExpiresSuffix, StringComparison.Ordinal))
            .Select(Path.GetFileName).Select(x => x!).ToList();

    public void Dispose() => _rig.Dispose();
}
