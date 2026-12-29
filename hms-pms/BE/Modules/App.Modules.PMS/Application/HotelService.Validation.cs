using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần LUẬT KIỂM dùng chung của <see cref="HotelService"/> (Thêm K77 và Sửa): tra đơn vị ở lõi, ngày hệ thống bắt đầu theo UTC+7, mức thuế phí mặc định, gắn người tạo / sửa vào DTO. Chỉ chứa hàm riêng (private) — không phải API công khai.
/// </summary>
public partial class HotelService
{
    /// <summary>Ngày hệ thống bắt đầu sớm nhất cho phép — 2000-01-01 (R-02-01-28).</summary>
    private static readonly DateTime MinStartDate = new(2000, 1, 1);

    /// <summary>Số ngày lùi tối đa KHÔNG cảnh báo — lùi QUÁ số này (&gt; 31 ngày) mới cảnh báo mềm (R-02-01-29).</summary>
    private const int MaxSilentBackdateDays = 31;

    /// <summary>Câu từ chối khi không có đơn vị hợp lệ mang mã (R-02-01-4; câu chữ [AI-PROPOSED] — PRD 5.4 bước 3).</summary>
    private const string MSG_DEPARTMENT_NOT_FOUND = "Chưa có đơn vị mang mã này ở SSO — hãy tạo đơn vị rồi chờ đồng bộ";

    /// <summary>Câu từ chối khi đơn vị CÓ ở SSO nhưng đang Ngừng sử dụng (R-02-01-4 đòi <c>Status</c> true) — [AI-PROPOSED], tách khỏi câu «chưa có đơn vị» để người dùng biết phải BẬT LẠI đơn vị chứ không phải tạo mới.</summary>
    private const string MSG_DEPARTMENT_INACTIVE = "Đơn vị mang mã này đang Ngừng sử dụng ở SSO — hãy bật lại đơn vị rồi chờ đồng bộ";

    /// <summary>Câu từ chối khi đơn vị đã gắn một khách sạn khác (PRD 9.2 [AI-PROPOSED]) — hai khách sạn cùng đơn vị là mất cô lập.</summary>
    private const string MSG_DEPARTMENT_TAKEN = "Đơn vị này đã gắn khách sạn khác";

    /// <summary>Câu từ chối khi mức mặc định không phải mức Sử dụng của khách sạn này (R-02-01-45).</summary>
    private const string MSG_DEFAULT_RATE_INVALID = "Chọn mức đang Sử dụng của khách sạn này";

    /// <summary>Câu từ chối khi thuế suất mặc định ngoài {0, 5, 8, 10} (R-02-01-46).</summary>
    private const string MSG_TAX_RATE_INVALID = "Thuế suất chỉ nhận 0, 5, 8 hoặc 10";

    /// <summary>Kết quả kiểm ngày hệ thống bắt đầu: lỗi CHẶN (hoặc <c>null</c>), cảnh báo mềm (hoặc <c>null</c>) và phần NGÀY theo UTC+7.</summary>
    /// <param name="Error">Lý do CHẶN; <c>null</c> khi hợp lệ.</param>
    /// <param name="Warning">Cảnh báo mềm «lùi quá 31 ngày»; <c>null</c> khi không có.</param>
    /// <param name="Date">Phần ngày (UTC+7) của ngày hệ thống bắt đầu.</param>
    private readonly record struct StartDateCheck(string? Error, string? Warning, DateTime Date);

