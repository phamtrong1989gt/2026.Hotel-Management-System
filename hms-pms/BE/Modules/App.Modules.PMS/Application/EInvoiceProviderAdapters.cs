using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Danh sách bộ chuyển đổi ĐÃ CÀI của giai đoạn 1 (<c>MINVOICE</c>, <c>FAST</c>, <c>VIETTEL</c>) — khai báo tĩnh, không sửa ở màn hình (R-09-04-5, -8, -26).
/// Nguồn: <c>doc/modules/MOD-09_hoa-don-dien-tu/06_tich-hop.md</c> «Bảng khả năng của ba bộ chuyển đổi» (BR-M09-111, D81). Khả năng bảng ghi «không có (KC)» được khai KHÔNG có (DC-21: khả năng chưa xác nhận khai là không có);
/// ô khác chép đúng giá trị bảng kèm mức bằng chứng. Thêm nhà cung cấp = thêm một khai báo ở đây.
/// </summary>
public static class EInvoiceProviderAdapters
{
    /// <summary>Mã bộ chuyển đổi M-Invoice.</summary>
    public const string MInvoice = "MINVOICE";

    /// <summary>Mã bộ chuyển đổi FAST.</summary>
    public const string Fast = "FAST";

    /// <summary>Mã bộ chuyển đổi Viettel.</summary>
    public const string Viettel = "VIETTEL";

    /// <summary>Mã bộ chuyển đổi GIẢ LẬP (module #34, DEV CHỐT 2 của A-144) — không gọi mạng, CHỈ cấu hình nhãn môi trường Thử (Thật ⇒ từ chối khi lưu cấu hình và khi ký / phát hành).</summary>
    public const string Simulator = "SIMULATOR";

    /// <summary>Tên khoá riêng bị khoá sau khi cấu hình đã có hoá đơn dùng (R-09-04-16).</summary>
    public const string AccountTaxCodeKey = "AccountTaxCode";

    private const string Ct = "CT";
    private const string Vc = "VC";
    private const string Tl = "TL";
    private const string Kc = "KC";

