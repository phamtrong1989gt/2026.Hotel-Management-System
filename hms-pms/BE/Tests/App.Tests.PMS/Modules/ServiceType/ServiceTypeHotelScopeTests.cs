using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using OfficeOpenXml;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using ServiceTypeEntity = App.Modules.PMS.Domain.ServiceType;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Test HÀNH VI NHẮM ĐÍCH của module THEO KHÁCH SẠN (ngoại lệ có chủ đích của quy ước «không viết test hành vi chung», D-32): ba điểm mà H1 có thể bị bỏ lọt — (a) Nhập Excel đi QUA repository có phạm vi nên dòng nhập ghi <c>HotelId</c> của khách sạn của vai trò
/// (tệp không có cột khách sạn); (b) khách sạn A không đọc / sửa / xoá được loại của khách sạn B (A-10); (c) trùng Mã / Tên tính THEO khách sạn (cùng mã ở hai khách sạn được; cùng khách sạn bị chặn, kể cả loại đã Ngừng sử dụng).
/// Chạy dịch vụ THẬT trên <c>OperationalContext</c> thật (SQLite in-memory) — xem <see cref="ServiceTypeRig"/>. Một «request» = một <see cref="ServiceTypeRequest"/> (mỗi request tự ghi nhận vi phạm đầu tiên của nó).
/// </summary>
public sealed class ServiceTypeHotelScopeTests : IDisposable
{
    private readonly ServiceTypeRig _rig = new();

    // EPPlus 8 đòi khai giấy phép trước khi mở workbook — app khai ở MvcServiceExtensions (cùng tên), test tự khai (static, một lần).
    static ServiceTypeHotelScopeTests() => ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Dựng tệp .xlsx đúng cách người dùng điền mẫu: mẫu sinh từ spec + các dòng dữ liệu (theo thứ tự cột của spec) ở dưới dòng chú thích + dòng ví dụ.</summary>
    private MemoryStream ImportFile(ServiceTypeRequest request, params object?[][] rows)
    {
        var spec = request.Import.GetImportSpec();
        using var package = new ExcelPackage(new MemoryStream(new ExcelImportService(Microsoft.Extensions.Logging.Abstractions.NullLogger<ExcelImportService>.Instance).BuildTemplate(spec)));
        var sheet = package.Workbook.Worksheets[0];
        var row = spec.Notes.Count + 1 + 3;   // tiêu đề = Notes + 1; sau đó dòng chú thích + dòng ví dụ của mẫu
        foreach (var values in rows)
        {
            for (var c = 0; c < values.Length; c++) sheet.Cells[row, c + 1].Value = values[c];
            row++;
        }
        return new MemoryStream(package.GetAsByteArray());
    }

    private static readonly object?[][] ThreeRows =
    [
        ["PHONG", "Phong", "Doanh thu", "Có", null, null],               // nhãn · Trạng thái trống ⇒ 1
        ["TIENMAT", "Tien mat", 1, "Không", 0, 1],                        // Bản chất / Loại thanh toán là SỐ (ô số của Excel) — enum nền byte (GAP khung: Enum.IsDefined(Type, int))
        ["COC", "Dat coc", "Payment", "Không", "Đặt cọc", 0],            // tên enum + nhãn
        ["CONGNO", "Cong no", "THANH TOAN", "Khong", "ghi cong no doi tac", 1],   // không dấu / hoa thường
    ];

    // ═══ (a) Nhập Excel đi qua lớp H1 ════════════════════════════════════════════

