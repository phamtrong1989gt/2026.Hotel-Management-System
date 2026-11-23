namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mức thuế / phí đang Sử dụng của <c>TaxAndServiceCharge</c> — mục của ô chọn «Phí dịch vụ mặc định» / «Thuế mặc định» (R-02-01-45). Giá trị của ô là <see cref="Percentage"/>.</summary>
public class HotelRateOptionDTO
{
    /// <summary>Id dòng <c>TaxAndServiceCharge</c> (chỉ để định danh mục trong ô chọn).</summary>
    public int Id { get; set; }

    /// <summary>Phần trăm của mức.</summary>
    public decimal Percentage { get; set; }
}
