using App.Modules.PMS.Domain;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>
    /// Hàm làm gì: dựng đầu trang bản in theo khách sạn — MỘT chỗ chung cho mọi bản in của PMS (bản in sẵn có, báo cáo hệ thống ở trung tâm «Báo cáo» và báo cáo tự tạo; A-226). Có «tiêu đề công ty 1» thì tiêu đề là chữ đó và
    /// tên khách sạn xuống dòng địa chỉ; không thì tiêu đề là tên khách sạn. Tham số: <paramref name="hotelName"/> — tên khách sạn; <paramref name="address"/> — địa chỉ; <paramref name="title1"/> / <paramref name="title2"/> —
    /// tiêu đề công ty 1 / 2 (trống được); <paramref name="taxCode"/> / <paramref name="phone"/> / <paramref name="email"/> — mã số thuế, điện thoại, email (trống ⇒ không in);
    /// <paramref name="companyName"/> — tên công ty (trống ⇒ không in; trùng chữ đã in ở tiêu đề hoặc dòng địa chỉ — bỏ khoảng trắng đầu cuối, không phân biệt hoa thường — ⇒ không in lần hai).
    /// Trả về: đầu trang (chưa có logo — logo của khách sạn đang chọn do <c>PmsReportHeaderProvider</c> gắn lúc in). Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotelName">Tên khách sạn.</param>
    /// <param name="address">Địa chỉ khách sạn.</param>
    /// <param name="title1">Tiêu đề công ty 1.</param>
    /// <param name="title2">Tiêu đề công ty 2.</param>
    /// <param name="taxCode">Mã số thuế.</param>
    /// <param name="phone">Điện thoại.</param>
    /// <param name="email">Email.</param>
    /// <param name="companyName">Tên công ty.</param>
    /// <returns>Đầu trang bản in.</returns>
    public static ReportDocumentHeader HotelHeader(string? hotelName, string? address, string? title1, string? title2, string? taxCode = null, string? phone = null, string? email = null, string? companyName = null)
    {
        var hasTitle = !string.IsNullOrWhiteSpace(title1);
        var lines = new[] { title2, hasTitle ? hotelName : null, address }.Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
        var name = hasTitle ? title1 : hotelName;
        var company = Clean(companyName);
        // Tên công ty đã nằm ở tiêu đề hoặc một dòng địa chỉ (kể cả dòng do địa chỉ tự xuống dòng) ⇒ không in lần hai; so sánh bỏ khoảng trắng đầu cuối, không phân biệt hoa thường.
        if (company is not null && (Same(company, name) || lines.SelectMany(line => line!.Split('\n')).Any(line => Same(company, line))))
            company = null;
        return new ReportDocumentHeader(name, string.Join("\n", lines), Phone: Clean(phone), TaxCode: Clean(taxCode), CompanyName: company, Email: Clean(email));
    }

    /// <summary>
    /// Hàm làm gì: đầu trang của MỘT khách sạn (thực thể) — gọi <see cref="HotelHeader(string?, string?, string?, string?, string?, string?, string?, string?)"/> với tên, địa chỉ, tiêu đề công ty 1 / 2, mã số thuế, điện thoại, email, tên công ty
    /// (F-02-01). Tham số: <paramref name="hotel"/> — khách sạn. Trả về: đầu trang (chưa có logo). Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotel">Khách sạn.</param>
    /// <returns>Đầu trang bản in.</returns>
    public static ReportDocumentHeader HotelHeader(Hotel hotel)
    {
        ArgumentNullException.ThrowIfNull(hotel);
        return HotelHeader(hotel.Name, hotel.Address, hotel.CompanyReportTitle1, hotel.CompanyReportTitle2, hotel.TaxCode, hotel.Phone, hotel.Email, hotel.CompanyName);
    }

    /// <summary>
    /// Hàm làm gì: đầu trang đã có chữ nào để in chưa (tên, địa chỉ, điện thoại, mã số thuế, tên công ty hay email). Tham số: <paramref name="header"/> — đầu trang. Trả về: <c>true</c> khi có ít nhất một trường có chữ;
    /// đầu trang trống (chưa xác định được khách sạn) ⇒ <c>false</c> để nơi gọi giữ đầu trang do bộ dựng của từng bản in. Tác dụng phụ: không.
    /// </summary>
    /// <param name="header">Đầu trang.</param>
    /// <returns>Có chữ hay không.</returns>
    public static bool HasHeaderContent(ReportDocumentHeader header)
    {
        ArgumentNullException.ThrowIfNull(header);
        return new[] { header.Name, header.Address, header.Phone, header.TaxCode, header.CompanyName, header.Email }.Any(text => !string.IsNullOrWhiteSpace(text));
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static bool Same(string a, string? b) => b is not null && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}
