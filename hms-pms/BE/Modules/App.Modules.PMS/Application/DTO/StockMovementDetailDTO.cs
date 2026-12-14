namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp xem một dòng sổ M3 (F-12-02): mọi trường của <see cref="StockMovementDTO"/> + đơn vị tính.</summary>
public class StockMovementDetailDTO : StockMovementDTO
{
    /// <summary>Tên đơn vị tính (VW-10).</summary>
    public string UnitName { get; set; } = string.Empty;

}
