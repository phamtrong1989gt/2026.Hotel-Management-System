using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// Hàm THUẦN của khoá phòng (<see cref="RoomBlockRules"/>; A-91 mục 7): BA cột tính ra <c>EffectiveFrom</c> · <c>EffectiveTo</c> (đầu mút NỬA MỞ) · <c>IsOverdue</c> (R-02-06-22 / 23 — hợp đồng cho MOD-05 / MOD-06), ngày đóng khoá (R-02-06-15), ngày bắt đầu của khoá mới khi gia hạn (R-02-06-19),
/// kiểm giá trị đầu vào với ĐÚNG thông điệp của F-02-06 (R-02-06-2…5, 18) và hash bộ giá trị khoá idempotency của lô (lessons #12). Ngày hệ thống do test truyền vào — không đồng hồ máy.
/// </summary>
public sealed class RoomBlockRulesTests
{
    private static readonly DateTime Today = new(2026, 11, 23);

    private static DateTime D(int day) => new(2026, 11, day);

    [Fact]
    public void EffectiveFrom_LaNgayCuaStartDate_BoPhanGio()
        => RoomBlockRules.EffectiveFrom(new DateTime(2026, 11, 25, 14, 30, 0)).Should().Be(D(25));

    [Theory]
    [InlineData(null, "2026-11-25", "2026-11-25", "đã đóng ⇒ ngày của ActualEndDate")]
    [InlineData("2026-11-30", null, "2026-12-01", "chưa đóng, ngày cuối dự kiến chưa qua ⇒ NGÀY LIỀN SAU PlannedEndDate (đầu mút nửa mở)")]
    [InlineData("2026-11-23", null, "2026-11-24", "ngày cuối dự kiến = ngày hệ thống vẫn CHƯA qua (tính cả ngày đó) ⇒ ngày liền sau")]
    [InlineData("2026-11-22", null, null, "ngày cuối dự kiến ĐÃ qua ⇒ trống (hiệu lực tới khi đóng)")]
    [InlineData(null, null, null, "chưa đóng, không có ngày cuối dự kiến (OutOfService) ⇒ trống")]
    public void EffectiveTo_TheoR020622(string? planned, string? actual, string? expected, string reason)
    {
        var result = RoomBlockRules.EffectiveTo(planned is null ? null : DateTime.Parse(planned), actual is null ? null : DateTime.Parse(actual), Today);
        if (expected is null) result.Should().BeNull(reason);
        else result.Should().Be(DateTime.Parse(expected), reason);
    }

    [Fact]
    public void EffectiveTo_KhoaDaDong_BoQuaNgayDuKienDaQua()
        => RoomBlockRules.EffectiveTo(D(20), D(24), Today).Should().Be(D(24), "đã đóng thì luôn là ngày ActualEndDate");

    [Theory]
    [InlineData(22, null, true)]
    [InlineData(23, null, false)]
    [InlineData(30, null, false)]
    [InlineData(null, null, false)]
    [InlineData(22, 23, false)]
    public void IsOverdue_ChuaDongVaNgayCuoiDuKienNhoHonNgayHeThong(int? plannedDay, int? actualDay, bool expected)
    {
        var planned = plannedDay is { } p ? D(p) : (DateTime?)null;
        var actual = actualDay is { } a ? D(a) : (DateTime?)null;
        RoomBlockRules.IsOverdue(planned, actual, Today).Should().Be(expected);
    }

    [Fact]
    public void StateOf_DongHayChuaDong()
    {
        RoomBlockRules.StateOf(null).Should().Be(ERoomBlockState.Open);
        RoomBlockRules.StateOf(D(24)).Should().Be(ERoomBlockState.Closed);
    }

    [Theory]
    [InlineData(20, 23, "khoá đã bắt đầu ⇒ ngày hệ thống")]
    [InlineData(23, 23, "bắt đầu đúng ngày hệ thống ⇒ ngày hệ thống")]
    [InlineData(27, 27, "khoá CHƯA bắt đầu ⇒ ngày của StartDate (hiệu lực rỗng; ActualEndDate không bao giờ nhỏ hơn StartDate)")]
    public void CloseDate_LaNgayLonHonTrongHaiNgay(int startDay, int expectedDay, string reason)
    {
        RoomBlockRules.CloseDate(D(startDay), Today).Should().Be(D(expectedDay), reason);
        RoomBlockRules.ExtendStartDate(D(startDay), Today).Should().Be(D(expectedDay), "gia hạn: khoá mới bắt đầu ngày hệ thống; khoá cũ chưa bắt đầu ⇒ giữ StartDate cũ (R-02-06-19)");
    }

