using App.Modules.PMS.Application;
using ShiftDefinitionEntity = App.Modules.PMS.Domain.ShiftDefinition;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// Luật THUẦN của ca định nghĩa (<see cref="ShiftDefinitionRules"/>; R-10-09-4 / 6 / 7 / 8 / 9 / 13): định dạng giờ «HH:mm», cột tính ra <c>IsOvernight</c>, khoảng giờ nửa mở (hợp đồng cho Mở ca), thứ tự kiểm đầu vào + câu của SRS,
/// Thứ tự mặc định và «nhãn đổi». Không CSDL, không đồng hồ — chạy nhanh, là nền của các test hành vi.
/// </summary>
public sealed class ShiftDefinitionRulesTests
{
    [Theory]
    [InlineData("00:00", 0, 0)]
    [InlineData("23:59", 23, 59)]
    [InlineData("06:30", 6, 30)]
    [InlineData("6:05", 6, 5)]
    [InlineData("  14:00 ", 14, 0)]
    public void GioHopLe_DocDuocHHmm(string text, int hour, int minute)
    {
        ShiftDefinitionRules.TryParseTime(text, out var time).Should().BeTrue();
        time.Should().Be(new TimeOnly(hour, minute));
        time.Second.Should().Be(0, "giây luôn 0 (R-10-09-6)");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("24:00")]
    [InlineData("12:60")]
    [InlineData("12:5")]
    [InlineData("12:30:00")]
    [InlineData("1230")]
    [InlineData("ab:cd")]
    [InlineData("-1:00")]
    [InlineData("+1:00")]
    [InlineData("1:2:3")]
    public void GioSai_BiTuChoi(string? text)
    {
        ShiftDefinitionRules.TryParseTime(text, out _).Should().BeFalse();
    }

    [Fact]
    public void FormatTime_LuonHaiChuSoGioPhut_VanHoaBatBien()
    {
        ShiftDefinitionRules.FormatTime(new TimeOnly(6, 5)).Should().Be("06:05");
        ShiftDefinitionRules.FormatTime(new TimeOnly(23, 59)).Should().Be("23:59");
    }

    [Fact]
    public void IsOvernight_KetThucNhoHonBatDau_R100907()
    {
        ShiftDefinitionRules.IsOvernight(new TimeOnly(22, 0), new TimeOnly(6, 0)).Should().BeTrue("22:00–06:00 là ca qua nửa đêm");
        ShiftDefinitionRules.IsOvernight(new TimeOnly(6, 0), new TimeOnly(14, 0)).Should().BeFalse();
        ShiftDefinitionRules.IsOvernight(new TimeOnly(0, 0), new TimeOnly(23, 59)).Should().BeFalse();
        ShiftDefinitionRules.IsOvernight(new TimeOnly(23, 59), new TimeOnly(0, 0)).Should().BeTrue();
    }

    [Theory]
    [InlineData("06:00", "14:00", "06:00", true)]    // gồm giờ bắt đầu
    [InlineData("06:00", "14:00", "13:59", true)]
    [InlineData("06:00", "14:00", "14:00", false)]   // KHÔNG gồm giờ kết thúc (nửa mở)
    [InlineData("06:00", "14:00", "05:59", false)]
    [InlineData("22:00", "06:00", "22:00", true)]    // qua nửa đêm: gồm giờ bắt đầu
    [InlineData("22:00", "06:00", "23:59", true)]
    [InlineData("22:00", "06:00", "00:00", true)]
    [InlineData("22:00", "06:00", "05:59", true)]
    [InlineData("22:00", "06:00", "06:00", false)]   // KHÔNG gồm giờ kết thúc
    [InlineData("22:00", "06:00", "12:00", false)]
    public void Contains_KhoangNuaMo_R100908(string start, string end, string hour, bool expected)
    {
        ShiftDefinitionRules.TryParseTime(start, out var s);
        ShiftDefinitionRules.TryParseTime(end, out var e);
        ShiftDefinitionRules.TryParseTime(hour, out var h);
        ShiftDefinitionRules.Contains(s, e, h).Should().Be(expected);
    }

    [Fact]
    public void Validate_HopLe_CatKhoangTrangTen_DuaRaGiaTriChuanHoa()
    {
        var error = ShiftDefinitionRules.Validate("  Ca sáng  ", "6:00", "14:00", 3, orderRequired: true, out var name, out var start, out var end);

        error.Should().BeNull();
        (name, start, end).Should().Be(("Ca sáng", new TimeOnly(6, 0), new TimeOnly(14, 0)));
    }

