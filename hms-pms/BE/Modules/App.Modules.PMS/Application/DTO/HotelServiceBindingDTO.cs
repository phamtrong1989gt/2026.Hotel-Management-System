namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng bảy mã cấu hình (R-02-12-19): mã + dịch vụ đã gán (nếu có) kèm giá / thuế / phí để xem trước (R-02-12-13). Dòng chưa gán: <see cref="ServiceId"/> null, <see cref="IsAssigned"/> false.</summary>
public class HotelServiceBindingDTO
{
    /// <summary>Mã cấu hình (ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT · CANCEL_FEE · COMPENSATION).</summary>
    public string BindingCode { get; set; } = string.Empty;

    /// <summary>Dịch vụ đã gán (null = chưa gán).</summary>
    public int? ServiceId { get; set; }

    /// <summary>Mã dịch vụ đã gán.</summary>
    public string ServiceCode { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ đã gán.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Giá niêm yết của dịch vụ đã gán.</summary>
    public decimal? Price { get; set; }

    /// <summary>Thuế suất (%) của dịch vụ đã gán.</summary>
    public decimal? TaxRate { get; set; }

    /// <summary>Phí dịch vụ (%) của dịch vụ đã gán.</summary>
    public decimal? ServiceCharge { get; set; }

    /// <summary>Giá đã gồm thuế phí của dịch vụ đã gán.</summary>
    public bool? IsNET { get; set; }

    /// <summary>true khi mã đã có dịch vụ.</summary>
    public bool IsAssigned { get; set; }

    /// <summary>Ngày gán (null khi chưa gán).</summary>
    public DateTime? CreatedDate { get; set; }

    /// <summary>Ngày đổi gán gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }
}