    [Fact]
    public void ValidateNew_HopLe_OutOfOrderCoNgayCuoi_OutOfServiceKhongCo_BatDauTuongLai()
    {
        RoomBlockRules.ValidateNew(ERoomBlockType.OutOfOrder, "Hong dieu hoa", Today, D(25), Today).Should().BeNull();
        RoomBlockRules.ValidateNew(ERoomBlockType.OutOfOrder, "Sua", D(25), D(25), Today).Should().BeNull("ngày cuối dự kiến = ngày bắt đầu là hợp lệ; khoá chưa bắt đầu nhập được (R-02-06-4)");
        RoomBlockRules.ValidateNew(ERoomBlockType.OutOfService, "Dong cua dai han", Today, null, Today).Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(InvalidNewCases))]
    public void ValidateNew_TuChoiVoiDungTruongVaThongDiep(ERoomBlockType? type, string reason, DateTime? start, DateTime? planned, string field, string message)
    {
        var error = RoomBlockRules.ValidateNew(type, reason, start, planned, Today);
        error.Should().NotBeNull();
        (error!.Value.Field, error.Value.Message).Should().Be((field, message));
    }

    /// <summary>Các ca từ chối của khoá mới: (loại, lý do, ngày bắt đầu, ngày cuối) ⇒ (trường, thông điệp F-02-06).</summary>
    public static IEnumerable<object?[]> InvalidNewCases()
    {
        yield return [null, "x", Today, null, "Type", "Loại khoá không được để trống"];
        yield return [(ERoomBlockType)7, "x", Today, null, "Type", "Loại khoá không hợp lệ"];
        yield return [ERoomBlockType.OutOfOrder, "   ", Today, D(25), "Reason", "Lý do không được để trống"];
        yield return [ERoomBlockType.OutOfOrder, new string('a', 501), Today, D(25), "Reason", "Lý do tối đa 500 ký tự"];
        yield return [ERoomBlockType.OutOfOrder, "x", null, D(25), "StartDate", "Ngày bắt đầu không được để trống"];
        yield return [ERoomBlockType.OutOfOrder, "x", D(22), D(25), "StartDate", "Ngày bắt đầu không được trước ngày hệ thống"];
        yield return [ERoomBlockType.OutOfOrder, "x", Today, null, "PlannedEndDate", "Khoá tạm thời phải có ngày cuối khoá dự kiến; khoá dài hạn không biết ngày cuối thì chọn OutOfService"];
        yield return [ERoomBlockType.OutOfOrder, "x", D(25), D(24), "PlannedEndDate", "Ngày cuối khoá dự kiến không được trước ngày bắt đầu"];
        yield return [ERoomBlockType.OutOfService, "x", Today, D(30), "PlannedEndDate", "Khoá dài hạn không có ngày cuối khoá dự kiến"];
    }

    [Theory]
    [InlineData("Ly do moi", 30, 25, true, null, null)]
    [InlineData("", 30, 25, false, "Reason", "Lý do không được để trống")]
    [InlineData("Ly do", null, 25, false, "NewPlannedEndDate", "Ngày cuối khoá dự kiến không được để trống")]
    [InlineData("Ly do", 25, 25, false, "NewPlannedEndDate", "Ngày cuối khoá dự kiến mới phải lớn hơn ngày cuối hiện tại")]
    [InlineData("Ly do", 24, 25, false, "NewPlannedEndDate", "Ngày cuối khoá dự kiến mới phải lớn hơn ngày cuối hiện tại")]
    public void ValidateExtend_NgayMoiPhaiLonHonNgayCuoiHienTai(string reason, int? newDay, int currentDay, bool ok, string? field, string? message)
    {
        var error = RoomBlockRules.ValidateExtend(reason, newDay is { } n ? D(n) : null, D(currentDay), Today);
        if (ok) error.Should().BeNull();
        else (error!.Value.Field, error.Value.Message).Should().Be((field!, message!));
    }

    [Fact]
    public void ValidateExtend_NgayMoiKhongTruocNgayHeThong_KhiNgayCuoiHienTaiDaQua()
    {
        // ngày cuối hiện tại 15 (đã qua — quá hạn dự kiến); ngày mới 20 > 15 nhưng < ngày hệ thống 23 ⇒ vẫn từ chối (R-02-06-18)
        var error = RoomBlockRules.ValidateExtend("Ly do", D(20), D(15), Today);
        (error!.Value.Field, error.Value.Message).Should().Be(("NewPlannedEndDate", "Ngày cuối khoá dự kiến mới không được trước ngày hệ thống"));
        RoomBlockRules.ValidateExtend("Ly do", Today, D(15), Today).Should().BeNull("ngày mới = ngày hệ thống là không trước ngày hệ thống");
    }

    [Fact]
    public void BatchValueHash_XacDinh_VaDoiKhiDoiBatKyGiaTriNao()
    {
        var baseline = RoomBlockRules.BatchValueHash(ERoomBlockType.OutOfOrder, "Hong", D(23), D(25));
        baseline.Should().HaveLength(16).And.Be(RoomBlockRules.BatchValueHash(ERoomBlockType.OutOfOrder, "Hong", new DateTime(2026, 11, 23, 9, 0, 0), D(25)), "chỉ tính phần ngày");
        new[]
        {
            RoomBlockRules.BatchValueHash(ERoomBlockType.OutOfService, "Hong", D(23), D(25)),
            RoomBlockRules.BatchValueHash(ERoomBlockType.OutOfOrder, "Hong 2", D(23), D(25)),
            RoomBlockRules.BatchValueHash(ERoomBlockType.OutOfOrder, "Hong", D(24), D(25)),
            RoomBlockRules.BatchValueHash(ERoomBlockType.OutOfOrder, "Hong", D(23), D(26)),
            RoomBlockRules.BatchValueHash(ERoomBlockType.OutOfOrder, "Hong", D(23), null),
        }.Should().OnlyContain(x => x != baseline).And.OnlyHaveUniqueItems();
    }
}
