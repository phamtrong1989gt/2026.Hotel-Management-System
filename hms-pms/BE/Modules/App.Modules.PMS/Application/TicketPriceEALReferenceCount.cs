namespace App.Modules.PMS.Application;

/// <summary>Số bản ghi của một bảng đang tham chiếu một tiêu đề hoặc một mốc phụ phí (DC-12, R-04-03-23).</summary>
/// <param name="TableName">Tên bảng đang tham chiếu.</param>
/// <param name="Count">Số bản ghi.</param>
public sealed record TicketPriceEALReferenceCount(string TableName, int Count);
