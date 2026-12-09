namespace App.Modules.PMS.Persistence;

/// <summary>
/// Một dòng tổng tồn của <see cref="IStockMovementRepository.GetStockTotalsAsync"/> (VW-13, module #38): Σ Import − Σ Export + Σ Adjustment (có dấu) của sản phẩm, tách theo kho khi được yêu cầu.
/// </summary>
/// <param name="ProductId">Sản phẩm.</param>
/// <param name="WarehouseId">Kho (null khi cộng các kho).</param>
/// <param name="Stock">Tồn tại ngày tra.</param>
public sealed record StockTotalRow(int ProductId, int? WarehouseId, decimal Stock);
