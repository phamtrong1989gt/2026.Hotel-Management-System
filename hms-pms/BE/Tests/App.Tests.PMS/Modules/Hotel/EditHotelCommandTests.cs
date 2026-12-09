using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Khóa hai luật của LỆNH SỬA khách sạn (ngoại lệ ĐƯỢC PHÉP viết test hành vi — PRD Hotel §5.5, R-02-01-40): (1) <c>Status</c> là <c>bool?</c> + <c>[Required]</c> — thiếu / null ⇒ TỪ CHỐI, KHÔNG lặng lẽ bật lại khách sạn Ngừng sử dụng (host dùng Newtonsoft,
/// <c>required bool</c> KHÔNG chặn); (2) <c>ChannelSyncEnabled</c> / <c>ChannelSyncChangedAt</c> KHÔNG nằm trong lệnh Thêm / Sửa — gọi thẳng API kèm hai khoá đó thì máy chủ BỎ QUA, kể cả khi đi qua dịch vụ thật.
/// Giải mã JSON bằng ĐÚNG cấu hình MVC của host (Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations như ModelState.
/// </summary>
public sealed class EditHotelCommandTests : IDisposable
{
    private static readonly JsonSerializerSettings MvcJson = new()
    {
        ContractResolver = new NonNullableDefaultsContractResolver(),
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Local,
    };

    /// <summary>Các trường bắt buộc của lệnh Sửa TRỪ id / tên / trạng thái (MST đủ 10 chữ số ⇒ không cảnh báo mềm) — kể cả CF-27 và mốc khoá lạc quan (A-142).</summary>
    private const string Common = "\"code\":\"KS01\",\"taxCode\":\"0312345678\",\"settingCheckInTime\":\"14:00\",\"settingCheckOutTime\":\"12:00\",\"minutesBlock\":10,\"resetHousekeepingOnDayClose\":true,\"expectedUpdatedDate\":\"2026-01-01T00:00:00\"";

    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static EditHotelCommand Decode(string json) => JsonConvert.DeserializeObject<EditHotelCommand>(json, MvcJson)!;

    private static List<ValidationResult> Validate(EditHotelCommand command)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true);
        return errors;
    }

    /// <summary>JSON lệnh Sửa: các trường chung + <paramref name="name"/> + phần <paramref name="extra"/> (đã có dấu phẩy đầu nếu không rỗng).</summary>
    private static string Json(int id, string name, string extra = "") => "{\"id\":" + id + ",\"name\":\"" + name + "\"," + Common + extra + "}";

    [Theory]
    [InlineData("")]
    [InlineData(",\"status\":null")]
    public void ThieuTruongStatus_BiTuChoi_KhongRoiVeTrue(string extra)
    {
        var command = Decode(Json(1, "Khach san 01", extra));

        command.Status.Should().BeNull("KHÔNG lặng lẽ thành true (hay false)");
        var error = Validate(command).Should().ContainSingle().Which;
        error.MemberNames.Should().Contain(nameof(EditHotelCommand.Status));
        error.ErrorMessage.Should().Be("Trạng thái không được để trống");
    }

    [Fact]
    public void ThieuMinutesBlock_BiTuChoi_KhongRoiVeKhong()
    {
        var command = Decode("{\"id\":1,\"code\":\"KS01\",\"name\":\"Khach san 01\",\"taxCode\":\"0312345678\",\"settingCheckInTime\":\"14:00\",\"settingCheckOutTime\":\"12:00\",\"resetHousekeepingOnDayClose\":true,\"expectedUpdatedDate\":\"2026-01-01T00:00:00\",\"status\":true}");

        command.MinutesBlock.Should().BeNull("0 là giá trị HỢP LỆ nên bỏ trường không được rơi về 0");
        Validate(command).Should().ContainSingle().Which.MemberNames.Should().Contain(nameof(EditHotelCommand.MinutesBlock));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StatusCoGiaTri_HopLe_GiuNguyenGiaTri(bool status)
    {
        var command = Decode(Json(1, "Khach san 01", ",\"status\":" + status.ToString().ToLowerInvariant()));

        Validate(command).Should().BeEmpty();
        command.Status.Should().Be(status);
    }

    /// <summary>A-142 (dev chốt 2026-12-03): CF-27 và mốc khoá lạc quan BẮT BUỘC ở lệnh Sửa — bỏ trường / null ⇒ TỪ CHỐI, không rơi về «Bật» / bỏ qua kiểm mốc.</summary>
    [Theory]
    [InlineData("resetHousekeepingOnDayClose", "Đặt lại buồng phòng khi chốt ngày không được để trống")]
    [InlineData("expectedUpdatedDate", "Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại")]
    public void ThieuCF27HoacMoc_BiTuChoi(string key, string message)
    {
        var json = Json(1, "Khach san 01", ",\"status\":true");
        var cut = System.Text.RegularExpressions.Regex.Replace(json, ",\"" + key + "\":[^,}]+", string.Empty);
        cut.Should().NotContain(key);

        var error = Validate(Decode(cut)).Should().ContainSingle().Which;
        error.MemberNames.Should().ContainSingle().Which.Should().Be(char.ToUpperInvariant(key[0]) + key[1..]);
        error.ErrorMessage.Should().Be(message);
    }

    [Fact]
    public void LenhThemVaSua_KhongCoThuocTinhKenhBanVaCacCotDoMayChuDien()
    {
        // R-02-01-40: hai cột kênh bán CHỈ action ChannelSync ghi — không có thuộc tính nào để client «gửi thẳng» giá trị vào; DepartmentMappingId do máy chủ điền.
        foreach (var type in new[] { typeof(EditHotelCommand), typeof(CreateHotelCommand) })
        {
            type.GetProperty("ChannelSyncEnabled").Should().BeNull(type.Name);
            type.GetProperty("ChannelSyncChangedAt").Should().BeNull(type.Name);
            type.GetProperty("DepartmentMappingId").Should().BeNull(type.Name);
        }

        typeof(CreateHotelCommand).GetProperty("Id").Should().BeNull("lệnh Thêm KHÔNG nhận Id — CSDL cấp (CHECKLIST H1b điều 1)");
        typeof(CreateHotelCommand).GetProperty("Status").Should().BeNull("máy chủ đặt Status true");
        typeof(CreateHotelCommand).GetProperty("DefaultServiceCharge").Should().BeNull("máy chủ đặt 5");
        typeof(CreateHotelCommand).GetProperty("DefaultTaxRate").Should().BeNull("máy chủ đặt 10");
        typeof(EditHotelCommand).GetProperty("Id").Should().NotBeNull();
    }

    [Fact]
    public async Task GoiThang_KemKhoaKenhBan_MayChuBoQua_SuaTenVanGhi()
    {
        _rig.Departments.Add(21, "KS01", "Khach san 01");
        var created = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate());
        var id = created.Data!.Id;
        var turnedOn = await _rig.ChannelSyncAsync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "  Bật thử  " });
        turnedOn.Status.Should().BeTrue(turnedOn.Message);
        var before = _rig.Rows("SELECT ChannelSyncEnabled, ChannelSyncChangedAt FROM Hotel").Single();
        before.Should().StartWith("1|", "công tắc đã Bật bằng action ChannelSync");
        var logsBefore = _rig.Rows("SELECT Action FROM \"Log\"").Count;

        // body gửi thẳng kèm hai khoá kênh bán mang giá trị KHÁC — lệnh không có thuộc tính nên Newtonsoft bỏ qua, dịch vụ không thể ghi.
        var edit = Decode(Json(id, "Khach san 01 doi ten", ",\"defaultServiceCharge\":5,\"defaultTaxRate\":10,\"status\":true,\"channelSyncEnabled\":false,\"channelSyncChangedAt\":\"2000-01-01T00:00:00\""));
        Validate(edit).Should().BeEmpty();
        edit.ExpectedUpdatedDate = _rig.Stamp(id);   // mốc THẬT của bản ghi (JSON mẫu mang mốc giả để qua DataAnnotations)

        var response = await _rig.EditAsync(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        _rig.Rows("SELECT ChannelSyncEnabled, ChannelSyncChangedAt FROM Hotel").Single().Should().Be(before, "Sửa KHÔNG được ghi hai cột kênh bán");
        _rig.Rows("SELECT Name FROM Hotel").Single().Should().Be("Khach san 01 doi ten");
        var logs = _rig.Rows("SELECT Action FROM \"Log\"");
        logs.Skip(logsBefore).Should().ContainSingle().Which.Should().Be("Tên: 'Khach san 01' → 'Khach san 01 doi ten'", "MỘT dòng cho MỖI trường đổi (A-67)");
    }

    [Fact]
    public async Task DichVu_StatusNull_TuChoiNgayKhongChamCsdl()
    {
        var command = Decode(Json(1, "Khach san 01"));   // thiếu status

        var response = await _rig.EditAsync(command);

        response.Status.Should().BeFalse();
        response.Field.Should().Be(nameof(EditHotelCommand.Status));
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(0);
    }
}
