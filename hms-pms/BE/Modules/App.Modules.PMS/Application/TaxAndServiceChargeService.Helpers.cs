using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="TaxAndServiceChargeService"/> (chỉ hàm riêng — không phải API công khai): kiểm đầu vào Loại / Mức, đọc hai cột mặc định của khách sạn, chặn mức mặc định, ánh xạ DTO, dựng dòng nhật ký «trường: cũ → mới» (A-67).
/// Số / nhãn dùng hàm lõi (<c>ChangeLogText</c>, <c>ToDisplayName</c>) và hàm thuần <see cref="TaxAndServiceChargeRules"/>.
/// </summary>
public partial class TaxAndServiceChargeService
{
    /// <summary>
    /// Hàm làm gì: kiểm Loại + Mức của lệnh Thêm / Sửa — Loại bắt buộc và trong miền (<c>Enum.IsDefined</c>, R-02-13-2), Mức bắt buộc và trong miền THEO Loại (R-02-13-3/4/11).
    /// Tham số: <paramref name="type"/> / <paramref name="percentage"/> — giá trị lệnh (null = client bỏ trường); <paramref name="typeField"/> / <paramref name="percentageField"/> — khoá trường để FE đặt lỗi dưới đúng ô.
    /// Trả về: phản hồi lỗi kèm khoá trường, hoặc <c>null</c> = hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại từ lệnh.</param>
    /// <param name="percentage">Mức từ lệnh.</param>
    /// <param name="typeField">Khoá trường Loại.</param>
    /// <param name="percentageField">Khoá trường Mức.</param>
    /// <returns>Phản hồi lỗi hoặc <c>null</c>.</returns>
    private static APIResponse<TaxAndServiceChargeDTO>? ValidateInput(ETaxServiceChargeType? type, decimal? percentage, string typeField, string percentageField)
    {
        if (type is null)
            return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, "Loại không được để trống", typeField);
        if (!Enum.IsDefined(type.Value))
            return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, TaxAndServiceChargeRules.MsgTypeInvalid, typeField);
        if (percentage is null)
            return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, "Mức (%) không được để trống", percentageField);

        var message = TaxAndServiceChargeRules.ValidatePercentage(type.Value, percentage.Value);
        return message is null ? null : APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, message, percentageField);
    }

    /// <summary>Hàm làm gì: dựng phản hồi «Mức này đã tồn tại» (R-02-13-6) kèm khoá trường <c>Percentage</c> — dùng chung kiểm trước khi ghi và bắt lỗi trùng khoá của chỉ mục duy nhất. Trả về: phản hồi lỗi.</summary>
    /// <returns>Phản hồi lỗi trùng cặp.</returns>
    private static APIResponse<TaxAndServiceChargeDTO> DuplicateResponse()
        => APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, TaxAndServiceChargeRules.MsgDuplicateLevel, nameof(TaxAndServiceCharge.Percentage));

    /// <summary>
    /// Hàm làm gì: đọc hai cột mặc định (<c>DefaultTaxRate</c>, <c>DefaultServiceCharge</c>) của khách sạn ĐANG LÀM VIỆC — khách sạn lấy từ ngữ cảnh request (đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c>, fail-closed); MỘT truy vấn.
    /// Tham số: <paramref name="ct"/> — mã thông báo huỷ. Trả về: (thuế mặc định, phí dịch vụ mặc định), mỗi giá trị null khi chưa đặt. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hai mức mặc định của khách sạn.</returns>
    private async Task<(decimal? Tax, decimal? ServiceCharge)> LoadHotelDefaultsAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotelRepository.GetByIdAsync(hotelId, cancellationToken: ct);
        return (hotel?.DefaultTaxRate, hotel?.DefaultServiceCharge);
    }

    /// <summary>
    /// Hàm làm gì: kiểm luật CHẶN của Sửa dựa trên mức mặc định của khách sạn — gọi TRONG giao dịch ghi, TRƯỚC khi gán giá trị mới (cần Loại / Mức CŨ). Mức LÀ MẶC ĐỊNH mà đổi Loại, đổi Mức hoặc Status true → false ⇒ DEFAULT_LEVEL_LOCKED dưới ô bị chặn (R-02-13-10).
    /// Không phải mức mặc định ⇒ cho qua; bật lại Trạng thái (false → true) và Sửa không đổi gì KHÔNG bị chặn (đã loại ở nơi gọi).
    /// </summary>
    /// <param name="existing">Mức hiện có (chưa đổi).</param>
    /// <param name="retypes">Loại ĐỔI.</param>
    /// <param name="repercents">Mức ĐỔI.</param>
    /// <param name="deactivates">Trạng thái đổi true → false.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi lỗi kèm khoá trường, hoặc <c>null</c> = cho qua.</returns>
    private async Task<APIResponse<TaxAndServiceChargeDTO>?> CheckEditLockAsync(TaxAndServiceCharge existing, bool retypes, bool repercents, bool deactivates, CancellationToken ct)
    {
        if (!retypes && !repercents && !deactivates)
            return null;

        var (defaultTax, defaultCharge) = await LoadHotelDefaultsAsync(ct);
        if (!TaxAndServiceChargeRules.IsHotelDefault(existing.Type, existing.Percentage, defaultTax, defaultCharge))
            return null;

        var message = TaxAndServiceChargeRules.DefaultLockedMessage(existing.Type);
        var field = retypes ? nameof(TaxAndServiceCharge.Type) : repercents ? nameof(TaxAndServiceCharge.Percentage) : nameof(TaxAndServiceCharge.Status);
        return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, message, field);
    }

    /// <summary>
    /// Hàm làm gì: dựng bảng lỗi từng dòng cho thao tác hàng loạt — dòng LÀ MỨC MẶC ĐỊNH của khách sạn ⇒ DEFAULT_LEVEL_LOCKED (R-02-13-10); đọc Hotel MỘT lần cho cả lô (R53.R), không đọc khi lô rỗng.
    /// Tham số: <paramref name="entities"/> — các dòng cần kiểm; <paramref name="ct"/> — mã thông báo huỷ. Trả về: Id → lý do (chỉ dòng bị chặn). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="entities">Dòng cần kiểm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng bị chặn.</returns>
    private async Task<Dictionary<int, BatchActionFailure>> DefaultLevelFailuresAsync(IReadOnlyCollection<TaxAndServiceCharge> entities, CancellationToken ct)
    {
        if (entities.Count == 0)
            return [];

        var (defaultTax, defaultCharge) = await LoadHotelDefaultsAsync(ct);
        return entities
            .Where(e => TaxAndServiceChargeRules.IsHotelDefault(e.Type, e.Percentage, defaultTax, defaultCharge))
            .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = TaxAndServiceChargeRules.DefaultLockedMessage(e.Type), Code = CodeDefaultLocked });
    }

    /// <summary>
    /// Hàm làm gì: gắn <c>IsHotelDefault</c> (R-02-13-10) cho một trang DTO bằng MỘT lần đọc Hotel; trang rỗng ⇒ không đọc.
    /// Tham số: <paramref name="rows"/> — DTO của trang (có thể null); <paramref name="ct"/> — mã thông báo huỷ. Trả về: không. Tác dụng phụ: sửa tại chỗ <c>IsHotelDefault</c> của từng DTO; chỉ đọc CSDL.
    /// </summary>
    /// <param name="rows">DTO của trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task MarkHotelDefaultsAsync(List<TaxAndServiceChargeDTO>? rows, CancellationToken ct)
    {
        if (rows is null || rows.Count == 0)
            return;

        var (defaultTax, defaultCharge) = await LoadHotelDefaultsAsync(ct);
        foreach (var row in rows)
            row.IsHotelDefault = TaxAndServiceChargeRules.IsHotelDefault(row.Type, row.Percentage, defaultTax, defaultCharge);
    }

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="TaxAndServiceChargeDTO"/>, gắn <c>IsHotelDefault</c> và người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO đã gắn <c>IsHotelDefault</c>, <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<TaxAndServiceChargeDTO> ToDtoAsync(TaxAndServiceCharge entity, CancellationToken ct)
    {
        var dto = _mapper.Map<TaxAndServiceChargeDTO>(entity);
        await MarkHotelDefaultsAsync([dto], ct);
        await _userMapping.MapUserObjectAsync<TaxAndServiceChargeDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Loại, Mức (%), Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(TaxAndServiceCharge data)
        =>
        [
            $"Loại: {ChangeLogText.Empty} → {data.Type.ToDisplayName()}",
            $"Mức (%): {ChangeLogText.Empty} → {TaxAndServiceChargeRules.FormatPercentage(data.Percentage)}",
            $"Trạng thái: {ChangeLogText.Empty} → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với giá trị mới và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi gán giá trị mới lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="type">Loại mới.</param>
    /// <param name="percentage">Mức mới (đã chuẩn hoá).</param>
    /// <param name="status">Trạng thái mới.</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(TaxAndServiceCharge before, ETaxServiceChargeType type, decimal percentage, bool status)
    {
        var lines = new List<string>();
        if (before.Type != type)
            lines.Add($"Loại: {before.Type.ToDisplayName()} → {type.ToDisplayName()}");
        if (before.Percentage != percentage)
            lines.Add($"Mức (%): {TaxAndServiceChargeRules.FormatPercentage(before.Percentage)} → {TaxAndServiceChargeRules.FormatPercentage(percentage)}");
        if (before.Status != status)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(status, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }
}
