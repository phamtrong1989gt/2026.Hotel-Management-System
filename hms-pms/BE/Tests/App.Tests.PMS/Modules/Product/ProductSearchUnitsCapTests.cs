namespace App.Tests.PMS.Modules.Product;

/// <summary>
/// Ô chọn / ô lọc đơn vị tính của Sản phẩm (<c>SearchUnits</c>) CÓ TRẦN (A-140 «SearchUnits có trần», MeasureUnit decisions #35): tối đa 1000 dòng, chỉ chiếu 4 cột của <c>MinUnitDTO</c>;
/// KHÔNG lọc Trạng thái ở máy chủ (đơn vị Ngừng vẫn trả kèm cờ — PRD MeasureUnit 9.11; xem ca «…GomCaNgungSuDung» ở <see cref="ProductUnitHotelTests"/>).
/// </summary>
public sealed class ProductSearchUnitsCapTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task OChonDonVi_QuaTran_ChiTra1000Dong_DuCot()
    {
        _rig.Execute("WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 1001) "
            + "INSERT INTO \"Unit\" (HotelId, Code, Name, Status, CreatedDate, CreatedUser) SELECT 1, 'U' || i, 'Don vi ' || i, i % 2, '2026-01-01 00:00:00', 0 FROM n");

        var response = await _rig.Request(ProductServiceRig.Dept1).Service.SearchUnits();

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Should().HaveCount(1000, "trần 1000 dòng của ô chọn");
        response.Data.Should().OnlyContain(x => x.Id > 0 && x.Code.StartsWith('U') && x.Name.StartsWith("Don vi"));
        response.Data.Should().Contain(x => !x.Status, "không lọc Trạng thái ở máy chủ");
    }
}
