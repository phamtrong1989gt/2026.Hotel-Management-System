namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// SỔ ghi hẹp «khách sạn MỚI» của MỘT request (H1b — đường ghi tường minh cho K77, chuyển giao module #7 Hotel; PRD Hotel §9.4 GAP G2). Là trạng thái của <see cref="IHotelContext"/> (scoped, một thể hiện / request) — KHÔNG đặt ở <c>DbContext</c>
/// (context chạy trong POOL: trạng thái trên instance sẽ sống sang request sau) và KHÔNG static / <c>AsyncLocal</c>; hết request là sổ biến mất. Mặc định RỖNG = không có quyền ghi chéo nào.
/// <list type="number">
/// <item><b>Ghi nhận khách sạn đã INSERT</b> (<see cref="RecordInserted"/>): chỉ <c>HotelScopedDbContext</c> gọi, sau khi <c>SaveChanges</c> thành công một entity <see cref="IHotelRoot"/> ở trạng thái Added VÀ có khoá chính TẠM trước khi lưu (Id do CSDL cấp — Id gán sẵn không vào sổ)
/// — kèm Id giao dịch lúc đó (null nếu không có giao dịch ⇒ không bao giờ cấp phép được). Id khách sạn có từ trước / do client hay header cung cấp KHÔNG có trong sổ.</item>
/// <item><b>Cấp phép</b> (<see cref="Authorize"/>): chỉ <c>HotelScopedRepository.AddForNewHotelAsync</c> gọi — cho MỘT thực thể, MỘT lần, và CHỈ khi khách sạn đã ghi nhận ở đúng giao dịch hiện tại.</item>
/// <item><b>Kiểm lại lúc lưu</b> (<see cref="CheckGrant"/>): cả điểm chặn trung tâm lẫn lớp phòng thủ thứ hai của repository kiểm lại — chỉ INSERT (<c>Added</c>), <c>HotelId</c> không bị đổi sau khi cấp phép, vẫn đúng giao dịch, khách sạn vẫn ghi nhận.
/// Sửa / xoá không bao giờ qua đường này. <see cref="Consume"/> huỷ giấy phép sau khi lưu xong (dùng một lần).</item>
/// </list>
/// Mọi hàm đổi trạng thái là <c>internal</c> (chỉ lớp hạ tầng H1 trong cùng assembly gọi; gate <c>HotelScopeArchitectureTests</c> cấm dịch vụ / controller nhắc <c>NewHotelWrites</c>).
/// </summary>
public sealed class NewHotelWriteLedger
{
    private readonly object _gate = new();
    private readonly Dictionary<int, Guid?> _insertedHotels = new();
    private readonly Dictionary<object, NewHotelGrant> _grants = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Hàm làm gì: ghi nhận «khách sạn <paramref name="hotelId"/> vừa được INSERT trong giao dịch <paramref name="transactionId"/>». Tham số: <paramref name="hotelId"/> — Id do CSDL cấp (≤ 0 bị bỏ qua);
    /// <paramref name="transactionId"/> — giao dịch EF đang mở lúc lưu (<c>null</c> = lưu ngoài giao dịch ⇒ khách sạn này không bao giờ được cấp phép). Tác dụng phụ: cập nhật sổ của request.
    /// </summary>
    /// <param name="hotelId">Id khách sạn vừa INSERT.</param>
    /// <param name="transactionId">Giao dịch EF lúc lưu (null nếu không có).</param>
    internal void RecordInserted(int hotelId, Guid? transactionId)
    {
        if (hotelId <= 0) return;
        lock (_gate) _insertedHotels[hotelId] = transactionId;
    }

    /// <summary>Hàm làm gì: khách sạn <paramref name="hotelId"/> đã được INSERT đúng trong giao dịch <paramref name="transactionId"/> của request này chưa. Trả về: <c>true</c> nếu có; <c>false</c> khi thiếu giao dịch, chưa ghi nhận hoặc ghi nhận ở giao dịch khác. Tác dụng phụ: không.</summary>
    /// <param name="hotelId">Id khách sạn.</param>
    /// <param name="transactionId">Giao dịch EF hiện tại (null = không có).</param>
    /// <returns>Đã INSERT trong giao dịch này hay chưa.</returns>
    internal bool WasInsertedIn(int hotelId, Guid? transactionId)
    {
        if (transactionId is null) return false;
        lock (_gate) return _insertedHotels.TryGetValue(hotelId, out var recorded) && recorded == transactionId;
    }

