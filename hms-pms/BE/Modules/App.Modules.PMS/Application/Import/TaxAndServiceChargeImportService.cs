using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel mức thuế phí (MOD-02 · F-02-13 — api.yaml <c>Import</c>, A1-31) qua khung lõi <see cref="CatalogImportBase{TCreateCmd}"/>: MỘT spec (hai cột Loại · Mức (%) ↔ <see cref="CreateTaxAndServiceChargeCommand"/>) + <c>Create</c> của
/// <see cref="ITaxAndServiceChargeService"/> — mọi guard (miền Loại, miền Mức THEO Loại, trùng cặp TRONG khách sạn, nhật ký + CreatedDate / CreatedUser) đi CÙNG MỘT đường với hộp Thêm. CHỈ THÊM mới, không cập nhật mức có sẵn; Trạng thái luôn Sử dụng (R-02-13-9).
/// <para><b>Đi qua H1 (phạm vi khách sạn):</b> tệp KHÔNG có cột khách sạn; mỗi dòng ghi bằng <c>ITaxAndServiceChargeService.Create</c> ⇒ <c>HotelScopedRepository.AddAsync</c> gán <c>HotelId</c> từ vai trò (A-83); lượt «Kiểm tra» kiểm trùng bằng
/// <see cref="ITaxAndServiceChargeRepository"/> CÓ PHẠM VI ⇒ so trong khách sạn đang làm việc. Test <c>Modules.TaxAndServiceCharge/TaxAndServiceChargeImportScopeTests</c> khoá điều này.</para>
/// <para><b>MỘT đường đọc ô cho CẢ HAI lượt (lessons #3 — «Kiểm tra» và «Nhập» PHẢI cho cùng kết quả trên cùng tệp):</b> hai cột đều có <see cref="ImportColumn.Resolver"/> ngay trong <see cref="GetImportSpec"/> (đọc CHỮ của ô: Loại qua <c>ParseType</c>,
/// Mức qua <c>ParsePercent</c> = <see cref="NormalizeNumber"/>, cùng cách chuẩn hoá của <c>ExcelImportService</c>) nên khung KHÔNG dùng bước quy đổi theo kiểu (vốn lấy giá trị SỐ của ô, khác chữ hiện ra). Ô có «%» bị từ chối ở cả hai lượt
/// (ô định dạng Phần trăm có giá trị 0,05 nhưng hiện «5%» — không đoán ý); chữ dạng «0,100» (ô SỐ định dạng 3 chữ số thập phân) cũng bị từ chối vì dễ bị đọc thành 100. Lượt «Kiểm tra» chỉ THÊM bước kiểm cặp ở <see cref="WithPairCheck"/>, bọc quanh CHÍNH hai resolver đó.</para>
/// <para>RD-76-OPTOUT: UNIQUE theo CẶP (Loại, Mức) — <c>WithDuplicateCheck</c> của khung chỉ nhận MỘT cột chuỗi nên lượt «Kiểm tra» tự kiểm cặp ở <see cref="BuildImportSpec"/> (miền Mức theo Loại + trùng CSDL của khách sạn + trùng giữa các dòng trong tệp) [GAP G1 — decisions #13].</para>
/// Đăng ký keyed <c>"TaxAndServiceCharge"</c> (= tên controller) ở <c>PmsModule</c>, controller nhận bằng <c>[FromKeyedServices("TaxAndServiceCharge")]</c>. Quyền Edit (nhập = thêm dòng; khung không có quyền Import riêng). Trần số dòng = mặc định khung (2000).
/// Khung nhập từng dòng hợp lệ khi <c>dryRun = false</c>, bỏ qua dòng lỗi.
/// </summary>
public sealed class TaxAndServiceChargeImportService : CatalogImportBase<CreateTaxAndServiceChargeCommand>
{
    /// <summary>
    /// Dạng chữ MƠ HỒ của cột Mức: đúng MỘT dấu «.» hoặc «,» rồi ĐÚNG 3 chữ số (vd «0,100», «5.000», «7,555»). Mức không bao giờ cần phân cách nghìn và không bao giờ quá 2 chữ số thập phân (R-02-13-4) nên dạng này luôn là LỖI hoặc ô SỐ nhỏ hơn 1
    /// định dạng 3 chữ số thập phân (<c>0.000</c>) trên máy chủ dấu-phẩy-thập-phân — chữ hiện «0,100» mà <see cref="NormalizeNumber"/> coi «,» là phân cách nghìn ⇒ 100 (ghi sai LẶNG LẼ: Phí dịch vụ 100%). Bị TỪ CHỐI ở cả hai lượt (cùng một resolver).
    /// Giới hạn của cách đọc CHỮ (resolver không thấy giá trị số của ô như bước quy đổi theo kiểu của lõi — R4e-m2); việc đọc giá trị SỐ ở resolver là việc của lõi (backlog.md).
    /// </summary>
    private static readonly Regex AmbiguousThreeDecimals = new(@"^\s*[+-]?[0-9]+[.,][0-9]{3}\s*$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // RD-76-OPTOUT: UNIQUE theo CẶP cột (Loại, Mức) — WithDuplicateCheck của khung chỉ nhận MỘT cột chuỗi; lượt «Kiểm tra» tự kiểm cặp ở WithPairCheck (miền Mức theo Loại + trùng CSDL của khách sạn + trùng trong tệp).
    /// <summary>Giá trị thay ô trống ở lượt «Kiểm tra» — để bộ kiểm cặp luôn nhận ĐỦ hai nửa mỗi dòng (ô trống vẫn vào <see cref="ImportColumn.Resolver"/> và báo «bắt buộc»).</summary>
    private const string BlankCell = "\u0001";

    private readonly ITaxAndServiceChargeService _service;
    private readonly ITaxAndServiceChargeRepository _repository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập với dịch vụ Excel của lõi, dịch vụ mức thuế phí (đường ghi từng dòng) và repository có phạm vi (kiểm trùng cặp ở lượt mô phỏng). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Dịch vụ đọc / ghi Excel nhập của lõi.</param>
    /// <param name="service">Dịch vụ mức thuế phí — <c>Create</c> là đường ghi mỗi dòng.</param>
    /// <param name="repository">Repository mức thuế phí (có phạm vi khách sạn) — để lượt «Kiểm tra» báo trùng cặp như lượt «Nhập» (RD-76 / R85).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public TaxAndServiceChargeImportService(IExcelImportService excel, ITaxAndServiceChargeService service, ITaxAndServiceChargeRepository repository, ILogger<TaxAndServiceChargeImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>
    /// Hàm làm gì: khai mẫu nhập — hai cột Loại · Mức (%), cả hai bắt buộc (prep-prompt mục 3). Loại nhận tên / nhãn / số 0–1; Mức nhận số (dấu phẩy hoặc chấm thập phân). Cả hai cột đọc CHỮ của ô bằng resolver riêng — dùng chung cho lượt «Kiểm tra» và lượt «Nhập».
    /// Trả về: spec dùng cho cả tệp mẫu lẫn đọc tệp. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Spec nhập của mức thuế phí.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Mức thuế phí",
        TemplateFileName = "mau-nhap-muc-thue-phi",
        Notes =
        [
            "Mẫu nhập Mức thuế phí — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; cặp (Loại, Mức) không được trùng mức đã có của khách sạn (kể cả mức đang ngừng sử dụng). Mức được thêm vào khách sạn đang làm việc, ở trạng thái Sử dụng.",
            "Loại: " + ImportHints.EnumChoices(typeof(ETaxServiceChargeType)) + " — nhập tên, nhãn hoặc số 0–1. Mức (%): thuế chỉ 0, 5, 8 hoặc 10; phí dịch vụ từ 0 đến 100, tối đa 2 chữ số thập phân; nhập SỐ THƯỜNG (5 hoặc 7,5), không kèm ký hiệu %, không định dạng ô kiểu Phần trăm và không để ô hiện 3 chữ số thập phân (vd 0,100).",
        ],
        Columns =
        [
            new() { Header = "Loại", Property = nameof(CreateTaxAndServiceChargeCommand.Type), Required = true, Example = "ServiceCharge", Note = "Tax (Thuế) / ServiceCharge (Phí dịch vụ) hoặc 0–1", Resolver = ResolveTypeAsync },
            new() { Header = "Mức (%)", Property = nameof(CreateTaxAndServiceChargeCommand.Percentage), Required = true, Example = "7.5", Note = "Thuế: 0, 5, 8, 10 · Phí dịch vụ: 0–100, tối đa 2 chữ số thập phân · số thường, không kèm %", Resolver = ResolvePercentAsync },
        ],
    };