    /// <summary>
    /// (a) Nhập từ tệp KHÔNG có cột khách sạn: mỗi dòng ghi <c>HotelId</c> = khách sạn của vai trò (khách sạn 1 rồi khách sạn 2 — cùng tệp, cùng mã, hai khách sạn đều nhập được); Trạng thái trống = Sử dụng; bản ghi của khách sạn này không hiện ở khách sạn kia.
    /// Lượt «Kiểm tra» (dryRun) chạy lại tệp ở khách sạn 1 báo trùng Mã / Tên với dữ liệu của CHÍNH khách sạn 1 (không ghi gì).
    /// </summary>
    [Fact]
    public async Task NhapExcel_DongNhapGhiHotelIdCuaVaiTro_CungTepNhapDuocO_HaiKhachSan_VaDryRunBaoTrungTheoKhachSan()
    {
        using var hotel1 = _rig.As(ServiceTypeRig.Dept1);
        var first = await hotel1.Import.ImportAsync(ImportFile(hotel1, ThreeRows), dryRun: false);

        first.Status.Should().BeTrue(first.Message + " " + hotel1.Errors);
        first.Data!.Success.Should().Be(4, string.Join("; ", first.Data.Rows.Where(r => !r.Ok).Select(r => r.Row + ": " + r.Message)));
        _rig.Rows("SELECT Code, HotelId, Nature, RequireRoom, IFNULL(PaymentKind, 'null'), Status FROM ServiceType ORDER BY Code").Should().Equal(
            "COC|1|1|0|1|0",
            "CONGNO|1|1|0|3|1",
            "PHONG|1|0|1|null|1",       // Trạng thái trống ⇒ 1 (DefaultValue của cột)
            "TIENMAT|1|1|0|0|1");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().BeGreaterThan(0, "mỗi dòng nhập đi qua Create nên có nhật ký (A-67)");

        using var hotel2 = _rig.As(ServiceTypeRig.Dept2);
        var second = await hotel2.Import.ImportAsync(ImportFile(hotel2, ThreeRows), dryRun: false);
        second.Data!.Success.Should().Be(4, "cùng Mã / Tên ở KHÁCH SẠN KHÁC không phải trùng: " + string.Join("; ", second.Data.Rows.Where(r => !r.Ok).Select(r => r.Row + ": " + r.Message)));
        _rig.Rows("SELECT HotelId, COUNT(*) FROM ServiceType GROUP BY HotelId ORDER BY HotelId").Should().Equal("1|4", "2|4");

        using var again = _rig.As(ServiceTypeRig.Dept1);
        var dry = await again.Import.ImportAsync(ImportFile(again, ThreeRows[0]), dryRun: true);
        dry.Data!.Failed.Should().Be(1);
        dry.Data.Rows.Single().Message.Should().Contain("đã tồn tại", "lượt «Kiểm tra» báo trùng với dữ liệu CÙNG khách sạn (R85)");
        _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(8, "dryRun không ghi gì");

        // Lượt «Kiểm tra» cũng bắt luật chéo Bản chất ↔ Loại thanh toán (IValidatableObject), ô enum sai và Gắn phòng để trống (bắt buộc chọn).
        var checks = await again.Import.ImportAsync(ImportFile(again,
            ["M1", "Moi 1", "Doanh thu", "Có", "Đặt cọc", 1],      // Doanh thu mà có Loại thanh toán ⇒ thừa
            ["M2", "Moi 2", "Thanh toán", "Không", null, 1],        // Thanh toán mà thiếu Loại thanh toán
            ["M3", "Moi 3", "abc", "Có", null, 1],                  // Bản chất không nhận ra được
            ["M4", "Moi 4", "Thanh toán", "Không", 7, 1],           // Loại thanh toán ngoài 0..3
            ["M5", "Moi 5", "Doanh thu", null, null, 1],            // Gắn phòng để trống
            ["M6", "Moi 6", "Doanh thu", "Có", null, 1]), dryRun: true);   // hợp lệ
        checks.Data!.Rows.Select(r => r.Ok).Should().Equal(false, false, false, false, false, true);
        checks.Data.Rows[0].Message.Should().Contain("Loại thanh toán không hợp lệ");
        checks.Data.Rows[1].Message.Should().Contain("Loại thanh toán không hợp lệ");
        checks.Data.Rows[2].Message.Should().Contain("Bản chất");
        checks.Data.Rows[3].Message.Should().Contain("Loại thanh toán");
        _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(8, "dryRun không ghi gì");

        // Bộ lọc của lưới (SearchBuilder → repository có phạm vi): Bản chất chọn nhiều + hàng chip chỉ đếm khách sạn của vai trò.
        var payments = await again.Repository.SearchPagedAsync(1, 50, SearchBuilder.BuildPredicate<ServiceTypeEntity, ServiceTypeSearchPagedCommand>(new ServiceTypeSearchPagedCommand { Nature = [EServiceTypeNature.Payment] }));
        payments.Data!.Select(x => x.Code).Should().BeEquivalentTo(["COC", "CONGNO", "TIENMAT"], "lọc Bản chất = Thanh toán, chỉ khách sạn 1");
        var chips = await again.Service.Count(new ServiceTypeCountCommand());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(4, "«Tất cả» chỉ đếm khách sạn 1 (không cộng 4 loại của khách sạn 2)");
        chips.Data!.Single(c => c.Status == EFlagStatus.On).Count.Should().Be(3);
        chips.Data!.Single(c => c.Status == EFlagStatus.Off).Count.Should().Be(1, "COC nhập với Trạng thái = 0");
    }

