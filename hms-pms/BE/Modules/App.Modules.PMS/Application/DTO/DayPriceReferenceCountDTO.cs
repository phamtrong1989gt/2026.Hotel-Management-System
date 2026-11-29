namespace App.Modules.PMS.Application.DTO;

/// <summary>Số bản ghi của MỘT bảng đang tham chiếu các ô giá của một lô (đếm tham chiếu DC-12 — R-04-01-28).</summary>
/// <param name="TableName">Tên bảng tham chiếu.</param>
/// <param name="Count">Số bản ghi.</param>
public sealed record DayPriceReferenceCountDTO(string TableName, int Count);
