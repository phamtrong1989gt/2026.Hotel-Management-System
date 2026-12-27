using System.Globalization;
using System.Reflection;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Luật thuần của khung lô ĐỢT 4: mã chống lặp XÁC ĐỊNH, trạng thái cuối, ô tệp nhập, khoá tệp, binder dấu phẩy của tab nhật ký (A-131).</summary>
public sealed class ReservationBatchRulesTests
{
    [Fact]
    public void MaChongLap_XacDinh_TheoLoDongVaPhongDon()
    {
        ReservationBatchRules.FeeRequestId(5, 77).Should().Be("B5-77-FEE", "phí huỷ theo (BatchId, phòng của đơn, FEE) — OQ-M06-072");
        ReservationBatchRules.RowRequestId(5, 2).Should().Be("B5-2", "khoá con (BatchId, ItemNo) — R-06-11-25");
        ReservationBatchRules.CustomerRequestId(5, 2).Should().Be("B5-2-C");
        ReservationBatchRules.SubRequestId("abc", 1).Should().Be("abc");
        ReservationBatchRules.SubRequestId("abc", 3).Should().Be("abc#3");
    }

    [Fact]
    public void TrangThaiCuoi_HoldVanHoanTat_LoiThiHoanTatCoLoi_DungNgay()
    {
        var hold = new BatchOperationItem { Result = EBatchItemResult.Skipped, ResultCode = ReservationBatchRules.CodeHold };
        var ok = new BatchOperationItem { Result = EBatchItemResult.Processed };
        var error = new BatchOperationItem { Result = EBatchItemResult.Error, ResultCode = "ERR-BUSY" };
        ReservationBatchRules.FinalStatus([ok, hold], dayStopped: false).Should().Be(EBatchStatus.Completed);
        ReservationBatchRules.FinalStatus([ok, error], dayStopped: false).Should().Be(EBatchStatus.CompletedWithErrors);
        ReservationBatchRules.FinalStatus([ok], dayStopped: true).Should().Be(EBatchStatus.StoppedByDayError);
        var dayWaiting = new BatchOperationItem { Result = EBatchItemResult.NotProcessed, ResultCode = "ERR-DAY" };
        ReservationBatchRules.FinalStatus([ok, error, dayWaiting], dayStopped: false).Should().Be(EBatchStatus.StoppedByDayError,
            "còn dòng «Chưa xử lý (ERR-DAY)» ⇒ lô vẫn Dừng do ngày để Tiếp tục nhận được (review R3 major 1)");
        ReservationBatchRules.FinalStatus([ok, new BatchOperationItem { Result = EBatchItemResult.NotProcessed, ResultCode = "X" }], dayStopped: false)
            .Should().Be(EBatchStatus.CompletedWithErrors, "dòng Chưa xử lý không tính là xong");
        ReservationBatchRules.IsFinal(hold).Should().BeFalse("HOLD giữ tệp tạm");
        ReservationBatchRules.IsFinal(new BatchOperationItem { Result = EBatchItemResult.Skipped, ResultCode = "ALREADY_IN_ROOM" }).Should().BeTrue();
    }

    [Theory]
    [InlineData("Nam", ESex.Male)]
    [InlineData("nữ", ESex.Female)]
    [InlineData("2", ESex.Other)]
    [InlineData("Female", ESex.Female)]
    public void GioiTinh_NhanMaTenVaTenHienThi(string text, ESex expected) => ReservationBatchRules.ParseSex(text).Should().Be(expected);

