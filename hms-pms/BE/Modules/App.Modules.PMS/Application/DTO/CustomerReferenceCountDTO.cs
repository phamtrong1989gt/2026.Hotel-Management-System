namespace App.Modules.PMS.Application.DTO;

/// <summary>Số bản ghi đang tham chiếu khách theo một bảng (DC-12, R-03-03-36).</summary>
public class CustomerReferenceCountDTO
{
    /// <summary>Tên bảng tham chiếu.</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi.</summary>
    public int Count { get; set; }
}