    /// <summary>
    /// Ô Gắn phòng ĐỂ TRỐNG (không điền sẵn, không rơi về «Không»): Nhập Excel từ chối dòng đó với đúng câu của khung «Gắn phòng: bắt buộc» và KHÔNG ghi gì; còn gọi thẳng dịch vụ / hộp Thêm (lệnh để trống) thì câu là
    /// «Gắn phòng không được để trống» đặt dưới ô RequireRoom (R-02-09-9) — hai câu khác nhau vì hai nơi báo khác nhau (khung nhập kiểm ô bắt buộc TRƯỚC khi dựng lệnh; lệnh có <c>[Required]</c>).
    /// </summary>
    [Fact]
    public async Task NhapExcel_GanPhongDeTrong_BiTuChoiVaKhongGhi_CauBaoDungONhapVaODichVu()
    {
        using var request = _rig.As(ServiceTypeRig.Dept1);
        var import = await request.Import.ImportAsync(ImportFile(request, ["M5", "Moi 5", "Doanh thu", null, null, 1]), dryRun: false);

        import.Data!.Failed.Should().Be(1);
        import.Data.Rows.Single().Message.Should().Be("Gắn phòng: bắt buộc", "câu của khung nhập cho ô bắt buộc để trống");
        _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(0, "dòng bị từ chối thì không ghi");

        var direct = await request.Service.Create(new CreateServiceTypeCommand { Code = "M5", Name = "Moi 5", Nature = EServiceTypeNature.Revenue });
        direct.Status.Should().BeFalse();
        direct.Field.Should().Be("RequireRoom");
        direct.Message.Should().Be("Gắn phòng không được để trống");
        _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(0);
    }

    // ═══ (b) Cô lập giữa hai khách sạn ═══════════════════════════════════════════

