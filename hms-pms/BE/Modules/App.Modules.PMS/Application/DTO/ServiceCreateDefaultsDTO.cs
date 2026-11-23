namespace App.Modules.PMS.Application.DTO;

/// <summary>Mức mặc định của khách sạn để điền sẵn lúc mở hộp THÊM dịch vụ Revenue (R-02-10-12): cột trống ⇒ <c>null</c> ⇒ ô để trống. Không hồi tố, không áp cho dịch vụ đã có.</summary>
public class ServiceCreateDefaultsDTO
{
    /// <summary><c>Hotel.DefaultTaxRate</c> (chỉ 0, 5, 8, 10 — CK_Hotel_DefaultTaxRate) hoặc null.</summary>
    public decimal? DefaultTaxRate { get; set; }

    /// <summary><c>Hotel.DefaultServiceCharge</c> hoặc null.</summary>
    public decimal? DefaultServiceCharge { get; set; }
}
