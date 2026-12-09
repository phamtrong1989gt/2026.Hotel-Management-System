using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>Luật THUẦN của buồng phòng (F-05-03 R-05-03-7…9, -17, -18, -20, -24…27; K67 R-05-03-26) — bảng ca biên để đột biến đổi một nhánh là đỏ.</summary>
public sealed class HousekeepingRulesTests
{
    [Theory]
    [InlineData(EHousekeepingStatus.Dirty, null, EHousekeepingStatus.Dirty, null, EHousekeepingStatus.Clean, HousekeepingDecision.NoChange)]      // trùng cả hai ⇒ NO_CHANGE dù mong đợi sai (R-05-03-9)
    [InlineData(EHousekeepingStatus.Clean, "a", EHousekeepingStatus.Clean, "b", EHousekeepingStatus.Dirty, HousekeepingDecision.Write)]          // chỉ đổi ghi chú ⇒ không xét mong đợi
    [InlineData(EHousekeepingStatus.Cleaning, null, EHousekeepingStatus.Clean, null, EHousekeepingStatus.Dirty, HousekeepingDecision.ErrState)]  // đang lưu ≠ mong đợi ⇒ ERR-STATE
    [InlineData(EHousekeepingStatus.Dirty, null, EHousekeepingStatus.Clean, null, EHousekeepingStatus.Dirty, HousekeepingDecision.Write)]
    [InlineData(EHousekeepingStatus.Dirty, " x ", EHousekeepingStatus.Dirty, "x", EHousekeepingStatus.Dirty, HousekeepingDecision.NoChange)]      // so ghi chú sau khi chuẩn hoá
    public void Decide_ThuTuKhongDoi_RoiErrState_RoiGhi(EHousekeepingStatus current, string? currentNote, EHousekeepingStatus target, string? note, EHousekeepingStatus expected, HousekeepingDecision want)
        => HousekeepingRules.Decide(current, currentNote, target, note, expected).Should().Be(want);

    [Theory]
    [InlineData(false, EHousekeepingStatus.Dirty, EHousekeepingStatus.Clean, EHousekeepingStatus.Dirty, EBatchItemResult.Skipped, "ROOM_INACTIVE")]
    [InlineData(true, EHousekeepingStatus.Clean, EHousekeepingStatus.Clean, EHousekeepingStatus.Dirty, EBatchItemResult.Skipped, "NO_CHANGE")]
    [InlineData(true, EHousekeepingStatus.Cleaning, EHousekeepingStatus.Clean, EHousekeepingStatus.Dirty, EBatchItemResult.Error, "ERR-STATE")]
    [InlineData(true, EHousekeepingStatus.Dirty, EHousekeepingStatus.Clean, EHousekeepingStatus.Dirty, EBatchItemResult.Processed, null)]
    public void DecideBatchRow(bool active, EHousekeepingStatus current, EHousekeepingStatus target, EHousekeepingStatus expected, EBatchItemResult result, string? code)
        => HousekeepingRules.DecideBatchRow(active, current, target, expected).Should().Be((result, code));

    [Theory]
    [InlineData(null, null)]
    [InlineData("   \n\t ", null)]
    [InlineData("\n Thay ga \r\n", "Thay ga")]
    public void NormalizeNote_CatDauCuoi_RongThanhNull(string? raw, string? want) => HousekeepingRules.NormalizeNote(raw).Should().Be(want);

    [Fact]
    public void OperationType_KhuHuQuaLai_VaChiNhanLoBuongPhong()
    {
        foreach (var status in Enum.GetValues<EHousekeepingStatus>())
        {
            HousekeepingRules.TryParseTarget(HousekeepingRules.OperationTypeFor(status), out var back).Should().BeTrue();
            back.Should().Be(status);
            HousekeepingRules.OperationTypeFor(status).Length.Should().BeLessThanOrEqualTo(50, "cột varchar(50)");
        }
        HousekeepingRules.TryParseTarget("RoomBlock.Create", out _).Should().BeFalse();
        HousekeepingRules.TryParseTarget("HousekeepingStatus.Nope", out _).Should().BeFalse();
        HousekeepingRules.TryParseTarget("HousekeepingStatus.9", out _).Should().BeFalse();
        HousekeepingRules.OperationTypeFor(EHousekeepingStatus.Inspected).Should().Be("HousekeepingStatus.3", "mã hoá SỐ enum (review #30)");
        HousekeepingRules.TryParseTarget("HousekeepingStatus.Clean", out var legacy).Should().BeTrue("lô cũ lưu theo TÊN vẫn đọc được");
        legacy.Should().Be(EHousekeepingStatus.Clean);
        HousekeepingRules.TryParseTarget("HousekeepingStatus.Clean, Dirty", out _).Should().BeFalse("không nhận tổ hợp");
        HousekeepingRules.IsHousekeepingOperation("CustomerAnonymize").Should().BeFalse();
    }