    // Mỗi hàng: (số, tên, MINVOICE, FAST, VIETTEL) — mỗi ô (có/không, mô tả, bằng chứng). Một bảng DUY NHẤT để đối chiếu với tài liệu nguồn.
    private static readonly CapabilityRow[] Rows =
    [
        new("1", "Kiểu phát hành",
            new(null, "Hai bước: lệnh tạo nháp rồi lệnh ký", "CT, VC"), new(null, "Một bước: một lệnh ký và phát hành", Ct), new(null, "Một bước: một lệnh tạo, ký bằng HSM và phát hành", Ct)),
        new("2", "Tra cứu",
            new(false, "Không có", Kc), new(true, "Theo IssueRequestId (khoá Key)", Vc), new(true, "Theo IssueRequestId (transactionUuid, hiệu lực 3 ngày); quá hạn thì theo số hoá đơn và khoảng ngày", Tl)),
        new("3a", "Huỷ hoá đơn đã phát hành",
            new(false, "Không có", Kc), new(true, "Theo khoá Key", Vc), new(false, "Không có", Kc)),
        new("3b", "Điều chỉnh hoá đơn",
            new(false, "Không có", Kc), new(false, "Không có", Kc), new(false, "Không có", Kc)),
        new("3c", "Thay thế hoá đơn",
            new(false, "Không có", Kc), new(false, "Không có", Kc), new(false, "Không có", Kc)),
        new("4", "Số thuế suất tối đa mỗi hoá đơn",
            new(null, "Nhiều", Vc), new(null, "Một", Vc), new(null, "Nhiều, có tổng theo từng mức", Tl)),
        new("5", "Loại thuế suất gửi được",
            new(null, "0%, 5%, 8%, 10%, không chịu thuế, không kê khai", Tl), new(null, "8%, 10%", Vc), new(null, "0%, 5%, 8%, 10%", Tl)),
        new("6", "Dòng chiết khấu",
            new(null, "Số âm, dòng tính chất chiết khấu", Vc), new(null, "Số dương, dòng chiết khấu riêng kèm tổng chiết khấu ở đầu hoá đơn", Vc), new(null, "Số dương, bỏ số lượng và đơn giá, kèm cờ dòng giảm", Vc)),
        new("7", "Mã hàng từng dòng",
            new(null, "Cần", Vc), new(null, "Cần", Vc), new(null, "Không cần", Ct)),
        new("8", "Số dòng tối đa mỗi hoá đơn",
            new(null, "Không khai; dùng trần số dòng ở Thiết lập", null), new(null, "Không khai; dùng trần số dòng ở Thiết lập", null), new(null, "Không khai; dùng trần số dòng ở Thiết lập", null)),
        new("9", "Ngoại tệ",
            new(false, "Không nhận (chỉ VND)", Vc), new(false, "Không nhận (chỉ VND)", Vc), new(false, "Không nhận (chỉ VND)", Vc)),
        new("10", "Trường người mua mở rộng",
            new(true, "Nhận số căn cước, số hộ chiếu, mã đơn vị quan hệ ngân sách", Vc), new(false, "Không nhận", Vc), new(false, "Không nhận", Vc)),
        new("11", "Nhà cung cấp tự gửi email người mua",
            new(true, "Có (chưa xác nhận; khai có để không gửi trường email)", null), new(false, "Không", Vc), new(true, "Có, khi có email người mua và người bán đã cấu hình email trên cổng", Tl)),
        new("12", "Trả mã của cơ quan thuế",
            new(false, "Không trả", Vc), new(false, "Không trả", Vc), new(true, "Trả (chỉ ở V-Invoice)", Ct)),
        new("13", "Kiểu xác thực",
            new(null, "Token: đăng nhập rồi gửi token ở header Bearer", Ct), new(null, "Mỗi lệnh gửi header và mã băm, không token", Ct), new(null, "Token: đăng nhập rồi gửi token ở header Cookie", Ct)),
        new("14", "Khoá cấu hình",
            new(null, "ApiUsername, ApiSecret, MaDvcs, AccountTaxCode (đều bắt buộc)", null),
            new(null, "ApiUsername, ApiSecret, ProxyCode, ClientCode, UnitCode, CustomerCode (mặc định KVL), AccountTaxCode (đều bắt buộc)", null),
            new(null, "ApiUsername, ApiSecret, AccountTaxCode (bắt buộc); InvoiceTypeCode (không bắt buộc, mặc định 1)", null)),
        new("15", "Người bán",
            new(null, "Theo tài khoản", Vc), new(null, "Theo tài khoản", Vc), new(null, "Theo tài khoản", Ct)),
        new("16", "Khoá chống trùng và thời hạn",
            new(false, "Không nhận khoá; chống trùng nhờ mã tham chiếu của lệnh tạo nháp", null), new(true, "Key bằng IssueRequestId; không khai thời hạn", Ct), new(true, "transactionUuid bằng IssueRequestId (tối đa 36 ký tự, hiệu lực 3 ngày)", Ct)),
        new("17", "Kiểm tra kết nối",
            new(true, "Có: lệnh đăng nhập", Ct), new(false, "Không có lệnh chỉ đọc đã biết", Kc), new(true, "Có: lệnh đăng nhập", Ct)),
        new("18", "Dung sai thành tiền và số lẻ đơn giá",
            new(null, "Không khai", null), new(null, "Không khai", null), new(null, "Dung sai 1 đồng; đơn giá 2 chữ số thập phân", Ct)),
        new("19", "Mã chính và khoá tham chiếu",
            new(null, "Mã chính hoadon68_id; khoá tham chiếu id, hoadon68_id, inv_invoiceAuth_id, inv_originalId", null), new(null, "Mã chính Key; không có khoá tham chiếu", null),
            new(null, "Mã chính invoiceNo ghép ký hiệu và số; khoá tham chiếu invoiceNo, templateCode, issueDate", null)),
        new("20", "Xem file hoá đơn",
            new(null, "Xem trước nháp: không; xem hoá đơn đã phát hành: có (tải PDF theo mã)", "KC, VC"), new(null, "Xem trước nháp: có; xem hoá đơn đã phát hành: có, theo mã tra cứu", "CT, VC"),
            new(null, "Xem trước nháp: có; xem hoá đơn đã phát hành: có, theo số hoá đơn, mẫu số và giờ phát hành", "CT, VC")),
    ];

