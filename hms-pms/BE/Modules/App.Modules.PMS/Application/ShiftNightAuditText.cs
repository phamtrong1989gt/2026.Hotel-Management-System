using System.Globalization;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần dùng chung của các kiểm cổng MOD-10 thêm ở F-10-07 (NA-11…14, GATE-06): dịch tên người dùng MỘT lần, lối sửa (<c>FixLink</c>, R-10-07-15) và chữ số đếm trong thông điệp.
/// Không đổi <see cref="ShiftOpenNightAuditCheck"/> (NA-08 của #24).
/// </summary>
public static class ShiftNightAuditText
{
    /// <summary>
    /// Hàm làm gì: tên hiển thị của các người dùng (một lần gọi lõi). Tham số: ánh xạ người dùng của lõi; mã người dùng; token huỷ.
    /// Trả về: từ điển mã → tên (người không có tên ⇒ chuỗi mã). Tác dụng phụ: chỉ đọc lõi.
    /// </summary>
    /// <param name="userMapping">Ánh xạ người dùng.</param>
    /// <param name="userIds">Mã người dùng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Từ điển tên.</returns>
    public static async Task<Dictionary<int, string>> NamesAsync(IUserMappingService userMapping, IEnumerable<int> userIds, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(userMapping);
        var refs = userIds.Distinct().Select(id => new NightAuditUserRef { UserId = id }).ToList();
        if (refs.Count == 0)
            return [];
        await userMapping.MapUserObjectsAsync<NightAuditUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        return refs.ToDictionary(x => x.UserId, x => x.UserObject?.DisplayName is { Length: > 0 } name ? name : Number(x.UserId));
    }

    /// <summary>Hàm làm gì: tên của một người trong từ điển (thiếu ⇒ chuỗi mã). Tham số: từ điển; mã. Trả về: tên. Tác dụng phụ: không.</summary>
    /// <param name="names">Từ điển tên.</param>
    /// <param name="userId">Mã người dùng (trống ⇒ «Không rõ»).</param>
    /// <returns>Tên hiển thị.</returns>
    public static string Name(IReadOnlyDictionary<int, string> names, int? userId)
        => userId is not { } id ? "Không rõ" : names.TryGetValue(id, out var name) ? name : Number(id);

    /// <summary>Hàm làm gì: số nguyên dạng chuỗi bất biến. Tham số: số. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Số.</param>
    /// <returns>Chuỗi.</returns>
    public static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: lối sửa mở màn Ca làm việc kèm mã ca (F-10-02 / 03 / 05 — R-10-07-15; cùng dạng NA-08). Tham số: mã ca. Trả về: đường dẫn tương đối. Tác dụng phụ: không.</summary>
    /// <param name="shiftId">Mã ca.</param>
    /// <returns>Đường dẫn.</returns>
    public static string ShiftLink(int shiftId) => "/main/shift?shiftId=" + Number(shiftId);

    /// <summary>Hàm làm gì: lối sửa mở folio của đơn chứa giao dịch (NA-11, NA-12 — R-10-07-15; màn Folio mở theo đơn). Tham số: mã đơn. Trả về: đường dẫn tương đối. Tác dụng phụ: không.</summary>
    /// <param name="reservationId">Mã đơn đặt phòng.</param>
    /// <returns>Đường dẫn.</returns>
    public static string FolioLink(int reservationId) => "/main/folio?reservationId=" + Number(reservationId);
}
