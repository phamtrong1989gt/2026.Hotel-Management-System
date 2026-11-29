using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>Luật THUẦN: miền bảy tham số, cặp giờ, mã bộ chuyển đổi, kiểm tra của lệnh và dòng nhật ký (R-07-05-4…10, 18, 19).</summary>
public sealed class DeclarationSettingRulesTests
{
    private static DeclarationSettingInputError? Validate(Action<EditDeclarationSettingCommand> change)
    {
        var command = DeclarationSettingRig.Command("r1");
        change(command);
        return DeclarationSettingRules.Validate(command, out _);
    }

    [Fact]
    public void MacDinh_HopLe_DungBayGiaTri()
    {
        var error = DeclarationSettingRules.Validate(DeclarationSettingRig.Command("r1"), out var values);

        error.Should().BeNull();
        values.Should().Be(DeclarationSettingDefaults.Values);
        values.Should().Be(new DeclarationSettingValues(new TimeOnly(23, 0), new TimeOnly(8, 0), 12, 4, 10, 12, null));
    }

    [Theory]
    [InlineData(nameof(EditDeclarationSettingCommand.ForeignDeadlineHours), 0, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.ForeignDeadlineHours), 1, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.ForeignDeadlineHours), 72, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.ForeignDeadlineHours), 73, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.ForeignDeadlineHours), null, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.ExportFileRetentionHours), 0, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.ExportFileRetentionHours), 1, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.ExportFileRetentionHours), 24, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.ExportFileRetentionHours), 25, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.ExportFileRetentionHours), null, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.RecordRetentionYears), 0, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.RecordRetentionYears), 1, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.RecordRetentionYears), 30, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.RecordRetentionYears), 31, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.RecordRetentionYears), null, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.NoIdAgeThreshold), -1, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.NoIdAgeThreshold), 0, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.NoIdAgeThreshold), 18, true)]
    [InlineData(nameof(EditDeclarationSettingCommand.NoIdAgeThreshold), 19, false)]
    [InlineData(nameof(EditDeclarationSettingCommand.NoIdAgeThreshold), null, false)]
    public void MienSo_CaHaiDuong_DichVuVaThuocTinhCuaLenh(string field, int? value, bool ok)
    {
        var command = DeclarationSettingRig.Command("r1");
        typeof(EditDeclarationSettingCommand).GetProperty(field)!.SetValue(command, value);

        var error = DeclarationSettingRules.Validate(command, out _);
        var annotations = new List<ValidationResult>();
        var annotated = Validator.TryValidateObject(command, new ValidationContext(command), annotations, validateAllProperties: true);

        (error is null).Should().Be(ok);
        annotated.Should().Be(ok);
        if (!ok)
        {
            error!.Field.Should().Be(field);
            annotations.Single().MemberNames.Should().Equal(field);
            annotations.Single().ErrorMessage.Should().Be(error.Message);
        }
    }

    [Theory]
    [InlineData("00:00", true)]
    [InlineData("23:59", true)]
    [InlineData("24:00", false)]
    [InlineData("12:60", false)]
    [InlineData("12:00:30", false)]
    [InlineData("", false)]
    public void GioTrongNgay_ChiNhanHHmm(string text, bool ok)
    {
        // Giờ hôm sau 00:00 là sớm nhất nên chỉ ca «00:00 / 00:00» vướng luật cặp giờ — dùng giờ trong ngày làm ô đang kiểm và so đúng ô.
        var error = Validate(c => { c.DomesticCutoffTime = text; c.DomesticNextDayDeadlineTime = "00:00"; });

        if (text == "00:00")
            error!.Message.Should().Be(DeclarationSettingRules.MsgNextDayNotBeforeCutoff);
        else if (ok)
            error.Should().BeNull();
        else
            error.Should().Be(new DeclarationSettingInputError("DomesticCutoffTime", DeclarationSettingRules.MsgTimeInvalid));
    }

    [Fact]
    public void GioHomSau_SaiDinhDang_BaoDungO()
        => Validate(c => c.DomesticNextDayDeadlineTime = "8h").Should().Be(new DeclarationSettingInputError("DomesticNextDayDeadlineTime", DeclarationSettingRules.MsgTimeInvalid));

    [Theory]
    [InlineData("23:00", "22:59", true)]
    [InlineData("08:01", "08:00", true)]
    [InlineData("08:00", "08:00", false)]
    [InlineData("08:00", "08:01", false)]
    public void CapGio_HomSauPhaiSomHonTrongNgay(string cutoff, string nextDay, bool ok)
    {
        var error = Validate(c => { c.DomesticCutoffTime = cutoff; c.DomesticNextDayDeadlineTime = nextDay; });

        if (ok)
            error.Should().BeNull();
        else
            error.Should().Be(new DeclarationSettingInputError("DomesticNextDayDeadlineTime", "Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MaBoChuyenDoi_Trong_LaBoMacDinh(string? code)
    {
        var command = DeclarationSettingRig.Command("r1");
        command.FormatCode = code;

        DeclarationSettingRules.Validate(command, out var values).Should().BeNull();
        values.FormatCode.Should().BeNull();
    }

    [Theory]
    [InlineData("XML-2026")]
    [InlineData("Mặc định (chạy thử)")]
    public void MaBoChuyenDoi_NgoaiDanhSach_TuChoi(string code)
        => Validate(c => c.FormatCode = code).Should().Be(new DeclarationSettingInputError("FormatCode", DeclarationSettingRules.MsgFormatInvalid));

    [Fact]
    public void DanhSachBoChuyenDoi_GiaiDoan1_MotMuc()
        => DeclarationSettingFormats.Options().Should().ContainSingle().Which.Should().BeEquivalentTo(new { Code = (string?)null, Name = "Mặc định (chạy thử)" });

    [Fact]
    public void NhatKy_MotDongMoiThamSoDoi_DungThuTuVaChu()
    {
        var before = DeclarationSettingDefaults.Values;
        var after = new DeclarationSettingValues(new TimeOnly(22, 30), new TimeOnly(7, 0), 24, 6, 15, 0, null);

        DeclarationSettingChangeLog.Changed(before, after).Should().Equal(
            "Giờ hạn khách Việt Nam trong ngày: 23:00 → 22:30",
            "Giờ hạn sáng hôm sau: 08:00 → 07:00",
            "Số giờ hạn khách nước ngoài: 12 → 24",
            "Số giờ giữ file xuất: 4 → 6",
            "Số năm lưu hồ sơ: 10 → 15",
            "Ngưỡng tuổi không cần số giấy tờ: 12 → 0");
        DeclarationSettingChangeLog.Changed(before, before with { FormatCode = "X" }).Should().Equal("Bộ chuyển đổi định dạng: Mặc định (chạy thử) → X");
        DeclarationSettingChangeLog.Changed(after, after).Should().BeEmpty();
    }

    [Fact]
    public void Lenh_KhongCoHotelIdVaId_KhachSanChiTuVaiTro()
        => typeof(EditDeclarationSettingCommand).GetProperties().Select(p => p.Name).Should().NotContain(["HotelId", "Id"]);
}