    /// <summary>
    /// Hàm làm gì: cấp giấy phép MỘT LẦN cho <paramref name="entity"/> được INSERT với <c>HotelId</c> = <paramref name="hotelId"/>. Tham số: <paramref name="entity"/> — thực thể (so theo tham chiếu); <paramref name="hotelId"/> — khách sạn mới;
    /// <paramref name="transactionId"/> — giao dịch EF đang mở. Ném: <see cref="HotelAccessDeniedException"/> nếu khách sạn KHÔNG phải khách sạn vừa INSERT trong đúng giao dịch này của request này (Id có từ trước, Id lạ, giao dịch khác);
    /// <see cref="InvalidOperationException"/> nếu thực thể đã được cấp phép (dùng một lần). Tác dụng phụ: ghi giấy phép vào sổ.
    /// </summary>
    /// <param name="entity">Thực thể sẽ INSERT.</param>
    /// <param name="hotelId">Khách sạn mới.</param>
    /// <param name="transactionId">Giao dịch EF hiện tại.</param>
    internal void Authorize(object entity, int hotelId, Guid transactionId)
    {
        ArgumentNullException.ThrowIfNull(entity);
        lock (_gate)
        {
            if (!_insertedHotels.TryGetValue(hotelId, out var recorded) || recorded != transactionId)
                throw new HotelAccessDeniedException(
                    $"Khách sạn #{hotelId} không phải khách sạn vừa được INSERT trong giao dịch hiện tại của request này — không cấp phép ghi bản ghi con (chỉ khách sạn MỚI trong chính giao dịch K77).");
            if (!_grants.TryAdd(entity, new NewHotelGrant(hotelId, transactionId)))
                throw new InvalidOperationException($"{entity.GetType().Name} đã được cấp phép ghi cho khách sạn mới — mỗi thực thể chỉ một lần.");
        }
    }

    /// <summary>Hàm làm gì: lấy giấy phép đang có của <paramref name="entity"/> (so theo tham chiếu). Trả về: <c>true</c> + <paramref name="grant"/> nếu có. Tác dụng phụ: không.</summary>
    /// <param name="entity">Thực thể cần tra.</param>
    /// <param name="grant">Giấy phép (nếu có).</param>
    /// <returns>Có giấy phép hay không.</returns>
    internal bool TryGetGrant(object entity, out NewHotelGrant grant)
    {
        lock (_gate) return _grants.TryGetValue(entity, out grant);
    }

    /// <summary>
    /// Hàm làm gì: kiểm giấy phép CÒN HIỆU LỰC cho một lần lưu — dùng chung cho điểm chặn trung tâm và repository. Tham số: <paramref name="grant"/> — giấy phép; <paramref name="isAdded"/> — thực thể đang ở trạng thái Added (INSERT);
    /// <paramref name="entityHotelId"/> — <c>HotelId</c> hiện tại của thực thể; <paramref name="currentTransactionId"/> — giao dịch EF đang mở lúc lưu (null = không có).
    /// Trả về: <c>null</c> nếu hợp lệ, ngược lại mô tả lý do từ chối. Tác dụng phụ: không.
    /// </summary>
    /// <param name="grant">Giấy phép của thực thể.</param>
    /// <param name="isAdded">Thực thể đang Added.</param>
    /// <param name="entityHotelId">HotelId hiện tại của thực thể.</param>
    /// <param name="currentTransactionId">Giao dịch EF đang mở.</param>
    /// <returns>Lý do từ chối hoặc null.</returns>
    internal string? CheckGrant(NewHotelGrant grant, bool isAdded, int? entityHotelId, Guid? currentTransactionId)
    {
        if (!isAdded) return "Đường ghi khách sạn mới chỉ cho INSERT — sửa / xoá bản ghi theo khách sạn khác không bao giờ đi qua đường này.";
        if (entityHotelId != grant.HotelId) return $"HotelId của bản ghi bị đổi sau khi cấp phép (cấp cho khách sạn #{grant.HotelId}, hiện là #{entityHotelId}).";
        if (currentTransactionId != grant.TransactionId) return "Giấy phép ghi khách sạn mới chỉ có hiệu lực trong ĐÚNG giao dịch lúc cấp — giao dịch đã đổi / kết thúc.";
        if (!WasInsertedIn(grant.HotelId, currentTransactionId)) return $"Khách sạn #{grant.HotelId} không còn ghi nhận là vừa INSERT trong giao dịch hiện tại.";
        return null;
    }

    /// <summary>Hàm làm gì: huỷ giấy phép của <paramref name="entity"/> sau khi đã lưu (dùng một lần). Tác dụng phụ: xoá khỏi sổ.</summary>
    /// <param name="entity">Thực thể đã lưu.</param>
    internal void Consume(object entity)
    {
        lock (_gate) _grants.Remove(entity);
    }
}
