using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng kết quả lô (M3 — R-05-03-19, UI-05-03-7): lô · số dòng · phòng · kết quả · lý do / mã · trạng thái hiện tại (đọc Room lúc đọc — decisions #4).</summary>
public class HousekeepingBatchItemDTO
{
    /// <summary>Số thứ tự lô (1..n).</summary>
    public int BatchNo { get; set; }

    /// <summary>Id lô.</summary>
    public int BatchId { get; set; }

    /// <summary>Số thứ tự dòng trong lô.</summary>
    public int ItemNo { get; set; }

    /// <summary>Phòng.</summary>
    public int RoomId { get; set; }

    /// <summary>Mã phòng.</summary>
    public string RoomCode { get; set; } = string.Empty;

    /// <summary>Kết quả.</summary>
    public EBatchItemResult Result { get; set; }

    /// <summary>Lý do (Bỏ qua) hoặc mã lỗi (Lỗi, Chưa xử lý).</summary>
    public string? ResultCode { get; set; }

    /// <summary>Trạng thái buồng phòng hiện tại của phòng.</summary>
    public EHousekeepingStatus? CurrentStatus { get; set; }
}
