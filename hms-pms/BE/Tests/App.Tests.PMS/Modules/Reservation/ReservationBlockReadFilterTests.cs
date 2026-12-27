using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Block = App.Modules.PMS.Domain.RoomBlock;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// A-238 (K2-14): câu đọc khoá phòng của tồn phòng bỏ khoá đã hết trước khoảng đang hỏi NGAY Ở SQL — phải (1) không đổi kết quả với mọi tổ hợp ngày và (2) thật sự bỏ được khoá cũ.
/// </summary>
public sealed class ReservationBlockReadFilterTests
{
    private static readonly DateTime System = new(2026, 6, 15);

    private static List<Block> AllShapes()
    {
        var days = Enumerable.Range(-8, 17).Select(x => (DateTime?)System.AddDays(x)).Append(null).ToList();
        var id = 0;
        return (from start in Enumerable.Range(-9, 16)
                from planned in days
                from actual in days
                select new Block { Id = ++id, RoomId = 1, StartDate = System.AddDays(start), PlannedEndDate = planned, ActualEndDate = actual }).ToList();
    }

    [Theory]
    [InlineData(-4, 0)]
    [InlineData(0, 0)]
    [InlineData(0, 9)]
    [InlineData(0, 14)]
    [InlineData(1, 11)]
    [InlineData(5, 23)]
    public void KhongBoSotKhoaNaoConTacDung(int offset, int hour)
    {
        var from = System.AddDays(offset).AddHours(hour);
        var settings = new ReservationStockSettings(new TimeOnly(14, 0), new TimeOnly(23, 0), 0);
        var keep = ReservationAvailability.BlocksReaching([1], from, System).Compile();

        foreach (var block in AllShapes())
        {
            var night = ReservationStockMath.BlockEffectiveOver(block, from, from.Date.AddDays(3), System);
            var span = ReservationStockTimeline.BlockSpan(block, System, settings) is { } s && s.To > from;
            if (night || span)
                keep(block).Should().BeTrue($"khoá {block.StartDate:dd/MM} → {block.PlannedEndDate:dd/MM} / đóng {block.ActualEndDate:dd/MM} còn tác dụng từ {from:dd/MM HH:mm}");
        }
    }

    [Fact]
    public void BoKhoaDaHetTruocKhoang_VaKhacPhong()
    {
        var keep = ReservationAvailability.BlocksReaching([1], System, System).Compile();

        keep(new Block { RoomId = 1, StartDate = System.AddDays(-30), ActualEndDate = System.AddDays(-1) }).Should().BeFalse("đã đóng trước khoảng");
        keep(new Block { RoomId = 1, StartDate = System.AddDays(-30), PlannedEndDate = System.AddDays(9), ActualEndDate = System.AddDays(-20) }).Should().BeFalse("đóng sớm: ngày đóng quyết định");
        keep(new Block { RoomId = 1, StartDate = System.AddDays(-30), PlannedEndDate = System.AddDays(-5) }).Should().BeTrue("quá hạn dự kiến mà chưa đóng vẫn khoá");
        keep(new Block { RoomId = 2, StartDate = System }).Should().BeFalse();
    }
}