    /// <summary>
    /// RD-76 / R85: lượt «Kiểm tra» (dryRun) cũng báo miền Mức theo Loại, trùng cặp (Loại, Mức) với CSDL (TRONG khách sạn của vai trò — repository có phạm vi) và trùng giữa các dòng trong tệp, như lượt «Nhập».
    /// Lượt «Nhập» dùng spec gốc (cùng hai resolver đọc ô): mỗi dòng đi qua <c>Create</c> (cùng các kiểm này).
    /// </summary>
    /// <param name="dryRun">true = lượt mô phỏng, không ghi.</param>
    /// <returns>Spec của lượt này.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun ? WithPairCheck(GetImportSpec()) : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ qua <c>Create</c> của dịch vụ (cùng guard với hộp Thêm; <c>HotelId</c> từ vai trò). Trả về: <c>null</c> khi thành công, hoặc câu báo lỗi của dòng.</summary>
    /// <param name="command">Lệnh thêm dựng từ dòng Excel.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = thành công; ngược lại thông báo lỗi dòng.</returns>
    protected override async Task<string?> CreateAsync(CreateTaxAndServiceChargeCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));

    /// <summary>
    /// Hàm làm gì: gắn bộ kiểm CẶP (Loại, Mức) vào hai cột của lượt «Kiểm tra», BỌC QUANH chính hai resolver đọc ô của <see cref="GetImportSpec"/> (không đọc ô lần thứ hai bằng cách khác). Mỗi dòng gọi ĐỦ hai resolver (ô trống nhận
    /// <see cref="BlankCell"/> qua <see cref="ImportColumn.DefaultValue"/> ⇒ báo «bắt buộc» ngay trong resolver) — nửa gọi SAU (theo thứ tự cột trong tệp) biết cả hai nửa nên kiểm miền Mức theo Loại, trùng trong tệp rồi trùng CSDL,
    /// trả lỗi của dòng (câu trùng GIỐNG lượt «Nhập»: «Mức này đã tồn tại»). Trả về: spec đã gắn. Tác dụng phụ: giữ trạng thái đã thấy của MỘT lượt kiểm trong bộ đóng.
    /// </summary>
    /// <param name="spec">Spec gốc.</param>
    /// <returns>Spec có bộ kiểm cặp.</returns>
    private ImportSpec WithPairCheck(ImportSpec spec)
    {
        var typeColumn = spec.Columns.First(c => c.Property == nameof(CreateTaxAndServiceChargeCommand.Type));
        var percentColumn = spec.Columns.First(c => c.Property == nameof(CreateTaxAndServiceChargeCommand.Percentage));
        var innerType = typeColumn.Resolver!;
        var innerPercent = percentColumn.Resolver!;
        typeColumn.DefaultValue = BlankCell;
        percentColumn.DefaultValue = BlankCell;

        var seen = new HashSet<(ETaxServiceChargeType, decimal)>();
        ETaxServiceChargeType? rowType = null;
        decimal? rowPercent = null;
        var typeSeen = false;
        var percentSeen = false;

        async Task<string?> PairErrorAsync(CancellationToken ct)
        {
            var (type, percent) = (rowType!.Value, TaxAndServiceChargeRules.Normalize(rowPercent!.Value));
            var domain = TaxAndServiceChargeRules.ValidatePercentage(type, percent);
            if (domain is not null) return domain;
            if (!seen.Add((type, percent))) return TaxAndServiceChargeRules.MsgDuplicateLevel;   // dòng phía trên cùng tệp sẽ đã được ghi ở lượt «Nhập» ⇒ cùng câu «đã tồn tại»
            return await _repository.AnyAsync(x => x.Type == type && x.Percentage == percent, ct) ? TaxAndServiceChargeRules.MsgDuplicateLevel : null;
        }

        typeColumn.Resolver = async (raw, ct) =>
        {
            if (typeSeen) { typeSeen = percentSeen = false; rowType = null; rowPercent = null; }   // dòng mới bắt đầu (phòng trạng thái thừa)
            typeSeen = true;
            var (value, error) = await innerType(raw, ct);
            rowType = value is ETaxServiceChargeType parsedType ? parsedType : null;
            if (error is not null) return (null, error);
            if (!percentSeen) return (value, null);

            var pair = rowPercent is null ? null : await PairErrorAsync(ct);
            typeSeen = percentSeen = false;
            return pair is null ? (value, null) : (null, pair);
        };

        percentColumn.Resolver = async (raw, ct) =>
        {
            if (percentSeen) { typeSeen = percentSeen = false; rowType = null; rowPercent = null; }
            percentSeen = true;
            var (value, error) = await innerPercent(raw, ct);
            rowPercent = value is decimal parsedPercent ? parsedPercent : null;
            if (error is not null) return (null, error);
            if (!typeSeen) return (value, null);

            var pair = rowType is null ? null : await PairErrorAsync(ct);
            typeSeen = percentSeen = false;
            return pair is null ? (value, null) : (null, pair);
        };
        return spec;
    }

    /// <summary>Hàm làm gì: resolver của cột Loại (dạng <see cref="ImportColumn.Resolver"/>) — bọc <see cref="ParseType"/>. Tham số: <paramref name="raw"/> chữ trong ô; <paramref name="ct"/> không dùng. Trả về: (giá trị, lỗi) cho khung.</summary>
    /// <param name="raw">Chữ trong ô.</param>
    /// <param name="ct">Mã thông báo huỷ (không dùng).</param>
    /// <returns>Cặp (giá trị, lỗi) theo hợp đồng resolver.</returns>
    private static Task<(object? Value, string? Error)> ResolveTypeAsync(string raw, CancellationToken ct)
    {
        var (value, error) = ParseType(raw);
        return Task.FromResult<(object?, string?)>((value, error));
    }

    /// <summary>Hàm làm gì: resolver của cột Mức (%) (dạng <see cref="ImportColumn.Resolver"/>) — bọc <see cref="ParsePercent"/>. Tham số: <paramref name="raw"/> chữ trong ô; <paramref name="ct"/> không dùng. Trả về: (giá trị, lỗi) cho khung.</summary>
    /// <param name="raw">Chữ trong ô.</param>
    /// <param name="ct">Mã thông báo huỷ (không dùng).</param>
    /// <returns>Cặp (giá trị, lỗi) theo hợp đồng resolver.</returns>
    private static Task<(object? Value, string? Error)> ResolvePercentAsync(string raw, CancellationToken ct)
    {
        var (value, error) = ParsePercent(raw);
        return Task.FromResult<(object?, string?)>((value, error));
    }

    /// <summary>
    /// Hàm làm gì: quy đổi ô Loại thành <see cref="ETaxServiceChargeType"/> — nhận SỐ 0–1, TÊN (Tax · ServiceCharge) hoặc NHÃN (Thuế · Phí dịch vụ) không phân biệt hoa thường / dấu (cùng cách quy đổi enum của lõi). Tham số: <paramref name="raw"/> — chữ trong ô.
    /// Trả về: (loại, null) hoặc (null, câu báo lỗi nêu các giá trị hợp lệ). Tác dụng phụ: không.
    /// </summary>
    /// <param name="raw">Chữ trong ô.</param>
    /// <returns>Loại đã quy đổi hoặc lỗi.</returns>
    private static (ETaxServiceChargeType? Value, string? Error) ParseType(string raw)
    {
        var text = raw.Trim();
        if (text == BlankCell || text.Length == 0)
            return (null, ResponseMessages.Import.RequiredCell("Loại"));
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            return number is >= 0 and <= byte.MaxValue && Enum.IsDefined(typeof(ETaxServiceChargeType), (byte)number) ? ((ETaxServiceChargeType)(byte)number, null) : (null, BadType());

        var key = Fold(text);
        foreach (var type in Enum.GetValues<ETaxServiceChargeType>())
        {
            if (key.Length > 0 && (Fold(type.ToString()) == key || Fold(type.ToDisplayName()) == key))   // nhãn [Display] lấy bằng ToDisplayName của lõi
                return (type, null);
        }
        return (null, BadType());
    }

    /// <summary>
    /// Hàm làm gì: quy đổi ô Mức (%) thành số — đọc CHỮ của ô, chuẩn hoá bằng <see cref="NormalizeNumber"/> (cùng bộ của <c>ExcelImportService</c>), rồi parse bất biến như lõi. Ô có «%» bị TỪ CHỐI (không đoán: ô định dạng Phần trăm có giá trị 0,05 nhưng hiện «5%»); chữ có DẠNG một dấu «.» / «,» + đúng 3 chữ số (<see cref="AmbiguousThreeDecimals"/>) cũng bị TỪ CHỐI.
    /// Dùng cho CẢ HAI lượt «Kiểm tra» / «Nhập» nên hai lượt không lệch nhau. Tham số: <paramref name="raw"/> — chữ trong ô. Trả về: (số, null) hoặc (null, câu báo lỗi). Miền theo Loại kiểm ở bộ kiểm cặp (lượt «Kiểm tra») / <c>Create</c> (lượt «Nhập»). Tác dụng phụ: không.
    /// </summary>
    /// <param name="raw">Chữ trong ô.</param>
    /// <returns>Số đã quy đổi hoặc lỗi.</returns>
    private static (decimal? Value, string? Error) ParsePercent(string raw)
    {
        var text = raw.Trim();
        if (text == BlankCell || text.Length == 0)
            return (null, ResponseMessages.Import.RequiredCell("Mức (%)"));
        if (text.Contains('%'))
            return (null, "Mức (%): nhập số thường (vd 5 hoặc 7,5), không kèm ký hiệu % hay định dạng ô kiểu Phần trăm");
        if (AmbiguousThreeDecimals.IsMatch(text))
            return (null, "Mức (%): ô có 3 chữ số thập phân gây nhầm với dấu nghìn — đổi định dạng ô về Chuẩn / tối đa 2 chữ số thập phân");

        return decimal.TryParse(NormalizeNumber(text), NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? (value, null)
            : (null, ResponseMessages.Import.BadNumber("Mức (%)"));
    }

    /// <summary>
    /// Hàm làm gì: chuẩn hoá chữ số kiểu Việt / Anh về dạng bất biến — BẢN SAO của <c>ExcelImportService.NormalizeNumber</c> (module PMS không tham chiếu Platform nên không gọi được; test <c>TaxAndServiceChargeImportConsistencyTests</c> khoá hai bản cho cùng kết quả trên bộ ca).
    /// Có cả '.' và ',' ⇒ dấu đứng SAU là thập phân; chỉ ',' ⇒ một dấu theo sau đúng 3 chữ số = phân cách nghìn, còn lại là thập phân; chỉ '.' ⇒ nhiều dấu = nghìn, một dấu = thập phân. Tham số: <paramref name="raw"/> — chữ trong ô. Trả về: chuỗi số bất biến.
    /// </summary>
    /// <param name="raw">Chữ trong ô.</param>
    /// <returns>Chuỗi số đã chuẩn hoá.</returns>
    public static string NormalizeNumber(string raw)
    {
        var s = raw.Replace(" ", string.Empty);
        var lastDot = s.LastIndexOf('.');
        var lastComma = s.LastIndexOf(',');
        if (lastDot >= 0 && lastComma >= 0)
            return lastComma > lastDot ? s.Replace(".", string.Empty).Replace(',', '.') : s.Replace(",", string.Empty);
        if (lastComma >= 0)
        {
            var commas = s.Count(ch => ch == ',');
            var tail = s.Length - lastComma - 1;
            return commas == 1 && tail != 3 ? s.Replace(',', '.') : s.Replace(",", string.Empty);
        }
        if (lastDot >= 0 && s.Count(ch => ch == '.') > 1) return s.Replace(".", string.Empty);
        return s;
    }

    /// <summary>Hàm làm gì: câu báo ô Loại không hợp lệ, nêu các giá trị nhận được (R-02-13-2, TYPE_INVALID). Trả về: câu báo lỗi dòng.</summary>
    /// <returns>Câu báo lỗi dòng.</returns>
    private static string BadType() => ResponseMessages.Import.BadEnum("Loại", ImportHints.EnumChoices(typeof(ETaxServiceChargeType)));
}
