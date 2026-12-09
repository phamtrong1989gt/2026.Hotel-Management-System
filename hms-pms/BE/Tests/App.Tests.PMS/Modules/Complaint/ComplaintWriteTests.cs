using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Hành vi K51 Ghi · Sửa · Phân công · K52 · K53 · K54 (F-13-01 / F-13-03; A-116 DEV CHỐT 8): chuyển trạng thái Chưa xử lý → Đang xử lý → Đã xử lý xong → mở lại, sửa chỉ khi chưa xong, cảnh báo trùng mềm, RequestId / ERR-DUP / ERR-STATE, IDOR khách sạn khác.
/// </summary>
public sealed class ComplaintWriteTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Ghi_DienRoomIdDateSystem_TrangThaiMo_NhatKyKhongChepMoTa_LuuRequestId()
    {
        var request = _rig.Request();
        var response = await request.Service.Create(_rig.Create("c1", reservationRoom: _rig.ReservationRoom, description: "  Khách 0901234567 phàn nàn  "));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var id = response.Data.ComplaintId;
        _rig.Base.Rows($"SELECT HotelId, ReservationId, ReservationRoomId, RoomId, Status, Description, DateSystem IS NOT NULL, AssignedUserId IS NULL, TransactionId IS NULL, CreatedUser FROM \"Complaint\" WHERE Id = {id}")
            .Should().Equal($"1|{_rig.Reservation}|{_rig.ReservationRoom}|{_rig.RoomId}|0|Khách 0901234567 phàn nàn|1|1|1|{ComplaintRig.Owner}");
        _rig.Requests("OK").Should().Be(1);
        var log = _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");
        log.Should().Contain(x => x.StartsWith("CreateComplaint"));
        log.Should().NotContain(x => x.Contains("0901234567"), "R-13-01-27: không chép mô tả vào nhật ký");
    }

    [Fact]
    public async Task Ghi_GuiLaiCungRequestId_ErrDup_KhongGhiLanHai()
    {
        await _rig.Request().Service.Create(_rig.Create("dup"));
        var again = await _rig.Request().Service.Create(_rig.Create("dup", description: "khác"));

        again.Status.Should().BeTrue();
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(1);
    }

    [Fact]
    public async Task Ghi_TrungLoaiChuaXong_CanhBaoMem_KhongLuuRequestId_VanGhiThiGhi()
    {
        var (first, _) = await _rig.CreateAsync("a1");
        var warn = await _rig.Request().Service.Create(_rig.Create("a2"));

        warn.Status.Should().BeFalse();
        warn.Data.ResultCode.Should().Be("COMPLAINT_DUPLICATE");
        warn.Data.DuplicateComplaintId.Should().Be(first);
        warn.Message.Should().Be($"Đơn này đã có khiếu nại cùng loại chưa xử lý xong: mã {first}");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'a2'").Should().Be(0, "cảnh báo KHÔNG lưu theo RequestId");

        var forced = await _rig.Request().Service.Create(_rig.Create("a2", confirm: true));
        forced.Status.Should().BeTrue(forced.Message);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(2);

        var otherCategory = await _rig.Request().Service.Create(_rig.Create("a3", category: _rig.Category2));
        otherCategory.Status.Should().BeTrue("khác loại thì không cảnh báo");
    }

    [Fact]
    public async Task Ghi_TrungLoaiDaXong_KhongCanhBao()
    {
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, status: 1);
        var response = await _rig.Request().Service.Create(_rig.Create("r1"));
        response.Status.Should().BeTrue(response.Message);
    }

    [Theory]
    [InlineData(null, "Bạn chưa nhập mô tả khiếu nại")]
    [InlineData("   ", "Bạn chưa nhập mô tả khiếu nại")]
    public async Task Ghi_MoTaTrong_TuChoiTheoO(string? description, string message)
    {
        var response = await _rig.Request().Service.Create(_rig.Create("d1", description: description));
        response.Status.Should().BeFalse();
        response.Field.Should().Be("Description");
        response.Message.Should().Be(message);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(0);
    }

    [Fact]
    public async Task Ghi_MoTa2000SauKhiCat_Duoc_2001_TuChoi()
    {
        (await _rig.Request().Service.Create(_rig.Create("l1", description: "  " + new string('a', 2000) + "  "))).Status.Should().BeTrue();
        var tooLong = await _rig.Request().Service.Create(_rig.Create("l2", category: _rig.Category2, description: new string('b', 2001)));
        tooLong.Status.Should().BeFalse();
        tooLong.Message.Should().Be("Mô tả không quá 2000 ký tự");
    }

    [Fact]
    public async Task Ghi_MucDoNgoaiMien_LoaiNgung_PhongDonKhacDon_TuChoi()
    {
        var severity = await _rig.Request().Service.Create(_rig.Create("s1", severity: (EComplaintSeverity)7));
        severity.Data.ResultCode.Should().Be("SEVERITY_INVALID");

        var inactive = await _rig.Request().Service.Create(_rig.Create("s2", category: _rig.InactiveCategory));
        inactive.Data.ResultCode.Should().Be("CATEGORY_INACTIVE");
        inactive.Message.Should().Be("Loại khiếu nại không còn được sử dụng");

        var otherHotelCategory = await _rig.Request().Service.Create(_rig.Create("s3", category: _rig.OtherHotelCategory));
        otherHotelCategory.Status.Should().BeFalse("loại của khách sạn khác không dùng được (A-97)");

        var room = _rig.Folio.SeedRoom(_rig.Folio.SeedOtherBooking(1, "BK-X").Reservation);
        var mismatch = await _rig.Request().Service.Create(_rig.Create("s4", reservationRoom: room));
        mismatch.Data.ResultCode.Should().Be("RESERVATION_ROOM_MISMATCH");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(0);
    }

    [Fact]
    public async Task Ghi_ChuaCoLoaiDangSuDung_NoActiveCategory()
    {
        _rig.Base.Execute("UPDATE \"ComplaintCategory\" SET Status = 0 WHERE HotelId = 1");
        var response = await _rig.Request().Service.Create(_rig.Create("n1"));
        response.Data.ResultCode.Should().Be("NO_ACTIVE_CATEGORY");
        response.Message.Should().Be("Chưa có loại khiếu nại đang sử dụng, hãy thêm loại ở danh mục Loại khiếu nại trước");
    }

    [Fact]
    public async Task Ghi_DonKhachSanKhac_KhongGhi()
    {
        var response = await _rig.Request().Service.Create(_rig.Create("h1", reservation: _rig.OtherReservation));
        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(0);
    }

    [Fact]
    public async Task VongDoi_PhanCong_BatDau_XongVoiCachXuLy_MoLai_GiuNguoiPhuTrach()
    {
        var (id, stamp) = await _rig.CreateAsync("v1");

        var start = await _rig.Request().Service.Start(State(id, EComplaintStatus.Open, stamp, "v2"));
        start.Data.ResultCode.Should().Be("NOT_ASSIGNED");
        start.Message.Should().Be("Chưa có người phụ trách, hãy phân công trước");

        var assign = await _rig.Request().Service.Assign(new AssignComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, AssignedUserId = ComplaintRig.Manager, RequestId = "v3" });
        assign.Status.Should().BeTrue(assign.Message);
        assign.Data.Status.Should().Be(EComplaintStatus.Open, "phân công KHÔNG đổi trạng thái");

        var started = await _rig.Request().Service.Start(State(id, EComplaintStatus.Open, assign.Data.UpdatedDate!.Value, "v4"));
        started.Status.Should().BeTrue(started.Message);
        started.Data.Status.Should().Be(EComplaintStatus.InProgress);

        var resolved = await _rig.Request().Service.Resolve(new ResolveComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.InProgress, ExpectedUpdatedDate = started.Data.UpdatedDate, ResolvedNote = "  Xin lỗi, tặng bữa sáng ", RequestId = "v5" });
        resolved.Status.Should().BeTrue(resolved.Message);
        _rig.Base.Rows($"SELECT Status, ResolvedNote, ResolvedDate IS NOT NULL, AssignedUserId FROM \"Complaint\" WHERE Id = {id}").Should().Equal($"1|Xin lỗi, tặng bữa sáng|1|{ComplaintRig.Manager}");

        var reopened = await _rig.Request().Service.Reopen(new ReopenComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Resolved, ExpectedUpdatedDate = resolved.Data.UpdatedDate, Reason = "Khách phản hồi lại", RequestId = "v6" });
        reopened.Status.Should().BeTrue(reopened.Message);
        _rig.Base.Rows($"SELECT Status, ResolvedNote IS NULL, ResolvedDate IS NULL, AssignedUserId FROM \"Complaint\" WHERE Id = {id}").Should().Equal($"0|1|1|{ComplaintRig.Manager}");
        var log = _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");
        log.Should().Contain(x => x.StartsWith("StartComplaint")).And.Contain(x => x.StartsWith("ResolveComplaint")).And.Contain(x => x.StartsWith("ReopenComplaint"));
        log.Should().Contain("ResolvedNote: đã đổi").And.NotContain(x => x.Contains("tặng bữa sáng"), "R-13-03-20: không chép cách xử lý");
    }

    [Fact]
    public async Task BatDau_KhiDaDangXuLy_ErrState_LuuRequestId_GuiLaiCungMa_TraDungCauCu()
    {
        var (id, stamp) = await _rig.CreateAsync("e1");
        var assign = await _rig.Request().Service.Assign(new AssignComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, AssignedUserId = ComplaintRig.Owner, RequestId = "e2" });
        await _rig.Request().Service.Start(State(id, EComplaintStatus.Open, assign.Data.UpdatedDate!.Value, "e3"));

        var stale = await _rig.Request().Service.Start(State(id, EComplaintStatus.Open, assign.Data.UpdatedDate!.Value, "e4"));
        stale.Status.Should().BeFalse();
        stale.Data.ResultCode.Should().Be("ERR-STATE");
        stale.Message.Should().Be("Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại.");
        _rig.Base.Rows("SELECT ResultCode FROM \"CommandRequest\" WHERE RequestId = 'e4'").Should().Equal("ERR-STATE");

        var replay = await _rig.Request().Service.Start(State(id, EComplaintStatus.InProgress, DateTime.MinValue, "e4"));
        replay.Data.ResultCode.Should().Be("ERR-STATE", "tra RequestId TRƯỚC khi so trạng thái");
    }

    [Fact]
    public async Task PhanCong_TrongKhiDangXuLy_BatBuoc_NguoiDungKhoa_KhongHopLe()
    {
        var (id, stamp) = await _rig.CreateAsync("p1");
        var locked = await _rig.Request().Service.Assign(new AssignComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, AssignedUserId = ComplaintRig.Locked, RequestId = "p2" });
        locked.Data.ResultCode.Should().Be("ASSIGNEE_INVALID");
        locked.Message.Should().Be("Người phụ trách không hợp lệ");

        var assign = await _rig.Request().Service.Assign(new AssignComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, AssignedUserId = ComplaintRig.Owner, RequestId = "p3" });
        var started = await _rig.Request().Service.Start(State(id, EComplaintStatus.Open, assign.Data.UpdatedDate!.Value, "p4"));
        var clear = await _rig.Request().Service.Assign(new AssignComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.InProgress, ExpectedUpdatedDate = started.Data.UpdatedDate, AssignedUserId = null, RequestId = "p5" });
        clear.Data.ResultCode.Should().Be("ASSIGNEE_REQUIRED");
    }

    [Fact]
    public async Task DaXong_KhachDaAnDanh_CheMoTaVaCachXuLy()
    {
        var (id, stamp) = await _rig.CreateAsync("m1");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererFullName = 'ĐÃ ẨN DANH' WHERE Id = {_rig.Reservation}");

        var detail = await _rig.Request().Service.GetById(id);
        detail.Data.IsAnonymized.Should().BeTrue("hộp Đã xử lý xong hiện dòng nhắc (R-13-03-13)");
        var resolved = await _rig.Request().Service.Resolve(new ResolveComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, ResolvedNote = "Gọi lại cho khách", RequestId = "m2" });

        resolved.Status.Should().BeTrue(resolved.Message);
        _rig.Base.Rows($"SELECT Description, ResolvedNote FROM \"Complaint\" WHERE Id = {id}").Should().Equal("ĐÃ ẨN DANH|ĐÃ ẨN DANH");
    }

    [Fact]
    public async Task DaXong_ThieuCachXuLy_TuChoiTheoO_KhongDoiTrangThai()
    {
        var (id, stamp) = await _rig.CreateAsync("q1");
        var response = await _rig.Request().Service.Resolve(new ResolveComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, ResolvedNote = " ", RequestId = "q2" });
        response.Field.Should().Be("ResolvedNote");
        response.Message.Should().Be("Bạn chưa nhập cách xử lý");
        (await _rig.StateAsync(id)).Status.Should().Be(EComplaintStatus.Open);
    }

    [Fact]
    public async Task Sua_DoiLoaiMucDoMoTa_NhatKyTungTruong_MoTaChiGhiDaDoi()
    {
        var (id, stamp) = await _rig.CreateAsync("u1", reservationRoom: _rig.ReservationRoom);
        var response = await _rig.Request().Service.Edit(Edit(id, EComplaintStatus.Open, stamp, "u2", category: _rig.Category2, severity: EComplaintSeverity.High, description: "Mô tả mới bí mật", reservationRoom: _rig.ReservationRoom));

        response.Status.Should().BeTrue(response.Message);
        _rig.Base.Rows($"SELECT ComplaintCategoryId, Severity, Description, UpdatedUser FROM \"Complaint\" WHERE Id = {id}").Should().Equal($"{_rig.Category2}|2|Mô tả mới bí mật|{ComplaintRig.Owner}");
        var log = _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");
        log.Should().Contain($"ComplaintCategoryId: {_rig.Category} → {_rig.Category2}").And.Contain("Severity: 1 → 2").And.Contain("Description: đã đổi");
        log.Should().NotContain(x => x.Contains("bí mật"));
    }

    [Fact]
    public async Task Sua_KhiDaXong_ErrState_KhiMocCu_ErrState()
    {
        var (id, stamp) = await _rig.CreateAsync("w1");
        var resolved = await _rig.Request().Service.Resolve(new ResolveComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, ResolvedNote = "Xong", RequestId = "w2" });

        var closed = await _rig.Request().Service.Edit(Edit(id, EComplaintStatus.Resolved, resolved.Data.UpdatedDate!.Value, "w3"));
        closed.Data.ResultCode.Should().Be("ERR-STATE", "R-13-01-17: khiếu nại Resolved không sửa");

        var stale = await _rig.Request().Service.Edit(Edit(id, EComplaintStatus.Open, stamp, "w4"));
        stale.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Base.Rows($"SELECT Description FROM \"Complaint\" WHERE Id = {id}").Should().Equal("Phòng ồn");
    }

    [Fact]
    public async Task HaiNguoiCungSua_CungMoc_MotNguoiThanhCong_NguoiSauErrState()
    {
        var (id, stamp) = await _rig.CreateAsync("cc1");
        var first = await _rig.Request().Service.Edit(Edit(id, EComplaintStatus.Open, stamp, "cc2", description: "Bản của người thứ nhất"));
        var second = await _rig.Request(ComplaintRig.Manager).Service.Edit(Edit(id, EComplaintStatus.Open, stamp, "cc3", description: "Bản của người thứ hai"));

        first.Status.Should().BeTrue(first.Message);
        second.Data.ResultCode.Should().Be("ERR-STATE", "R-13-01-19: cùng trạng thái nhưng mốc UpdatedDate đã đổi");
        _rig.Base.Rows($"SELECT Description FROM \"Complaint\" WHERE Id = {id}").Should().Equal("Bản của người thứ nhất");
    }

    [Fact]
    public async Task Sua_DoiDon_KhiDaGanGiaoDich_ComplaintLinked_KhiChuaGan_DatPhongDonTrong()
    {
        var (otherOrder, _) = _rig.Folio.SeedOtherBooking(1, "BK-2");
        var (id, stamp) = await _rig.CreateAsync("x1", reservationRoom: _rig.ReservationRoom);

        var moved = await _rig.Request().Service.Edit(Edit(id, EComplaintStatus.Open, stamp, "x2", reservation: otherOrder, reservationRoom: _rig.ReservationRoom));
        moved.Status.Should().BeTrue(moved.Message);
        _rig.Base.Rows($"SELECT ReservationId, ReservationRoomId IS NULL, RoomId IS NULL FROM \"Complaint\" WHERE Id = {id}").Should().ContainSingle().Which.Should().Be($"{otherOrder}|1|1", "R-13-01-18: phòng-đơn cũ không thuộc đơn mới ⇒ trống");

        var tx = _rig.Folio.SeedTransaction(otherOrder, null, _rig.CompensationService, -10_000m, bindingCode: "COMPENSATION");
        _rig.Base.Execute($"UPDATE \"Complaint\" SET TransactionId = {tx} WHERE Id = {id}");
        var state = await _rig.StateAsync(id);
        var linked = await _rig.Request().Service.Edit(Edit(id, state.Status, state.Stamp, "x3", reservation: _rig.Reservation));
        linked.Data.ResultCode.Should().Be("COMPLAINT_LINKED");
    }

    [Fact]
    public async Task KhachSanKhac_KhongDoc_KhongSua()
    {
        var foreign = _rig.SeedComplaint(2, _rig.OtherReservation, _rig.OtherHotelCategory);
        var read = await _rig.Request().Service.GetById(foreign);
        read.Status.Should().BeFalse();
        read.Message.Should().Be("Dữ liệu không tồn tại");

        var edit = await _rig.Request().Service.Edit(Edit(foreign, EComplaintStatus.Open, new DateTime(2026, 1, 1), "f1"));
        edit.Status.Should().BeFalse();
        edit.Data.ResultCode.Should().BeOneOf("HOTEL_MISMATCH", "NOT_FOUND");
        _rig.Base.Rows($"SELECT Description FROM \"Complaint\" WHERE Id = {foreign}").Should().Equal("Mô tả");

        var other = await _rig.Request(departmentId: RoomServiceRig.Dept2).Service.GetById(foreign);
        other.Status.Should().BeTrue("khách sạn 2 đọc được khiếu nại của mình");
    }

    private static ComplaintStateCommand State(int id, EComplaintStatus status, DateTime stamp, string requestId) => new() { Id = id, ExpectedStatus = status, ExpectedUpdatedDate = stamp, RequestId = requestId };

    private EditComplaintCommand Edit(int id, EComplaintStatus status, DateTime stamp, string requestId, int? category = null, EComplaintSeverity severity = EComplaintSeverity.Medium, string description = "Phòng ồn", int? reservation = null, int? reservationRoom = null) => new()
    {
        Id = id, ExpectedStatus = status, ExpectedUpdatedDate = stamp, ReservationId = reservation ?? _rig.Reservation, ReservationRoomId = reservationRoom, ComplaintCategoryId = category ?? _rig.Category,
        Severity = severity, Description = description, RequestId = requestId,
    };
}
