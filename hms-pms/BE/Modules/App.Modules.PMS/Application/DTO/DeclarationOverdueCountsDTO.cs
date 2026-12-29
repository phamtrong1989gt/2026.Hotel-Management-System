namespace App.Modules.PMS.Application.DTO;

/// <summary>Thẻ đếm toàn khách sạn, không theo bộ lọc (F-07-04 R-07-04-15, 18; cũng hiện ở F-07-01).</summary>
public class DeclarationOverdueCountsDTO
{
    /// <summary>Quá hạn — khách Việt Nam.</summary>
    public int OverdueVietnam { get; set; }

    /// <summary>Quá hạn — khách nước ngoài.</summary>
    public int OverdueForeign { get; set; }

    /// <summary>Quá hạn — chưa có khách (dòng thiếu khách).</summary>
    public int OverdueNoGuest { get; set; }

    /// <summary>Chưa xác định hạn.</summary>
    public int Undetermined { get; set; }

    /// <summary>Phòng còn thiếu hồ sơ: có khách chưa có hồ sơ (đang ở, hoặc trả phòng trong 31 ngày gần nhất), hoặc đang ở mà chưa nhập khách (R-07-04-18).</summary>
    public int RoomsWithoutRecord { get; set; }

    /// <summary>Giờ nhận phòng sớm nhất trong nhóm phòng còn thiếu hồ sơ — để mở Làm mới dữ liệu (R-07-04-20).</summary>
    public DateTime? EarliestMissingCheckIn { get; set; }
}
