namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả K57 Nhập kho (R-12-03-9, 15): dòng sổ vừa ghi · đơn vị · cờ phát lại · mã kết quả (OK · ERR-DUP · ERR-DAY · ERR-BUSY · ERR-INPUT · NO_SYSTEM_DATE · HOTEL_MISMATCH) · ngày hệ thống mới (ERR-DAY) · tồn sau nhập.
/// </summary>
public class StockReceiveResultDTO : ICommandRequestResult
{
    /// <summary>Dòng sổ vừa ghi.</summary>
    public StockMovementDTO? Movement { get; set; }

    /// <summary>Tên đơn vị tính.</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;

    /// <summary>Ngày hệ thống mới (ERR-DAY).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Tồn của (kho, sản phẩm) sau dòng ghi.</summary>
    public decimal? StockAfter { get; set; }
}
