namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mức thuế / phí của khách sạn (SearchTaxLevels · SearchChargeLevels): CHỈ GIÁ TRỊ phần trăm, KHÔNG Id — giao diện điền giá trị vào ô, không lưu tham chiếu tới <c>TaxAndServiceCharge</c> (prep-prompt mục 5).</summary>
public class ServiceRateLevelDTO
{
    /// <summary>Phần trăm của mức (vd 10; 5,5).</summary>
    public decimal Percentage { get; set; }

    /// <summary>Nhãn hiển thị (vd «10%»).</summary>
    public string DisplayName { get; set; } = string.Empty;
}
