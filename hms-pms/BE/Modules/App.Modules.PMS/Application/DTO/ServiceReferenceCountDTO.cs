namespace App.Modules.PMS.Application.DTO;

/// <summary>Số tham chiếu của MỘT dịch vụ theo từng bảng (DC-12; R-02-10-35/36/37) — chỉ bảng có tổng &gt; 0.</summary>
public class ServiceReferenceCountDTO
{
    /// <summary>Tên bảng tham chiếu: <c>Transaction</c> · <c>PartnerReceipt</c> · <c>HotelServiceBinding</c>.</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi tham chiếu (mọi trạng thái).</summary>
    public int Count { get; set; }

    /// <summary>Số tham chiếu CHẶN Ngừng sử dụng — chỉ dòng gán <c>HotelServiceBinding</c> (R-02-10-36); các bảng khác 0 (ngừng được kèm cảnh báo — R-02-10-35).</summary>
    public int ActiveCount { get; set; }

    /// <summary>Mã cấu hình đang giữ dịch vụ (chỉ bảng <c>HotelServiceBinding</c>), để nêu «Dịch vụ đang được gán cho cấu hình [BindingCode]».</summary>
    public string? BindingCode { get; set; }
}
