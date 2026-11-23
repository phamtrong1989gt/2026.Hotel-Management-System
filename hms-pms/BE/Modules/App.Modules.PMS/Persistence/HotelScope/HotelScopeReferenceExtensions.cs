using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence.HotelScope;

/// <summary>
/// Helper BẮT BUỘC cho KHOÁ NGOẠI tới entity theo khách sạn (A-84 mục 4): bản ghi tham chiếu (vd <c>Reservation.CustomerId</c>) PHẢI cùng khách sạn với bản ghi đang ghi (INV-37 của SRS). Khoá ngoại vật lý không có (A-60) nên
/// không có ràng buộc ở CSDL — dịch vụ phải tự kiểm từng Id tham chiếu TRƯỚC khi lưu (luật bắt buộc cho module sinh sau — xem README module, <c>conventions.md</c> mục HotelId). Hai hàm, chọn theo nhu cầu:
/// <list type="bullet">
/// <item><see cref="RequireSameHotelAsync{T}(IEntityBaseRepository{T}, int, CancellationToken)"/> — KHUYẾN NGHỊ: NÉM khi không hợp lệ (khác khách sạn ⇒ <see cref="HotelAccessDeniedException"/> 403; không tồn tại ⇒ <see cref="HotelReferenceNotFoundException"/>) nên KHÔNG thể «quên kiểm kết quả».</item>
/// <item><see cref="ExistsInSameHotelAsync{T}(IEntityBaseRepository{T}, int, CancellationToken)"/> — trả <c>bool</c> để dịch vụ tự đặt thông điệp «không tìm thấy»; khác khách sạn VẪN ném 403. Kết quả <c>bool</c> PHẢI được dùng (gán / <c>if</c> / <c>return</c>) —
/// gọi như câu lệnh trần (bỏ qua kết quả) bị gate <c>HotelScopeArchitectureTests</c> chặn.</item>
/// </list>
/// </summary>
public static class HotelScopeReferenceExtensions
{
    /// <summary>
    /// Hàm làm gì: kiểm Id tham chiếu <paramref name="id"/> có tồn tại TRONG khách sạn đang chọn không, bằng <c>ExistsAsync</c> có phạm vi của repository. Trả về: <c>true</c> = có và cùng khách sạn; <c>false</c> = không tồn tại
    /// (dịch vụ trả lỗi «không tìm thấy» theo nghiệp vụ của nó — PHẢI dùng kết quả này); Id tồn tại ở khách sạn KHÁC ⇒ ném <see cref="HotelAccessDeniedException"/> (⇒ 403, kèm nhật ký bảo mật) chứ không trả <c>false</c>.
    /// Tác dụng phụ: một lần đọc CSDL; ném <see cref="InvalidOperationException"/> nếu <paramref name="repository"/> không phải repository có phạm vi (nơi kiểm này vô nghĩa).
    /// </summary>
    /// <typeparam name="T">Entity được tham chiếu (có phạm vi khách sạn).</typeparam>
    /// <param name="repository">Repository CÓ PHẠM VI của entity được tham chiếu.</param>
    /// <param name="id">Id tham chiếu.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Có tồn tại trong khách sạn đang chọn hay không.</returns>
    public static Task<bool> ExistsInSameHotelAsync<T>(this IEntityBaseRepository<T> repository, int id, CancellationToken cancellationToken = default)
        where T : class, IAggregateRoot, new()
    {
        ArgumentNullException.ThrowIfNull(repository);
        if (repository is not IHotelScopedRepository)
            throw new InvalidOperationException($"{repository.GetType().Name} không phải repository có phạm vi khách sạn (HotelScopedRepository) — ExistsInSameHotelAsync / RequireSameHotelAsync không bảo đảm gì ở đây.");
        return repository.ExistsAsync(id, cancellationToken);
    }

    /// <summary>
    /// Hàm làm gì: như <see cref="ExistsInSameHotelAsync{T}(IEntityBaseRepository{T}, int, CancellationToken)"/> cho khoá ngoại TUỲ CHỌN: <paramref name="id"/> = <c>null</c> ⇒ <c>true</c> (không có gì để kiểm).
    /// Tham số / tác dụng phụ: như hàm <c>int</c>.
    /// </summary>
    /// <typeparam name="T">Entity được tham chiếu.</typeparam>
    /// <param name="repository">Repository có phạm vi của entity được tham chiếu.</param>
    /// <param name="id">Id tham chiếu hoặc <c>null</c>.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns><c>true</c> khi <paramref name="id"/> null hoặc tồn tại cùng khách sạn.</returns>
    public static Task<bool> ExistsInSameHotelAsync<T>(this IEntityBaseRepository<T> repository, int? id, CancellationToken cancellationToken = default)
        where T : class, IAggregateRoot, new()
        => id is { } value ? repository.ExistsInSameHotelAsync(value, cancellationToken) : Task.FromResult(true);

    /// <summary>
    /// Hàm làm gì: BẮT BUỘC Id tham chiếu tồn tại trong khách sạn đang chọn — không hợp lệ thì NÉM nên không thể bỏ qua kết quả. Khác khách sạn ⇒ <see cref="HotelAccessDeniedException"/> (403, ghi vi phạm cho bộ lọc); không tồn tại ⇒
    /// <see cref="HotelReferenceNotFoundException"/>. Tham số / tác dụng phụ: như <see cref="ExistsInSameHotelAsync{T}(IEntityBaseRepository{T}, int, CancellationToken)"/>. Trả về: tác vụ hoàn tất khi hợp lệ.
    /// </summary>
    /// <typeparam name="T">Entity được tham chiếu (có phạm vi khách sạn).</typeparam>
    /// <param name="repository">Repository CÓ PHẠM VI của entity được tham chiếu.</param>
    /// <param name="id">Id tham chiếu.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi tham chiếu hợp lệ.</returns>
    public static async Task RequireSameHotelAsync<T>(this IEntityBaseRepository<T> repository, int id, CancellationToken cancellationToken = default)
        where T : class, IAggregateRoot, new()
    {
        if (!await repository.ExistsInSameHotelAsync(id, cancellationToken))
            throw new HotelReferenceNotFoundException(typeof(T).Name, id);
    }

    /// <summary>
    /// Hàm làm gì: như <see cref="RequireSameHotelAsync{T}(IEntityBaseRepository{T}, int, CancellationToken)"/> cho khoá ngoại TUỲ CHỌN: <paramref name="id"/> = <c>null</c> ⇒ không kiểm gì. Tham số / tác dụng phụ: như hàm <c>int</c>.
    /// </summary>
    /// <typeparam name="T">Entity được tham chiếu.</typeparam>
    /// <param name="repository">Repository có phạm vi của entity được tham chiếu.</param>
    /// <param name="id">Id tham chiếu hoặc <c>null</c>.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi tham chiếu hợp lệ (hoặc <c>null</c>).</returns>
    public static Task RequireSameHotelAsync<T>(this IEntityBaseRepository<T> repository, int? id, CancellationToken cancellationToken = default)
        where T : class, IAggregateRoot, new()
        => id is { } value ? repository.RequireSameHotelAsync(value, cancellationToken) : Task.CompletedTask;
}
