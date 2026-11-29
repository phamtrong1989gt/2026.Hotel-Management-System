namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số ô nhiều lựa chọn «Dịch vụ liên kết» (query string) — R-02-11-12, UI-02-11-2.</summary>
public class ProductServiceLookupCommand
{
    /// <summary>Từ khoá theo Mã / Tên dịch vụ (tuỳ chọn).</summary>
    public string? Key { get; set; }
}
