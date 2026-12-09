using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using Newtonsoft.Json;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (h) XUẤT EXCEL có cột tra cứu (lessons #11) + LỆNH nối dây (lessons #13): dịch vụ cài <c>IExportRowsEnricher&lt;RoomDTO&gt;</c> điền tên khu vực / tầng / loại phòng CHỈ trong khách sạn của vai trò;
/// lệnh Sửa thiếu / <c>null</c> Trạng thái / khoá ngoại / Thứ tự bị từ chối đúng trường (không lặng lẽ thành mặc định); Mã cắt khoảng trắng; lệnh KHÔNG mang <c>HotelId</c> và ba cột buồng phòng; lệnh dải giới hạn 1000.
/// </summary>
public sealed class RoomExportEnrichAndBindingTests : IDisposable
{
    private static readonly JsonSerializerSettings MvcJson = new()
    {
        ContractResolver = new NonNullableDefaultsContractResolver(),
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Local,
    };

    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static List<ValidationResult> Validate(object command)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true);
        return errors;
    }

    [Fact]
    public async Task XuatDongDaChon_DienTenKhuVucTangLoaiPhong_ChiTrongKhachSanCuaVaiTro()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var request = _rig.Request(RoomServiceRig.Dept1);
        (request.Service is IExportRowsEnricher<RoomDTO>).Should().BeTrue("RoomService phải cài IExportRowsEnricher<RoomDTO> (lessons #11)");

        var rows = new List<RoomDTO>
        {
            new() { Id = 1, Code = "101", ZoneId = zoneA, FloorId = floorA, RoomTypeId = typeA },
            new() { Id = 2, Code = "201", ZoneId = zoneB, FloorId = floorB, RoomTypeId = typeB },
        };
        await request.Service.EnrichExportRowsAsync(rows);

        (rows[0].ZoneName, rows[0].FloorName, rows[0].RoomTypeName).Should().Be(("Khu A", "Tang A", "Loai A"));
        (rows[1].ZoneName, rows[1].FloorName, rows[1].RoomTypeName).Should().Be(("", "", ""), "tên của khách sạn khác KHÔNG bị lộ qua tệp xuất");
    }

    [Fact]
    public void LenhSua_ThieuHoacNullTrangThaiKhoaNgoaiThuTu_BiTuChoiDungTruong_MaCatKhoangTrang_KhongMangHotelIdVaCotBuongPhong()
    {
        var noStatus = JsonConvert.DeserializeObject<EditRoomCommand>("""{"id":1,"zoneId":2,"floorId":3,"roomTypeId":4,"code":"101","order":1}""", MvcJson)!;
        noStatus.Status.Should().BeNull("KHÔNG lặng lẽ thành true / false (lessons #13)");
        Validate(noStatus).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditRoomCommand.Status)) && e.ErrorMessage == "Trạng thái không được để trống");

        var noFloor = JsonConvert.DeserializeObject<EditRoomCommand>("""{"id":1,"zoneId":2,"roomTypeId":4,"code":"101","order":1,"status":true}""", MvcJson)!;
        noFloor.FloorId.Should().BeNull("KHÔNG lặng lẽ thành tầng 0");
        Validate(noFloor).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditRoomCommand.FloorId)));

        var badOrder = JsonConvert.DeserializeObject<EditRoomCommand>("""{"id":1,"zoneId":2,"floorId":3,"roomTypeId":4,"code":"101","order":10000,"status":true}""", MvcJson)!;
        Validate(badOrder).Should().ContainSingle(e => e.ErrorMessage == "Thứ tự phải là số nguyên từ 0 đến 9999");

        var full = JsonConvert.DeserializeObject<EditRoomCommand>("""{"id":5,"hotelId":9,"housekeepingStatus":3,"zoneId":2,"floorId":3,"roomTypeId":4,"code":"  201 ","order":0,"status":false,"expectedUpdatedDate":"2026-12-01T08:00:00"}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Code, full.Order, full.Status, full.ConfirmWarnings).Should().Be(("201", 0, false, (bool?)null), "Mã cắt khoảng trắng; false và 0 giữ nguyên; ConfirmWarnings vắng = chưa xác nhận");
        typeof(EditRoomCommand).GetProperty("HotelId").Should().BeNull("HotelId do máy chủ suy từ vai trò (A-83)");
        typeof(EditRoomCommand).GetProperty("HousekeepingStatus").Should().BeNull("ba cột buồng phòng do MOD-05 ghi (R-02-05-7)");
        typeof(CreateRoomCommand).GetProperty("HousekeepingStatus").Should().BeNull();

        // Khoá lạc quan (review Room 2026-12-02): thiếu mốc bị chặn ở bind, KHÔNG lặng lẽ bỏ qua kiểm mốc.
        var noStamp = JsonConvert.DeserializeObject<EditRoomCommand>("""{"id":5,"zoneId":2,"floorId":3,"roomTypeId":4,"code":"201","order":0,"status":false}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        Validate(noStamp).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditRoomCommand.ExpectedUpdatedDate)) && e.ErrorMessage == CatalogEditStamp.ExpectedRequiredMessage);

        // decisions #29 (chốt 2026-12-02): lệnh Thêm KHÔNG nhận Status — phòng mới luôn Sử dụng; JSON có "status": false bị bỏ qua.
        typeof(CreateRoomCommand).GetProperty("Status").Should().BeNull("phòng mới luôn Sử dụng (R-02-05-7); phòng Ngừng chỉ có qua Sửa / hàng loạt");
        var create = JsonConvert.DeserializeObject<CreateRoomCommand>("""{"code":"101","status":false}""", MvcJson)!;
        Validate(create).Select(e => e.MemberNames.Single()).Should().BeEquivalentTo([nameof(CreateRoomCommand.ZoneId), nameof(CreateRoomCommand.FloorId), nameof(CreateRoomCommand.RoomTypeId), nameof(CreateRoomCommand.Order)]);

        var outOfEnum = JsonConvert.DeserializeObject<RoomGateCheckCommand>("""{"roomIds":[1],"kind":7}""", MvcJson)!;
        Validate(outOfEnum).Should().ContainSingle(e => e.MemberNames.Contains(nameof(RoomGateCheckCommand.Kind)) && e.ErrorMessage == "Loại thay đổi không hợp lệ", "Kind ngoài {0, 1} bị chặn bởi [EnumDataType], KHÔNG đến được cổng");
        Validate(JsonConvert.DeserializeObject<RoomGateCheckCommand>("""{"roomIds":[1],"kind":1}""", MvcJson)!).Should().BeEmpty();

        Validate(new RoomRangeCommand { ZoneId = 1, FloorId = 1, RoomTypeId = 1, StartNumber = 0, Count = 1001, Step = 1, Digits = 3 })
            .Should().ContainSingle(e => e.ErrorMessage == "Tối đa 1000 phòng mỗi lần");
        Validate(new RoomRangeCommand { ZoneId = 1, FloorId = 1, RoomTypeId = 1, StartNumber = 0, Count = 1000, Step = 1, Digits = 3, Prefix = new string('x', 41) })
            .Should().ContainSingle(e => e.MemberNames.Contains("Prefix"));
    }

    /// <summary>Lô Đổi loại phòng / Gán ghi chú: thiếu giá trị ⇒ bị chặn ở bind (<c>int?</c> + [Required], lessons #13) với câu của ô; có giá trị ⇒ qua.</summary>
    [Fact]
    public void LenhLo_DoiLoaiVaGanGhiChu_ThieuGiaTriBiChanOBind()
    {
        var noType = JsonConvert.DeserializeObject<RoomBatchChangeTypeRequest>("""{"selectedIds":[1,2]}""", MvcJson)!;
        noType.RoomTypeId.Should().BeNull("KHÔNG lặng lẽ thành loại phòng 0");
        Validate(noType).Should().ContainSingle(e => e.MemberNames.Contains(nameof(RoomBatchChangeTypeRequest.RoomTypeId)) && e.ErrorMessage == "Loại phòng không được để trống");
        Validate(JsonConvert.DeserializeObject<RoomBatchChangeTypeRequest>("""{"selectedIds":[1],"roomTypeId":4}""", MvcJson)!).Should().BeEmpty();

        var noNote = JsonConvert.DeserializeObject<RoomBatchAssignNoteRequest>("""{"selectedIds":[1,2]}""", MvcJson)!;
        noNote.AdvancedNoteId.Should().BeNull();
        Validate(noNote).Should().ContainSingle(e => e.MemberNames.Contains(nameof(RoomBatchAssignNoteRequest.AdvancedNoteId)) && e.ErrorMessage == "Ghi chú không được để trống");
        Validate(JsonConvert.DeserializeObject<RoomBatchAssignNoteRequest>("""{"selectedIds":[1],"advancedNoteId":9}""", MvcJson)!).Should().BeEmpty();
    }

    [Fact]
    public void AnhXa_RoomSangDto_GiuTronCacCot_KhongGhiDeCotBuongPhongTuLenh()
    {
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var dto = mapper.Map<RoomDTO>(new App.Modules.PMS.Domain.Room { Id = 3, HotelId = 2, ZoneId = 4, FloorId = 5, RoomTypeId = 6, Code = "301", Order = 8, Status = false, HousekeepingStatus = App.Modules.PMS.Domain.EHousekeepingStatus.Clean });
        (dto.Id, dto.ZoneId, dto.FloorId, dto.RoomTypeId, dto.Code, dto.Order, dto.Status, dto.HousekeepingStatus)
            .Should().Be((3, 4, 5, 6, "301", 8, false, App.Modules.PMS.Domain.EHousekeepingStatus.Clean));
    }
}
