namespace App.Modules.PMS.Application.DTO;

/// <summary>Một cặp (loại phòng, nhóm nguồn khách) trong cảnh báo thiếu giá ngày (R-04-02-33).</summary>
public class TicketPriceHourSettingPairDTO
{
    /// <summary>Tên loại phòng.</summary>
    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Tên nhóm nguồn khách.</summary>
    public string PartnerGroupName { get; set; } = string.Empty;
}
