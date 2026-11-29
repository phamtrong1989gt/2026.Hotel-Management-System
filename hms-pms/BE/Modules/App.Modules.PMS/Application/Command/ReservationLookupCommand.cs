namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tra cứu ô chọn (SearchPartners, SearchCustomers): từ khoá tối đa 100 ký tự, trả tối đa 20 dòng.</summary>
public class ReservationLookupCommand
{
    /// <summary>Từ khoá.</summary>
    public string? Key { get; set; }
}