    [Fact]
    public void LoKet_QuaHaiLanHanKhoaKhongNhip()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0);
        var timeout = TimeSpan.FromSeconds(65);
        HousekeepingRules.IsStaleRunning(EBatchStatus.Running, now.AddSeconds(-131), now, timeout).Should().BeTrue();
        HousekeepingRules.IsStaleRunning(EBatchStatus.Running, now.AddSeconds(-129), now, timeout).Should().BeFalse();
        HousekeepingRules.IsStaleRunning(EBatchStatus.Completed, now.AddDays(-1), now, timeout).Should().BeFalse();
    }

    [Fact]
    public void SubRequestId_XacDinh_VuaCot()
    {
        HousekeepingRules.SubRequestId("abc", 1).Should().Be("abc");
        HousekeepingRules.SubRequestId("abc", 12).Should().Be("abc#12");
        HousekeepingRules.SubRequestId(new string('x', HousekeepingRules.BatchRequestIdMaxLength), 999).Length.Should().BeLessThanOrEqualTo(64);
    }

    [Fact]
    public void FinalStatus_ErrDayTruoc_RoiLoi_RoiHoanTat()
    {
        BatchOperationItem Item(EBatchItemResult r, string? c = null) => new() { Result = r, ResultCode = c };
        HousekeepingRules.FinalStatus([Item(EBatchItemResult.Processed), Item(EBatchItemResult.Skipped, "NO_CHANGE")]).Should().Be(EBatchStatus.Completed);
        HousekeepingRules.FinalStatus([Item(EBatchItemResult.Processed), Item(EBatchItemResult.Error, "ERR-BUSY")]).Should().Be(EBatchStatus.CompletedWithErrors);
        HousekeepingRules.FinalStatus([Item(EBatchItemResult.Error, "ERR-STATE"), Item(EBatchItemResult.NotProcessed, "ERR-DAY")]).Should().Be(EBatchStatus.StoppedByDayError);
    }

    [Fact]
    public void LockTimeout_Cf31Cong5Giay() => HousekeepingRules.LockTimeout(30).Should().Be(TimeSpan.FromSeconds(35));

    [Theory]
    [InlineData(EHousekeepingStatus.Clean, null, true)]
    [InlineData(EHousekeepingStatus.DoNotDisturb, null, true)]
    [InlineData(EHousekeepingStatus.Dirty, null, false)]
    [InlineData(EHousekeepingStatus.Clean, 0, true)]     // mốc = giờ rời thực ⇒ «không sau»
    [InlineData(EHousekeepingStatus.Clean, 1, false)]    // mốc sau giờ rời thực 1 phút
    public void CheckOut_ShouldDirty(EHousekeepingStatus current, int? minutesAfter, bool want)
    {
        var at = new DateTime(2026, 12, 1, 11, 0, 0);
        HousekeepingAutoRules.ShouldDirtyOnCheckout(current, minutesAfter is null ? null : at.AddMinutes(minutesAfter.Value), at).Should().Be(want);
    }

    [Theory]
    [InlineData(EHousekeepingStatus.Clean, null, null, true)]
    [InlineData(EHousekeepingStatus.DoNotDisturb, null, null, false)]
    [InlineData(EHousekeepingStatus.Dirty, null, null, false)]
    [InlineData(EHousekeepingStatus.Clean, 1, null, false)]
    [InlineData(EHousekeepingStatus.Clean, -1, -1, true)]
    [InlineData(EHousekeepingStatus.Clean, null, 1, false)]
    public void DongNgay_ShouldDirty(EHousekeepingStatus current, int? updatedOffset, int? checkInOffset, bool want)
    {
        var closed = new DateTime(2026, 12, 1, 23, 0, 0);
        HousekeepingAutoRules.ShouldDirtyOnDayClose(current, updatedOffset is null ? null : closed.AddMinutes(updatedOffset.Value), closed,
            checkInOffset is null ? null : closed.AddMinutes(checkInOffset.Value)).Should().Be(want);
    }

    [Theory]
    [InlineData(EHousekeepingStatus.Dirty, null, EHousekeepingStatus.Clean, true)]
    [InlineData(EHousekeepingStatus.Dirty, 0, EHousekeepingStatus.Clean, true)]          // Dirty do CHÍNH Check-out ghi đúng giờ rời thực ⇒ không tính là cập nhật sau
    [InlineData(EHousekeepingStatus.Dirty, 5, EHousekeepingStatus.Clean, false)]         // có người cập nhật sau giờ rời thực
    [InlineData(EHousekeepingStatus.Clean, null, EHousekeepingStatus.Clean, false)]      // giá trị trả về = hiện tại
    [InlineData(EHousekeepingStatus.Dirty, null, null, false)]                           // không có giá trị trước
    public void HoanTacCheckOut_ShouldRestore(EHousekeepingStatus current, int? minutesAfter, EHousekeepingStatus? previous, bool want)
    {
        var at = new DateTime(2026, 12, 1, 11, 0, 0);
        HousekeepingAutoRules.ShouldRestoreOnUndoCheckout(current, minutesAfter is null ? null : at.AddMinutes(minutesAfter.Value), previous, at).Should().Be(want);
    }
}
