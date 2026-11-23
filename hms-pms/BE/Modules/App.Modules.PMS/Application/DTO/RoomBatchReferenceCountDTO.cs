namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của hộp «Ngừng sử dụng hàng loạt» (POST CountReferencesBatch; recipe B24, R-02-05-15): phòng ĐANG Sử dụng còn tham chiếu và tổng số tham chiếu (mọi bảng của DC-12).</summary>
public class RoomBatchReferenceCountDTO
{
    /// <summary>Id phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tổng số dòng tham chiếu phòng ở mọi bảng của DC-12 (&gt; 0).</summary>
    public int Count { get; set; }
}