    /// <summary>
    /// (b) Khách sạn A KHÔNG đọc / sửa / xoá / đếm tham chiếu được loại của khách sạn B: hàm THEO ID ghi <c>HotelAccessDeniedException</c> vào ngữ cảnh khách sạn (⇒ <c>HotelScopeViolationFilter</c> trả 403 dù dịch vụ bắt ngoại lệ), dữ liệu của B nguyên vẹn;
    /// hàm LÔ (BatchDelete) không thấy Id của B ⇒ NOT_FOUND, không xoá; CountReferencesBatch đọc THEO ID ⇒ 403 fail-closed, không trả một phần (thống nhất với RoomType #10 — A-140 C8, decisions #18).
    /// </summary>
    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDuocLoaiCuaKhachSanB_BanGhiCuaBNguyenVen()
    {
        using var b = _rig.As(ServiceTypeRig.Dept2);
        var idB = await b.CreateAsync(ServiceTypeRequest.Revenue("PHONG", "Phong"));
        _rig.AddService(ServiceTypeRig.Hotel2, idB, "DV1");

        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var read = await a.Service.GetById(idB);
            read.Status.Should().BeFalse();
            a.HotelCtx.Violation.Should().BeOfType<HotelAccessDeniedException>("GetById theo Id của khách sạn khác ⇒ 403, không phải «không tồn tại»");
        }

        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await a.EditStamped(new EditServiceTypeCommand { Id = idB, Code = "HACK", Name = "Hack", Nature = EServiceTypeNature.Revenue, RequireRoom = true, Status = true });
            edit.Status.Should().BeFalse();
            a.HotelCtx.Violation.Should().BeOfType<HotelAccessDeniedException>();
        }

        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var delete = await a.Service.Delete(idB);
            delete.Status.Should().BeFalse();
            a.HotelCtx.Violation.Should().BeOfType<HotelAccessDeniedException>();
        }

        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var counts = await a.Service.CountReferences(idB);
            counts.Status.Should().BeFalse("không lộ số dịch vụ của khách sạn khác");
            a.HotelCtx.Violation.Should().BeOfType<HotelAccessDeniedException>();
        }

        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var batch = await a.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [idB], ConfirmIrreversible = true });
            batch.Data!.SuccessCount.Should().Be(0);
            batch.Data.Failed.Should().ContainSingle(f => f.Id == idB && f.Code == "NOT_FOUND", "BatchActionExecutor nạp qua context có phạm vi ⇒ không thấy bản ghi của B");
            a.HotelCtx.Violation.Should().BeNull("lô chỉ LỌC, không ghi vi phạm");

        }

        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var own = await a.CreateAsync(ServiceTypeRequest.Revenue("RIENG", "Rieng A"));
            var refs = await a.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, idB] });
            refs.Status.Should().BeFalse("có Id của khách sạn khác ⇒ 403, không lộ số dịch vụ của B");
            refs.Data.Should().BeNull("không trả một phần");
            a.HotelCtx.Violation.Should().BeOfType<HotelAccessDeniedException>();
        }

        _rig.Rows("SELECT Code, Name, HotelId, Status FROM ServiceType WHERE HotelId = 2").Should().Equal("PHONG|Phong|2|1");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%HACK%'").Should().Be(0);
    }

    // ═══ (c) Trùng Mã / Tên theo khách sạn ═══════════════════════════════════════

    /// <summary>
    /// (c) Cùng Mã / Tên ở HAI khách sạn được; cùng khách sạn bị chặn — không phân biệt hoa thường, kể cả loại đã Ngừng sử dụng — với lỗi đặt dưới đúng ô (Code / Name); Sửa loại trừ chính nó; đã XOÁ thật thì dùng lại được (R-02-09-4/5/6/7).
    /// </summary>
    [Fact]
    public async Task TrungMaTen_TheoKhachSan_CungMaOHaiKhachSanDuoc_CungKhachSanBiChan_ChiXoaThatMoiDungLai()
    {
        using var hotel1 = _rig.As(ServiceTypeRig.Dept1);
        var id1 = await hotel1.CreateAsync(ServiceTypeRequest.Revenue("PHONG", "Phong"));

        using (var hotel2 = _rig.As(ServiceTypeRig.Dept2))
            await hotel2.CreateAsync(ServiceTypeRequest.Revenue("PHONG", "Phong"));   // cùng Mã + Tên ở khách sạn 2: hợp lệ
        _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(2);

        using (var again = _rig.As(ServiceTypeRig.Dept1))
        {
            var dupCode = await again.Service.Create(ServiceTypeRequest.Revenue("phong", "Ten khac"));   // không phân biệt hoa thường
            dupCode.Status.Should().BeFalse();
            dupCode.Field.Should().Be("Code");
            dupCode.Message.Should().Contain("đã tồn tại");

            var dupName = await again.Service.Create(ServiceTypeRequest.Revenue("MA_KHAC", "PHONG"));
            dupName.Status.Should().BeFalse();
            dupName.Field.Should().Be("Name");
        }

        // Ngừng sử dụng KHÔNG giải phóng Mã (R-02-09-6).
        using (var deactivate = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await deactivate.UnchangedEditAsync(id1);
            edit.Status = false;
            (await deactivate.EditStamped(edit)).Status.Should().BeTrue("chưa có dịch vụ nào ⇒ ngừng sử dụng được");
        }
        using (var blocked = _rig.As(ServiceTypeRig.Dept1))
            (await blocked.Service.Create(ServiceTypeRequest.Revenue("PHONG", "Ten moi"))).Field.Should().Be("Code", "loại đã Ngừng sử dụng vẫn giữ Mã");

        // Sửa loại trừ chính bản ghi (đổi Tên, giữ Mã) → được.
        using (var rename = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await rename.UnchangedEditAsync(id1);
            edit.Name = "Phong doi ten";
            (await rename.EditStamped(edit)).Status.Should().BeTrue("kiểm trùng loại trừ chính bản ghi đang sửa");
        }

        // Xoá THẬT rồi dùng lại Mã.
        using (var delete = _rig.As(ServiceTypeRig.Dept1))
            (await delete.Service.Delete(id1)).Status.Should().BeTrue();
        using (var reuse = _rig.As(ServiceTypeRig.Dept1))
            (await reuse.Service.Create(ServiceTypeRequest.Revenue("PHONG", "Phong"))).Status.Should().BeTrue("đã xoá thật ⇒ dùng lại được Mã / Tên");
    }
}
