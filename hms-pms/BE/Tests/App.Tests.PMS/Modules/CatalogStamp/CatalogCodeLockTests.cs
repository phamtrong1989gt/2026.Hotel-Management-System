using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.CatalogStamp;

/// <summary>
/// Hàm thuần dùng chung <see cref="CatalogCodeLock"/> (dev 2026-12-09 «Mã không đổi được sau khi tạo»): so Mã sau khi bỏ khoảng trắng đầu / cuối, PHÂN BIỆT hoa thường; trả phản hồi lỗi «Mã không đổi được sau khi tạo» dưới ô <c>Code</c> khi khác, null khi giữ nguyên.
/// </summary>
public sealed class CatalogCodeLockTests
{
    [Theory]
    [InlineData("KV01", "KV01", false)]
    [InlineData("KV01", "  KV01  ", false)]
    [InlineData("  KV01 ", "KV01", false)]
    [InlineData("KV01", "KV02", true)]
    [InlineData("KV01", "kv01", true)]
    [InlineData("KV01", "", true)]
    [InlineData("KV01", null, true)]
    [InlineData(null, null, false)]
    [InlineData("", null, false)]
    public void IsChanged_SoSauKhiCatKhoangTrang_PhanBietHoaThuong(string? stored, string? requested, bool expected)
        => CatalogCodeLock.IsChanged(stored, requested).Should().Be(expected);

    [Fact]
    public void Check_KhiDoi_TraLoiDuoiOCode_KhiKhongDoi_TraNull()
    {
        var changed = CatalogCodeLock.Check<string>("KV01", "KV02");
        changed.Should().NotBeNull();
        (changed!.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        CatalogCodeLock.Check<string>("KV01", "KV01").Should().BeNull();
        CatalogCodeLock.ErrorCode.Should().Be("CODE_IMMUTABLE");
    }
}