    [Fact]
    public void Validate_TuChoiVoiDungOVaCauCuaSrs_LoiDauTienThang()
    {
        ShiftDefinitionRules.Validate("   ", "06:00", "14:00", 1, true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("Name", "Tên ca từ 1 đến 100 ký tự."), "toàn khoảng trắng = rỗng (R-10-09-4)");
        ShiftDefinitionRules.Validate(new string('a', 101), "06:00", "14:00", 1, true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("Name", "Tên ca từ 1 đến 100 ký tự."), "dài quá 100 sau khi cắt");
        ShiftDefinitionRules.Validate(new string('a', 100), "06:00", "14:00", 1, true, out _, out _, out _).Should().BeNull("đúng 100 ký tự vẫn hợp lệ");
        ShiftDefinitionRules.Validate("A", "25:00", "14:00", 1, true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("StartTime", "Giờ phải từ 00:00 đến 23:59."));
        ShiftDefinitionRules.Validate("A", "06:00", "14:61", 1, true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("EndTime", "Giờ phải từ 00:00 đến 23:59."));
        ShiftDefinitionRules.Validate("A", "06:00", "06:00", 1, true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("EndTime", "Giờ kết thúc phải khác giờ bắt đầu."), "R-10-09-7");
        ShiftDefinitionRules.Validate("A", "06:00", "14:00", -1, true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("Order", "Thứ tự phải là số nguyên từ 0 đến 9999."));
        ShiftDefinitionRules.Validate("A", "06:00", "14:00", 10000, true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("Order", "Thứ tự phải là số nguyên từ 0 đến 9999."));
        ShiftDefinitionRules.Validate("A", "06:00", "14:00", 0, true, out _, out _, out _).Should().BeNull("0 hợp lệ");
        ShiftDefinitionRules.Validate("A", "06:00", "14:00", 9999, true, out _, out _, out _).Should().BeNull("9999 hợp lệ");
        // sai nhiều chỗ: Tên thắng, rồi giờ bắt đầu, giờ kết thúc, thứ tự
        ShiftDefinitionRules.Validate("", "xx", "yy", -5, true, out _, out _, out _)!.Value.Field.Should().Be("Name");
        ShiftDefinitionRules.Validate("A", "xx", "yy", -5, true, out _, out _, out _)!.Value.Field.Should().Be("StartTime");
        ShiftDefinitionRules.Validate("A", "06:00", "yy", -5, true, out _, out _, out _)!.Value.Field.Should().Be("EndTime");
    }

    [Fact]
    public void Validate_ThuTuBoTrong_ChiBatBuocOLenhSua()
    {
        ShiftDefinitionRules.Validate("A", "06:00", "14:00", null, orderRequired: false, out _, out _, out _).Should().BeNull("lệnh THÊM: bỏ trống ⇒ máy chủ đặt max + 1");
        ShiftDefinitionRules.Validate("A", "06:00", "14:00", null, orderRequired: true, out _, out _, out _)
            .Should().Be(new ShiftDefinitionInputError("Order", "Thứ tự phải là số nguyên từ 0 đến 9999."), "lệnh SỬA: bắt buộc (lessons #13)");
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, 1)]
    [InlineData(5, 6)]
    [InlineData(9998, 9999)]
    [InlineData(9999, 9999)]
    public void NextOrder_MaxCongMot_ChuaCoThiMot_TranChin(int? max, int expected)
        => ShiftDefinitionRules.NextOrder(max).Should().Be(expected);

    [Fact]
    public void LabelChanged_DoiTenHoacGio_ChiDoiThuTuThiKhong()
    {
        var before = new ShiftDefinitionEntity { Name = "Sáng", StartTime = new TimeOnly(6, 0), EndTime = new TimeOnly(14, 0), Order = 1 };

        ShiftDefinitionRules.LabelChanged(before, "Sáng", new TimeOnly(6, 0), new TimeOnly(14, 0)).Should().BeFalse("không đổi gì");
        ShiftDefinitionRules.LabelChanged(before, "Sáng 2", new TimeOnly(6, 0), new TimeOnly(14, 0)).Should().BeTrue("đổi tên");
        ShiftDefinitionRules.LabelChanged(before, "sáng", new TimeOnly(6, 0), new TimeOnly(14, 0)).Should().BeTrue("đổi hoa / thường cũng là đổi nhãn");
        ShiftDefinitionRules.LabelChanged(before, "Sáng", new TimeOnly(7, 0), new TimeOnly(14, 0)).Should().BeTrue("đổi giờ bắt đầu");
        ShiftDefinitionRules.LabelChanged(before, "Sáng", new TimeOnly(6, 0), new TimeOnly(15, 0)).Should().BeTrue("đổi giờ kết thúc");
    }
}
