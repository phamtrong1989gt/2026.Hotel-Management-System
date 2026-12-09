using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Khoá lạc quan của lệnh SỬA danh mục có bật / tắt (hàng loạt) — A-140 C2, khuôn <c>ShiftDefinitionService.LoadForWriteAsync</c>: giao diện gửi lại mốc của bản ghi lúc mở hộp
/// (<c>ExpectedUpdatedDate</c> = <c>UpdatedDate</c>, bản ghi chưa sửa lần nào thì <c>CreatedDate</c>); lệch theo tick ⇒ <c>ERR-STATE</c> «đã được người khác đổi», KHÔNG ghi.
/// DÙNG CHUNG cho mọi danh mục của đợt A-140 (nhóm 1: GuestClass, MeasureUnit — bảng <c>Unit</c>, BookingStatus; các nhóm sau dùng cùng lớp) — bảng nào có <c>UpdatedDate</c> null được (chưa sửa) thì mốc rơi về <c>CreatedDate</c>.
/// <para>Hợp đồng ổn định: KHÔNG đổi tên / xoá thành viên đang có (<see cref="Field"/>, <see cref="StateChangedMessage"/>, <see cref="ExpectedRequiredMessage"/>, <see cref="Of"/>, <see cref="Matches"/>, <see cref="Next"/>) — chỉ THÊM.
/// Đi kèm (mỗi module tự làm): lệnh Sửa có <c>[Required] DateTime? ExpectedUpdatedDate</c>; cấu hình EF đặt <c>UpdatedDate</c> làm concurrency token; <c>DbUpdateConcurrencyException</c> ⇒ hàng còn ⇒ ERR-STATE, hàng mất ⇒ «Dữ liệu không tồn tại».</para>
/// <para>Thao tác HÀNG LOẠT (review sau A-140): <c>PerRow</c> của lô bật / tắt đặt mốc bằng <see cref="Next(DateTime?, DateTime, DateTime)"/> với <c>ctx.Now</c> (không gán <c>ctx.Now</c> trần);
/// <c>BatchActionConfig.MapFailure</c> = <c>HotelCatalogWriteErrors.MapBatchFailure</c> (concurrency token chạm 0 dòng ⇒ ERR-STATE, deadlock ⇒ CONCURRENT_WRITE). Phong bì ERR-STATE của lệnh đơn: <see cref="StateChanged{T}"/>.</para>
/// <para>Ghi chú: lớp này + <c>features/shared/catalog-edit-stamp.util.ts</c> ở lại PMS; đưa vào lõi khi có app thứ hai cần (điều phối chốt sau review A-140).</para>
/// </summary>
public static class CatalogEditStamp
{
    /// <summary>Tên trường gắn vào phong bì ERR-STATE (<c>APIResponse.Field</c>) — giao diện nhận ra để NẠP LẠI bản ghi; trùng tên thuộc tính của lệnh Sửa.</summary>
    public const string Field = "ExpectedUpdatedDate";

    /// <summary>Câu báo khi mốc lệch (ERR-STATE): bản ghi đã được người khác đổi sau lúc mở hộp.</summary>
    public const string StateChangedMessage = "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại";

    /// <summary>Câu báo khi lệnh Sửa thiếu mốc (lỗi kiểm dữ liệu của lệnh và chốt thứ hai ở dịch vụ).</summary>
    public const string ExpectedRequiredMessage = "Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại";

    /// <summary>Hàm làm gì: mốc hiện tại của bản ghi. Tham số: <paramref name="updatedDate"/> — lần sửa cuối (null = chưa sửa); <paramref name="createdDate"/> — lúc tạo. Trả về: <c>UpdatedDate ?? CreatedDate</c>. Tác dụng phụ: không.</summary>
    /// <param name="updatedDate">Lần sửa cuối.</param>
    /// <param name="createdDate">Lúc tạo.</param>
    /// <returns>Mốc hiện tại.</returns>
    public static DateTime Of(DateTime? updatedDate, DateTime createdDate) => updatedDate ?? createdDate;

