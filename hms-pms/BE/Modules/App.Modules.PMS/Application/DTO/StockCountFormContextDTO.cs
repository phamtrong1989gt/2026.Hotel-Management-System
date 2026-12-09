namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh màn kiểm kê: ngày hệ thống (R-12-04-9) + kho (ô chọn / lọc) + CF-21 hiện tại (R-12-06-31) + người xem (khoá Duyệt / Từ chối — R-12-06-4).</summary>
public class StockCountFormContextDTO
{
    /// <summary>Ngày hệ thống (null = chưa có).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Mọi kho của khách sạn (chỉ kho đang Sử dụng chọn được khi lập phiếu).</summary>
    public List<StockWarehouseOptionDTO> Warehouses { get; set; } = [];

    /// <summary>CF-21 hiện tại (null = không dùng ngưỡng).</summary>
    public decimal? Threshold { get; set; }

    /// <summary>Công tắc «Dùng ngưỡng duyệt» của hộp đặt ngưỡng (= Threshold có giá trị).</summary>
    public bool UseThreshold { get; set; }

    /// <summary>Người xem (so với người lập / người gửi ở giao diện).</summary>
    public int UserId { get; set; }
}
