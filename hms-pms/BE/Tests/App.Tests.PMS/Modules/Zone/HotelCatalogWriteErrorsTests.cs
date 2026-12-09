using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>(review N9) Bật / Tắt / Xoá hàng loạt của Zone / Floor / RoomType / ServiceType dịch lỗi ghi tranh chấp bằng <c>MapFailure = HotelCatalogWriteErrors.MapBatchFailure</c>: deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE, lỗi khác ⇒ null (lõi giữ câu chung).</summary>
public sealed class HotelCatalogWriteErrorsTests
{
    /// <summary>Deadlock (kể cả bọc trong DbUpdateException) ⇒ CONCURRENT_WRITE; DbUpdateConcurrencyException ⇒ ERR-STATE; lỗi khác ⇒ null.</summary>
    [Fact]
    public void MapBatchFailure_DichDungMa()
    {
        var deadlock = HotelCatalogWriteErrors.MapBatchFailure(new DbUpdateException("save", new App.Tests.PMS.Modules.Complaint.FakeDeadlockException()))!;
        (deadlock.Code, deadlock.Message).Should().Be((HotelCatalogWriteErrors.CodeConcurrentWrite, ResponseMessages.ConcurrentWrite));
        var stale = HotelCatalogWriteErrors.MapBatchFailure(new DbUpdateConcurrencyException("0 rows"))!;
        (stale.Code, stale.Message).Should().Be((HotelCatalogWriteErrors.CodeErrState, CatalogEditStamp.StateChangedMessage));
        HotelCatalogWriteErrors.MapBatchFailure(new InvalidOperationException("x")).Should().BeNull();
    }

    /// <summary>Cả 12 cấu hình lô (Delete / Activate / Deactivate × 4 module) nối MapFailure — thiếu một nơi thì lô đó lại báo «Lỗi xử lý bản ghi».</summary>
    [Fact]
    public void BonModule_MoiLo_DeuNoiMapFailure()
    {
        foreach (var module in new[] { "Zone", "Floor", "RoomType", "ServiceType" })
        {
            var text = File.ReadAllText(Path.Combine(RepoPaths.Root, "BE", "Modules", "App.Modules.PMS", "Application", module + "Service.Batch.cs"));
            System.Text.RegularExpressions.Regex.Matches(text, @"MapFailure = HotelCatalogWriteErrors\.MapBatchFailure").Count.Should().Be(3, module);
        }
    }
}