    /// <summary>Mọi bộ chuyển đổi đã cài, theo thứ tự khai.</summary>
    public static IReadOnlyList<EInvoiceProviderAdapter> All { get; } =
    [
        new(MInvoice, RequiresUsername: true, RequiresSecret: true, SupportsConnectionTest: true,
            [ETaxRateType.Percent0, ETaxRateType.Percent5, ETaxRateType.Percent8, ETaxRateType.Percent10, ETaxRateType.KCT_KhongChiuThue, ETaxRateType.KKKNT_KhongKeKhai],
            [new("MaDvcs", true), new(AccountTaxCodeKey, true)],
            CapabilitiesOf(row => row.MInvoiceCell)),
        new(Fast, RequiresUsername: true, RequiresSecret: true, SupportsConnectionTest: false,
            [ETaxRateType.Percent8, ETaxRateType.Percent10],
            [new("ProxyCode", true), new("ClientCode", true), new("UnitCode", true), new("CustomerCode", true, DefaultValue: "KVL"), new(AccountTaxCodeKey, true)],
            CapabilitiesOf(row => row.FastCell)),
        new(Viettel, RequiresUsername: true, RequiresSecret: true, SupportsConnectionTest: true,
            [ETaxRateType.Percent0, ETaxRateType.Percent5, ETaxRateType.Percent8, ETaxRateType.Percent10],
            [new(AccountTaxCodeKey, true), new("InvoiceTypeCode", false, DefaultValue: "1")],
            CapabilitiesOf(row => row.ViettelCell)),
    ];

    /// <summary>Bộ chuyển đổi chỉ dùng với cấu hình nhãn Thử (chỉ THÊM — #34 review vòng 1 mục 13; tách khỏi <see cref="All"/> để danh sách nhà cung cấp THẬT không đổi).</summary>
    public static IReadOnlyList<EInvoiceProviderAdapter> TestOnly { get; } =
    [
        // Chỉ THÊM (review vòng 1 mục 13): bộ giả lập của module hoá đơn #34 (EInvoiceSimulatorAdapter) — một bước, đủ khả năng, không khoá riêng, không gọi mạng.
        new(Simulator, RequiresUsername: false, RequiresSecret: false, SupportsConnectionTest: false,
            Enum.GetValues<ETaxRateType>(),
            [],
            Rows.Select(row => new EInvoiceProviderCapability(row.Code, row.Name, SimulatorSupported(row.Code), "Giả lập: không gọi nhà cung cấp, chỉ dùng chạy thử với cấu hình nhãn Thử", null)).ToList()),
    ];

    /// <summary>Mọi bộ chuyển đổi chọn được khi khai cấu hình: nhà cung cấp thật rồi bộ chỉ dùng thử.</summary>
    public static IReadOnlyList<EInvoiceProviderAdapter> Catalog { get; } = [.. All, .. TestOnly];

    /// <summary>Hàm làm gì: bộ chuyển đổi chỉ được dùng với cấu hình nhãn Thử (bộ giả lập). Tham số: <paramref name="providerCode"/>. Trả về: true với SIMULATOR. Tác dụng phụ: không.</summary>
    /// <param name="providerCode">Mã nhà cung cấp.</param>
    /// <returns>Chỉ nhãn Thử.</returns>
    public static bool IsTestOnly(string? providerCode) => string.Equals(providerCode, Simulator, StringComparison.Ordinal);

    /// <summary>Khả năng có / không của bộ giả lập theo số khả năng (ô mô tả ⇒ null).</summary>
    private static bool? SimulatorSupported(string code) => code switch
    {
        "2" or "3a" or "3b" or "3c" or "6" or "12" => true,
        "9" or "10" or "11" or "16" or "17" => false,
        _ => null,
    };

    /// <summary>Hàm làm gì: tra bộ chuyển đổi theo mã ĐÚNG CHỮ (chọn trong danh sách, không nhập tự do — R-09-04-5). Tham số: <paramref name="providerCode"/> — mã. Trả về: khai báo hoặc <c>null</c> khi chưa cài. Tác dụng phụ: không.</summary>
    /// <param name="providerCode">Mã nhà cung cấp.</param>
    /// <returns>Khai báo hoặc null.</returns>
    public static EInvoiceProviderAdapter? Find(string? providerCode)
        => Catalog.FirstOrDefault(x => string.Equals(x.ProviderCode, providerCode, StringComparison.Ordinal));

    private static List<EInvoiceProviderCapability> CapabilitiesOf(Func<CapabilityRow, Cell> pick)
        => Rows.Select(row => new EInvoiceProviderCapability(row.Code, row.Name, pick(row).IsSupported, pick(row).Description, pick(row).Evidence)).ToList();

    private sealed record Cell(bool? IsSupported, string Description, string? Evidence);

    private sealed record CapabilityRow(string Code, string Name, Cell MInvoiceCell, Cell FastCell, Cell ViettelCell);
}