    [Fact]
    public void O_TepNhap_SaiThiNull_KhoaTepChiHexVaDuoi()
    {
        ReservationBatchRules.ParseSex("3").Should().BeNull();
        ReservationBatchRules.ParseIdType("9").Should().Be(EIdentificationType.Other);
        ReservationBatchRules.ParseIdType("Hộ chiếu").Should().Be(EIdentificationType.Passport);
        ReservationBatchRules.ParseIdType("4").Should().BeNull();
        ReservationBatchRules.ParseDay("31/02/1990").Should().BeNull();
        ReservationBatchRules.ParseTime("21/11/2026 14:30").Should().Be(new DateTime(2026, 11, 21, 14, 30, 0));
        var key = ReservationBatchRules.NewFileKey(12, ".csv");
        ReservationBatchRules.IsValidFileKey(key).Should().BeTrue();
        ReservationBatchRules.FileKeyBelongsTo(key, 12).Should().BeTrue();
        ReservationBatchRules.FileKeyBelongsTo(key, 1).Should().BeFalse("tệp của đơn 12 KHÔNG thuộc đơn 1 (tiền tố r1- khác r12-)");
        ReservationBatchRules.IsValidFileKey("r1-../" + new string('a', 26) + ".csv").Should().BeFalse();
        ReservationBatchRules.IsValidFileKey("r1-" + new string('a', 32) + ".exe").Should().BeFalse();
        ReservationBatchRules.FeeValid(100.5m).Should().BeFalse();
        ReservationBatchRules.FeeValid(9_999_999_999_999m).Should().BeTrue();
        ReservationBatchRules.CancelReasonRequired(1, anyUndone: true).Should().BeTrue();
        ReservationBatchRules.CancelReasonRequired(1, anyUndone: false).Should().BeFalse();
    }

    [Fact]
    public void ThamSoTheoPhongDon_TrungHoacNgoaiTapChon_SoMu()
    {
        ReservationBatchRules.LineParametersError([new() { ReservationRoomId = 1, Amount = 0 }, new() { ReservationRoomId = 1, Amount = 5 }], [], [1]).Should().Contain("khai hai lần");
        ReservationBatchRules.LineParametersError([new() { ReservationRoomId = 2, Amount = 5 }], [], [1]).Should().Contain("không nằm trong");
        ReservationBatchRules.LineParametersError([], [new() { ReservationRoomId = 1, RoomId = 7 }, new() { ReservationRoomId = 1, RoomId = 8 }], null).Should().Contain("gán hai phòng");
        ReservationBatchRules.LineParametersError([new() { ReservationRoomId = 1, Amount = 5 }], [new() { ReservationRoomId = 1, RoomId = 7 }], [1]).Should().BeNull();
        ReservationBatchRules.FeeMap([new() { ReservationRoomId = 3, Amount = 9 }]).Should().Equal(new Dictionary<int, decimal> { [3] = 9 });
        ReservationBatchRules.IsExponentNumber("1.09E+11").Should().BeTrue();
        ReservationBatchRules.IsExponentNumber("1,09E+11").Should().BeTrue();
        ReservationBatchRules.IsExponentNumber("079188776655").Should().BeFalse();
        ReservationBatchRules.IsExponentNumber("B1234E5").Should().BeFalse("hộ chiếu có chữ E giữa không phải số mũ");
    }

    [Fact]
    public void MaLoai_DocNguoc_LoModuleKhacKhongPhaiLoMod06()
    {
        foreach (var type in Enum.GetValues<EReservationBatchOperation>())
        {
            ReservationBatchRules.TypeCode(type).Length.Should().BeLessThanOrEqualTo(50);
            ReservationBatchRules.ParseType(ReservationBatchRules.TypeCode(type)).Should().Be(type);
        }
        ReservationBatchRules.ParseType("M05-HOUSEKEEPING_UPDATE").Should().BeNull();
    }

    [Theory]
    [InlineData("2,3")]
    [InlineData("2", "3")]
    public async Task NhatKyLo_TrangThai_BinderDauPhay(params string[] values)
    {
        var property = typeof(ReservationBatchLogCommand).GetProperty(nameof(ReservationBatchLogCommand.Status))!;
        property.GetCustomAttribute<ModelBinderAttribute>()!.BinderType.Should().Be(typeof(CommaSeparatedEnumListBinder<EBatchStatus>));
        property.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter));
        var query = new QueryCollection(new Dictionary<string, StringValues> { ["Status"] = new StringValues(values) });
        var context = new DefaultModelBindingContext { ModelName = "Status", ValueProvider = new QueryStringValueProvider(BindingSource.Query, query, CultureInfo.InvariantCulture) };
        await new CommaSeparatedEnumListBinder<EBatchStatus>().BindModelAsync(context);
        ((List<EBatchStatus>)context.Result.Model!).Should().BeEquivalentTo([EBatchStatus.Completed, EBatchStatus.CompletedWithErrors]);
    }
}
