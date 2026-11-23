using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Bộ đếm DC-12 (R-02-01-37, GAP G4): chỉ trả bảng có số đếm &gt; 0; đếm theo <c>HotelId</c> của ĐÚNG khách sạn; MỘT câu <c>UNION ALL</c> trên kết nối riêng; bảng chưa có trong CSDL ⇒ NÉM <see cref="HotelReferenceCountException"/> (fail-closed — KHÔNG nuốt lỗi,
/// KHÔNG trả kết quả một phần); tên bảng không an toàn bị từ chối ngay khi dựng. Chạy trên SQLite với schema <c>dbo</c> được ATTACH.
/// </summary>
public sealed class HotelReferenceCounterTests : IDisposable
{
    private readonly HotelLookupFixture _db = new();

    /// <summary>Dựng ba bảng giả có cột <c>HotelId</c> và nạp dữ liệu hai khách sạn.</summary>
    public HotelReferenceCounterTests()
    {
        foreach (var table in new[] { "Room", "Reservation", "Customer" })
            _db.Execute($"CREATE TABLE dbo.[{table}] (Id INTEGER PRIMARY KEY, HotelId INTEGER NULL)");
        _db.Execute("INSERT INTO dbo.[Room] (HotelId) VALUES (1), (1), (2)");
        _db.Execute("INSERT INTO dbo.[Reservation] (HotelId) VALUES (2), (NULL)");   // dòng HotelId trống (mẫu chung MOD-14) không tính cho khách sạn nào
    }

    /// <inheritdoc />
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task ChiTraBangCoSoDem_LonHonKhong_DemDungKhachSan()
    {
        var counter = new HotelReferenceCounter(_db, ["Room", "Reservation", "Customer"]);

        (await counter.CountAsync(1)).Should().Equal([new HotelReferenceCount("Room", 2)]);
        (await counter.CountAsync(2)).Should().Equal([new HotelReferenceCount("Reservation", 1), new HotelReferenceCount("Room", 1)], "sắp theo tên bảng");
        (await counter.CountAsync(3)).Should().BeEmpty("không có tham chiếu ⇒ Ngừng sử dụng thẳng không cần M5");
    }

    [Fact]
    public async Task BangChuaCoTrongCsdl_Nem_KhongTraKetQuaMotPhan()
    {
        var counter = new HotelReferenceCounter(_db, ["Room", "Zone"]);   // Zone chưa có bảng

        var thrown = await FluentActions.Awaiting(() => counter.CountAsync(1)).Should().ThrowAsync<HotelReferenceCountException>();
        thrown.Which.HotelId.Should().Be(1);
        thrown.Which.InnerException.Should().NotBeNull("giữ lỗi gốc của CSDL (nêu tên bảng thiếu)");
    }

    [Fact]
    public async Task LoiHaTang_Nem_KhongNuot()
    {
        _db.FailWith = new TimeoutException("CSDL hết thời gian chờ");
        var counter = new HotelReferenceCounter(_db, ["Room"]);

        await FluentActions.Awaiting(() => counter.CountAsync(1)).Should().ThrowAsync<HotelReferenceCountException>();
    }

    [Fact]
    public async Task HuyYeuCau_NemOperationCanceled_KhongBocLoiDem()
    {
        var counter = new HotelReferenceCounter(_db, ["Room"]);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await FluentActions.Awaiting(() => counter.CountAsync(1, cts.Token)).Should().ThrowAsync<OperationCanceledException>();
    }

    [Theory]
    [InlineData("Room]; DROP TABLE Hotel; --")]
    [InlineData("dbo.Room")]
    [InlineData("1Room")]
    [InlineData("")]
    public void TenBangKhongAnToan_BiTuChoiNgayKhiDung(string table)
        => FluentActions.Invoking(() => new HotelReferenceCounter(_db, [table])).Should().Throw<ArgumentException>();

    [Fact]
    public async Task DanhSachRong_TraRong_KhongChamCsdl()
    {
        _db.FailWith = new TimeoutException("không được gọi");
        (await new HotelReferenceCounter(_db, []).CountAsync(1)).Should().BeEmpty();
    }
}