    /// <summary>
    /// Hàm làm gì: mốc giao diện gửi có khớp mốc đang lưu không. So bằng Ticks (không phân biệt Kind): giá trị đọc từ <c>datetime2</c> là Unspecified, giá trị giải mã từ JSON có thể là Local — cùng tick ⇒ cùng mốc
    /// (như ShiftDefinition decisions #16). Tham số: mốc đang lưu (hai cột) và <paramref name="expected"/> — mốc giao diện gửi. Trả về: true khi khớp. Tác dụng phụ: không.
    /// </summary>
    /// <param name="updatedDate">Lần sửa cuối đang lưu.</param>
    /// <param name="createdDate">Lúc tạo đang lưu.</param>
    /// <param name="expected">Mốc giao diện gửi lại.</param>
    /// <returns>true khi cùng tick.</returns>
    public static bool Matches(DateTime? updatedDate, DateTime createdDate, DateTime expected) => Of(updatedDate, createdDate).Ticks == expected.Ticks;

    /// <summary>
    /// Hàm làm gì: mốc <c>UpdatedDate</c> mới = giờ hiện tại nhưng LUÔN lớn hơn mốc cũ (đồng hồ lùi / trùng tick không được để mốc đứng yên — khoá lạc quan sẽ hỏng; khuôn <c>ShiftDefinitionService.NextUpdatedDate</c>).
    /// Tham số: mốc đang lưu (hai cột). Trả về: mốc mới. Tác dụng phụ: không (đọc <see cref="AppClock.Now"/>).
    /// </summary>
    /// <param name="updatedDate">Lần sửa cuối đang lưu.</param>
    /// <param name="createdDate">Lúc tạo đang lưu.</param>
    /// <returns>Mốc mới.</returns>
    public static DateTime Next(DateTime? updatedDate, DateTime createdDate)
    {
        var previous = Of(updatedDate, createdDate);
        var now = AppClock.Now;
        return now > previous ? now : previous.AddTicks(1);
    }

    /// <summary>
    /// Hàm làm gì: như <see cref="Next(DateTime?, DateTime)"/> nhưng lấy giờ hiện tại từ nơi gọi — dùng trong <c>PerRow</c> của lô bật / tắt với <c>ctx.Now</c> (một giờ chung cho cả lô) mà mốc vẫn KHÔNG lùi
    /// khi đồng hồ máy chủ lùi / mốc đang lưu ở tương lai (review sau A-140, nhóm 2 mục 4). Tham số: mốc đang lưu (hai cột) + <paramref name="now"/>. Trả về: <paramref name="now"/> nếu lớn hơn mốc cũ, ngược lại mốc cũ + 1 tick. Tác dụng phụ: không.
    /// </summary>
    /// <param name="updatedDate">Lần sửa cuối đang lưu.</param>
    /// <param name="createdDate">Lúc tạo đang lưu.</param>
    /// <param name="now">Giờ hiện tại do nơi gọi cấp (vd <c>BatchContext.Now</c>).</param>
    /// <returns>Mốc mới.</returns>
    public static DateTime Next(DateTime? updatedDate, DateTime createdDate, DateTime now)
    {
        var previous = Of(updatedDate, createdDate);
        return now > previous ? now : previous.AddTicks(1);
    }

    /// <summary>Hàm làm gì: phong bì ERR-STATE của lệnh Sửa / Xoá đơn — <see cref="StateChangedMessage"/> gắn trường <see cref="Field"/> để giao diện nạp lại bản ghi. Tham số kiểu: <typeparamref name="T"/> — kiểu dữ liệu của phong bì. Trả về: phong bì lỗi. Tác dụng phụ: không.</summary>
    /// <typeparam name="T">Kiểu dữ liệu của phong bì.</typeparam>
    /// <returns>Phong bì lỗi.</returns>
    public static APIResponse<T> StateChanged<T>() => APIResponseWith<T>.WithMessage(false, StateChangedMessage, Field);
}
