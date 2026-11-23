namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Hai danh sách mức mặc định chọn được của MỘT khách sạn (GET GetDefaultRateOptions — PRD Hotel 5.9, R-02-01-45, 46): <see cref="ServiceCharges"/> (loại ServiceCharge, 0–100) và <see cref="TaxRates"/> (loại Tax, CHỈ 0 / 5 / 8 / 10 — mức Tax khác là dữ liệu có trước, không hiện);
/// chỉ mức đang Sử dụng. Giao diện thêm mục «Không chọn».
/// </summary>
public class HotelDefaultRateOptionsDTO
{
    /// <summary>Các mức phí dịch vụ đang Sử dụng, sắp theo phần trăm tăng dần.</summary>
    public List<HotelRateOptionDTO> ServiceCharges { get; set; } = [];

    /// <summary>Các mức thuế đang Sử dụng (0 / 5 / 8 / 10), sắp theo phần trăm tăng dần.</summary>
    public List<HotelRateOptionDTO> TaxRates { get; set; } = [];
}
