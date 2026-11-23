namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Ngữ cảnh khách sạn của request hiện tại (scoped) — A-10, A-82 mục 2, A-83, A-84. Khách sạn suy từ <c>DepartmentId</c> của vai trò đang dùng (header <c>RoleCode</c>) qua <see cref="IHotelResolver"/>, SAU KHI xác nhận tài khoản thật sự
/// giữ vai trò đó ở đơn vị đó (<c>IAuthorizedUserResolver.GetRoleActionHashes</c> — không chỉ tin header, vì endpoint chỉ <c>[Authorize]</c> không có <c>PermissionFilter</c>).
/// KHÔNG xác định được đơn vị, vai trò không thuộc tài khoản, hoặc đơn vị chưa ánh xạ khách sạn ⇒ ngữ cảnh RỖNG (<c>null</c>): endpoint không đụng repository có phạm vi thì KHÔNG lỗi; repository / DbContext có phạm vi gặp ngữ cảnh rỗng thì CHẶN (fail-closed).
/// </summary>
public interface IHotelContext
{
    /// <summary>
    /// Hàm làm gì: khách sạn của đơn vị hiện tại — tra LƯỜI lần đầu rồi nhớ trong phạm vi request (resolver chỉ được gọi một lần). Tham số: <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: <c>Hotel.Id</c>, hoặc <c>null</c> (thiếu <c>DepartmentId</c> / không giữ vai trò / đơn vị chưa ánh xạ khách sạn). Tác dụng phụ: lần đầu có thể đọc CSDL qua <see cref="IHotelResolver"/>;
    /// bộ kiểm vai trò / resolver lỗi hạ tầng ⇒ <see cref="HotelResolveFailedException"/> (ghi nhật ký Error, ghi vào <see cref="Violation"/>, không nhớ kết quả).
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Id khách sạn hoặc <c>null</c>.</returns>
    ValueTask<int?> GetHotelIdAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Hàm làm gì: phân giải khách sạn TRƯỚC khi mã nào cần nó (A-84 vòng ba, mục 4) — <c>HotelScopeViolationFilter</c> gọi ở ĐẦU mỗi action để mọi truy vấn / hàm đồng bộ về sau chỉ ĐỌC giá trị đã nhớ. Khác <see cref="GetHotelIdAsync"/>:
    /// lỗi hạ tầng (bộ tra khách sạn / bộ kiểm vai trò ném lỗi) KHÔNG ghi <see cref="Violation"/> và KHÔNG ném — endpoint không đụng dữ liệu có phạm vi vẫn chạy bình thường — nhưng được GHI NHẬT KÝ Error; lần dùng thật sau đó sẽ thử lại và báo lỗi (400, mã <c>HOTEL_RESOLVE_FAILED</c>) nếu vẫn hỏng.
    /// Tham số: <paramref name="cancellationToken"/> — token huỷ (huỷ thì vẫn ném <see cref="OperationCanceledException"/>). Tác dụng phụ: nhớ kết quả khi thành công.
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi đã phân giải (hoặc đã thử và thất bại âm thầm).</returns>
    Task PrefetchAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Hàm làm gì: ĐỌC giá trị khách sạn ĐÃ phân giải, ĐỒNG BỘ — cho nơi không <c>await</c> được (hàm đồng bộ của lớp nền repository <c>Add</c> · <c>Update</c> · <c>Delete</c> · <c>DeleteWhere</c>; biểu thức bộ lọc truy vấn của
    /// <c>HotelScopedDbContext</c> mà EF tính ở bước lấy tham số). KHÔNG BAO GIỜ chặn luồng hay chạy bộ tra khách sạn: bộ tra thật đọc bảng <c>Hotel</c> và có thể dùng chính <c>OperationalContext</c> đang giữa một lệnh ⇒ «second operation» / treo.
    /// Chưa phân giải ⇒ ném <see cref="HotelContextRequiredException"/> «ngữ cảnh khách sạn chưa được phân giải — gọi <see cref="GetHotelIdAsync"/> / <see cref="PrefetchAsync"/> trước» (fail-closed, ghi <see cref="Violation"/>);
    /// nếu lần phân giải trước thất bại vì lỗi hạ tầng thì ném <see cref="HotelResolveFailedException"/> (đúng nguyên nhân).
    /// Trả về: <c>Hotel.Id</c> hoặc <c>null</c> (đã phân giải mà rỗng).
    /// </summary>
    /// <returns>Id khách sạn hoặc <c>null</c>.</returns>
    int? GetHotelId();

    /// <summary>Vi phạm phạm vi ĐẦU TIÊN của request mà repository / DbContext đã ghi (null nếu chưa có) — bộ lọc dùng để trả 403 / 400 kể cả khi dịch vụ đã bắt ngoại lệ (xem <c>HotelScopeViolationFilter</c>).</summary>
    Exception? Violation { get; }

    /// <summary>
    /// Hàm làm gì: ghi lại vi phạm phạm vi (chỉ nhớ vi phạm đầu tiên). Tham số: <paramref name="violation"/> — ngoại lệ sắp ném (<see cref="HotelAccessDeniedException"/> / <see cref="HotelContextRequiredException"/>).
    /// Tác dụng phụ: đặt <see cref="Violation"/>.
    /// </summary>
    /// <param name="violation">Ngoại lệ vi phạm.</param>
    void RecordViolation(Exception violation);

    /// <summary>
    /// Hàm làm gì: repository có <c>AllowSharedWrites</c> báo «request này được ghi vào mẫu CHUNG (<c>HotelId = null</c>) của entity <paramref name="entityType"/>» để <c>HotelScopedDbContext</c> (lớp chặn trung tâm lúc lưu) cho qua.
    /// Mặc định KHÔNG có kiểu nào được phép (A-82 mục 5). Tác dụng phụ: nhớ trong phạm vi request.
    /// </summary>
    /// <param name="entityType">Kiểu entity dạng chung / riêng.</param>
    void PermitSharedWrites(Type entityType);

    /// <summary>Hàm làm gì: kiểm tra <see cref="PermitSharedWrites"/> đã được gọi cho <paramref name="entityType"/> trong request này chưa. Trả về: <c>true</c> nếu được ghi mẫu chung.</summary>
    /// <param name="entityType">Kiểu entity dạng chung / riêng.</param>
    /// <returns>Được phép ghi mẫu chung hay không.</returns>
    bool IsSharedWritePermitted(Type entityType);

    /// <summary>
    /// SỔ ghi hẹp «khách sạn MỚI» của request này (H1b — đường ghi tường minh cho K77; xem <see cref="NewHotelWriteLedger"/>). Mặc định rỗng; hàm của nó là <c>internal</c> — chỉ <c>HotelScopedDbContext</c> / <c>HotelScopedRepository</c> dùng,
    /// dịch vụ / controller KHÔNG nhắc tới (gate canh); dịch vụ chỉ có <c>ICrossHotelWriteRepository&lt;T&gt;.AddForNewHotelAsync</c>. Cùng một thể hiện suốt request (scoped), biến mất cùng request.
    /// </summary>
    NewHotelWriteLedger NewHotelWrites { get; }
}