    /// <summary>
    /// Hàm làm gì: tra đơn vị ở lõi theo mã: phải có ĐÚNG MỘT <c>adm.Department</c> mang mã (không phân biệt hoa thường), mã khác rỗng, <c>Status</c> true (không lọc <c>AppId</c> — R-02-01-4) và CHƯA gắn khách sạn nào
    /// (loại trừ khách sạn <paramref name="excludeHotelId"/> khi sửa). Tham số: <paramref name="code"/> — mã đã bỏ khoảng trắng; <paramref name="excludeHotelId"/> — Id khách sạn được phép đang giữ đơn vị (0 = không loại trừ); <paramref name="ct"/> — token huỷ.
    /// Trả về: (đơn vị, <c>null</c>) hoặc (<c>null</c>, lý do từ chối). Tác dụng phụ: đọc CSDL lõi + bảng Hotel (không ghi).
    /// </summary>
    /// <param name="code">Mã đơn vị.</param>
    /// <param name="excludeHotelId">Khách sạn được loại trừ khi kiểm «đã gắn khách sạn» (0 = không).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đơn vị hợp lệ hoặc lý do từ chối.</returns>
    private async Task<(DepartmentRef? Department, string? Error)> ResolveDepartmentAsync(string code, int excludeHotelId, CancellationToken ct)
    {
        var all = await _departments.ListAsync(ct);   // đọc THẲNG CSDL (không dùng cache — đơn vị mới đồng bộ từ SSO phải thấy ngay)
        var matches = all.Where(d => !string.IsNullOrWhiteSpace(d.Code) && string.Equals(d.Code.Trim(), code, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 0) return (null, MSG_DEPARTMENT_NOT_FOUND);
        // [Guard] Đơn vị cấp công ty KHÔNG gắn khách sạn, kể cả gọi thẳng API: khách sạn tạo rồi không xoá được (R-02-01-4; dev chốt 2026-12-28).
        if (HotelRules.IsCompanyDepartment(code)) return (null, HotelRules.CompanyDepartmentMessage);
        if (matches.Count > 1) return (null, "Có nhiều hơn một đơn vị mang mã này ở SSO — hãy sửa mã đơn vị rồi chờ đồng bộ");

        var department = matches[0];
        if (!department.IsActive) return (null, MSG_DEPARTMENT_INACTIVE);   // đơn vị CÓ nhưng Ngừng sử dụng ⇒ câu RIÊNG, không báo «chưa có đơn vị» gây hiểu lầm (R-02-01-4 đòi Status true)

        var taken = await _repository.AnyAsync(x => x.DepartmentMappingId == department.Id && x.Id != excludeHotelId, ct);
        return taken ? (null, MSG_DEPARTMENT_TAKEN) : (department, null);
    }

    /// <summary>
    /// Hàm làm gì: kiểm NGÀY HỆ THỐNG BẮT ĐẦU (R-02-01-27…29): lấy PHẦN NGÀY theo UTC+7 rồi so với ngày đồng hồ UTC+7 — lớn hơn hôm nay + 1 ⇒ CHẶN; trước 2000-01-01 ⇒ CHẶN (không hiện cảnh báo lùi); còn lại lùi &gt; 31 ngày ⇒ cảnh báo mềm nêu số ngày lệch.
    /// Tham số: <paramref name="requested"/> — giá trị client gửi (có thể mang phần giờ / múi giờ). Trả về: kết quả kiểm. Tác dụng phụ: không.
    /// </summary>
    /// <param name="requested">Ngày hệ thống bắt đầu client gửi.</param>
    /// <returns>Lỗi chặn / cảnh báo mềm / phần ngày.</returns>
    private static StartDateCheck CheckStartDate(DateTime? requested)
    {
        if (requested is null) return new("Ngày hệ thống bắt đầu là bắt buộc", null, default);

        var date = ToVietnamDate(requested.Value);
        var today = VietnamNow().Date;
        var limit = today.AddDays(1);
        if (date > limit)
            return new($"Ngày hệ thống bắt đầu {Show(date)} lớn hơn ngày hiện tại cộng một ngày {Show(limit)}.", null, date);
        if (date < MinStartDate)
            return new($"Ngày hệ thống bắt đầu {Show(date)} trước 2000-01-01.", null, date);

        var lag = (today - date).Days;
        return lag > MaxSilentBackdateDays
            ? new(null, $"Ngày hệ thống bắt đầu {Show(date)} lùi {lag} ngày so với hôm nay", date)
            : new(null, null, date);
    }

    /// <summary>Hàm làm gì: giờ hiện tại của đồng hồ ứng dụng (<c>AppClock.Now</c> = giờ máy chủ; máy chủ PMS đặt UTC+7 nên là giờ Việt Nam — A-233; test đặt được). Trả về: mốc giờ Việt Nam (Kind không xác định).</summary>
    /// <returns>Thời điểm hiện tại theo UTC+7.</returns>
    private static DateTime VietnamNow() => DateTime.SpecifyKind(AppClock.Now, DateTimeKind.Unspecified);

    /// <summary>
    /// Hàm làm gì: lấy PHẦN NGÀY theo UTC+7 của một giá trị client gửi: <c>Utc</c> ⇒ cộng 7 giờ; <c>Local</c> ⇒ đổi sang UTC rồi cộng 7 giờ (host giải mã JSON với múi giờ Local); không rõ múi ⇒ coi đã là giờ Việt Nam. Tham số: <paramref name="value"/> — giá trị client gửi.
    /// Trả về: ngày (giờ = 00:00). Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Giá trị ngày client gửi.</param>
    /// <returns>Phần ngày theo UTC+7.</returns>
    private static DateTime ToVietnamDate(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value.AddHours(7).Date,
        DateTimeKind.Local => value.ToUniversalTime().AddHours(7).Date,
        _ => value.Date,
    };

    /// <summary>Hàm làm gì: hiện ngày dạng <c>dd/MM/yyyy</c> (bất biến văn hoá) trong câu báo lỗi. Tham số: <paramref name="date"/> — ngày. Trả về: chuỗi.</summary>
    /// <param name="date">Ngày cần hiện.</param>
    /// <returns>Chuỗi <c>dd/MM/yyyy</c>.</returns>
    private static string Show(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: kiểm HAI Ô MỨC MẶC ĐỊNH của lệnh Sửa (R-02-01-45, 46): trống hợp lệ; <c>DefaultTaxRate</c> ∉ {0, 5, 8, 10} ⇒ từ chối (luôn kiểm — thuần tuý, không CSDL); khác trống VÀ ĐỔI so với giá trị đang lưu ⇒ phải là mức <c>Status</c> true đúng loại của
    /// <c>TaxAndServiceCharge</c> CÙNG khách sạn đang sửa (đọc chéo khách sạn qua <c>ICrossHotelReadRepository.GetAllFromHotelAsync</c> vì khách sạn đang sửa có thể khác khách sạn của vai trò).
    /// <para>[AI-PROPOSED — GAP G10] Giá trị KHÔNG đổi thì KHÔNG kiểm lại bằng đọc chéo: nó đã được kiểm lúc đặt (K77 đặt 5 / 10; module F-02-13 chặn Ngừng mức đang là mặc định — BR-M02-138) và <c>GetAllFromHotelAsync</c> của H1 đòi ngữ cảnh khách sạn của request —
    /// vai trò thuộc đơn vị CHƯA gán khách sạn (quản trị cấp công ty, khách sạn đầu tiên) sửa tên / liên hệ sẽ bị 400 «Đơn vị hiện tại chưa được gán khách sạn» nếu cứ kiểm.</para>
    /// <para>Lệnh Sửa gọi hàm này HAI lần khi mức đổi (A-145): một lần sớm (báo lỗi trước cảnh báo mềm / xác nhận) và một lần TRONG giao dịch ghi SERIALIZABLE ngay trước khi ghi — lần sau là lần quyết định (mức bị tắt / xoá chen giữa ⇒ từ chối, không ghi).</para>
    /// Tham số: <paramref name="hotelId"/> — khách sạn đang sửa; <paramref name="serviceCharge"/> / <paramref name="taxRate"/> — hai ô gửi lên; <paramref name="currentServiceCharge"/> / <paramref name="currentTaxRate"/> — giá trị đang lưu; <paramref name="ct"/> — token huỷ.
    /// Trả về: (tên trường, thông điệp) khi sai; <c>null</c> khi hợp lệ. Tác dụng phụ: đọc CSDL khi giá trị đổi (không ghi).
    /// </summary>
    /// <param name="hotelId">Khách sạn đang sửa.</param>
    /// <param name="serviceCharge">Phí dịch vụ mặc định gửi lên.</param>
    /// <param name="taxRate">Thuế mặc định gửi lên.</param>
    /// <param name="currentServiceCharge">Phí dịch vụ mặc định đang lưu.</param>
    /// <param name="currentTaxRate">Thuế mặc định đang lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lỗi hoặc <c>null</c>.</returns>
    private async Task<(string Field, string Message)?> CheckDefaultRatesAsync(int hotelId, decimal? serviceCharge, decimal? taxRate, decimal? currentServiceCharge, decimal? currentTaxRate, CancellationToken ct)
    {
        if (taxRate is { } tax && !HotelDefaults.AllowedTaxRates.Contains(tax))
            return (nameof(EditHotelCommand.DefaultTaxRate), MSG_TAX_RATE_INVALID);

        if (serviceCharge is { } fee && fee != currentServiceCharge)
        {
            var rows = await _taxes.GetAllFromHotelAsync(hotelId, x => x.Status && x.Type == ETaxServiceChargeType.ServiceCharge && x.Percentage == fee, ct);
            if (rows.Count == 0) return (nameof(EditHotelCommand.DefaultServiceCharge), MSG_DEFAULT_RATE_INVALID);
        }

        if (taxRate is { } rate && rate != currentTaxRate)
        {
            var rows = await _taxes.GetAllFromHotelAsync(hotelId, x => x.Status && x.Type == ETaxServiceChargeType.Tax && x.Percentage == rate, ct);
            if (rows.Count == 0) return (nameof(EditHotelCommand.DefaultTaxRate), MSG_DEFAULT_RATE_INVALID);
        }

        return null;
    }

    /// <summary>
    /// Hàm làm gì: lệnh Sửa có ĐỔI một trong hai ô mức mặc định sang một mức (khác trống VÀ khác giá trị đang lưu) không — đúng điều kiện <see cref="CheckDefaultRatesAsync"/> phải tra <c>TaxAndServiceCharge</c>.
    /// Dùng để quyết định giao dịch ghi của Sửa chạy SERIALIZABLE + kiểm lại mức trong giao dịch (A-145); trống / không đổi ⇒ false (GAP G10: không tra lại giá trị đã kiểm lúc đặt).
    /// Tham số: hai ô gửi lên và hai giá trị đang lưu. Trả về: true khi phải tra mức. Tác dụng phụ: không.
    /// </summary>
    /// <param name="serviceCharge">Phí dịch vụ mặc định gửi lên.</param>
    /// <param name="taxRate">Thuế mặc định gửi lên.</param>
    /// <param name="currentServiceCharge">Phí dịch vụ mặc định đang lưu.</param>
    /// <param name="currentTaxRate">Thuế mặc định đang lưu.</param>
    /// <returns>Có phải tra mức không.</returns>
    private static bool DefaultRatesNeedLookup(decimal? serviceCharge, decimal? taxRate, decimal? currentServiceCharge, decimal? currentTaxRate)
        => (serviceCharge is { } fee && fee != currentServiceCharge) || (taxRate is { } rate && rate != currentTaxRate);

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="HotelDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>. Tham số: <paramref name="entity"/> — entity nguồn.
    /// Trả về: DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn người tạo / sửa.</returns>
    private async Task<HotelDTO> ToDtoAsync(Hotel entity, CancellationToken ct = default)
        => await ToDtoAsync(entity, await _repository.GetLogoImageAsync(entity.Id, ct));

    /// <summary>
    /// Hàm làm gì: như <see cref="ToDtoAsync(Hotel, CancellationToken)"/> nhưng ảnh logo nhúng do bộ gọi đưa sẵn (đã biết giá trị vừa ghi / vừa đọc nên khỏi đọc lại). Tham số: <paramref name="entity"/> — entity nguồn; <paramref name="logoImage"/> — ảnh logo nhúng hoặc <c>null</c>.
    /// Trả về: DTO đã gắn người tạo / sửa và <c>LogoImage</c> (ảnh logo chỉ có ở GetById + phản hồi Thêm / Sửa / ChannelSync — danh sách không đi qua hàm này). Tác dụng phụ: không.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <param name="logoImage">Ảnh logo nhúng hoặc <c>null</c>.</param>
    /// <returns>DTO đã gắn người tạo / sửa và ảnh logo.</returns>
    private async Task<HotelDTO> ToDtoAsync(Hotel entity, string? logoImage)
    {
        var dto = _mapper.Map<HotelDTO>(entity);
        dto.LogoImage = logoImage;
        dto.ChannelSyncAvailable = _channelAvailable;
        await _userMapping.MapUserObjectAsync<HotelDTO, MinApplicationUserDTO>(dto);
        return dto;
    }
}
