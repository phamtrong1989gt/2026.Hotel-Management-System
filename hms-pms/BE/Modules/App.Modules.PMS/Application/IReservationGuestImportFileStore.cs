namespace App.Modules.PMS.Application;

/// <summary>
/// Kho TỆP TẠM của lần nhập danh sách khách (F-06-13 R-06-13-18): tệp chứa số giấy tờ nên CHỈ nằm ở chỗ tạm của máy chủ (không phải bảng của MOD-06), hết hạn sau CF-15 giờ
/// (<c>Hotel.GuestImportFileRetentionHours</c>), xoá sớm khi lô kết thúc mà mọi dòng đã ở kết quả cuối. Khuôn <see cref="IDeclarationFileStore"/> của #37 (A-130 mục 2).
/// Trần số tệp còn hạn mỗi khách sạn; tải tệp mới xoá tệp cũ của cùng người + cùng đơn chưa áp dụng (review R3 minor, A-146).
/// </summary>
public interface IReservationGuestImportFileStore
{
    /// <summary>Hàm làm gì: lưu tệp + mốc hết hạn + người tải lên. Trả về: <c>false</c> (không ghi gì) khi khách sạn đã đủ trần tệp còn hạn. Tác dụng phụ: ghi đĩa.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fileKey">Khoá tệp.</param>
    /// <param name="content">Nội dung.</param>
    /// <param name="expiresAt">Lúc hết hạn (UTC+7).</param>
    /// <param name="owner">Người tải lên (mã người dùng; null = không gắn).</param>
    /// <param name="now">Thời điểm hiện tại (UTC+7) — để đếm tệp còn hạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đã lưu hay chưa.</returns>
    Task<bool> SaveAsync(int hotelId, string fileKey, byte[] content, DateTime expiresAt, string? owner, DateTime now, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đọc tệp còn hạn. Trả về: nội dung, hoặc <c>null</c> khi không còn / đã hết hạn.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fileKey">Khoá tệp.</param>
    /// <param name="now">Thời điểm hiện tại (UTC+7).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Nội dung hoặc null.</returns>
    Task<byte[]?> ReadAsync(int hotelId, string fileKey, DateTime now, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xoá tệp (xoá sớm). Trả về: có tệp để xoá không.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fileKey">Khoá tệp.</param>
    /// <returns>Đã xoá.</returns>
    bool Delete(int hotelId, string fileKey);

    /// <summary>Hàm làm gì: xoá các tệp có khoá bắt đầu bằng <paramref name="keyPrefix"/> (cùng đơn) của ĐÚNG người <paramref name="owner"/>, trừ <paramref name="keep"/> (tệp lô đã dùng). Trả về: số tệp đã xoá.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="keyPrefix">Tiền tố khoá («r{mã đơn}-»).</param>
    /// <param name="owner">Người tải lên.</param>
    /// <param name="keep">Khoá phải giữ.</param>
    /// <returns>Số tệp.</returns>
    int DeleteSuperseded(int hotelId, string keyPrefix, string owner, IReadOnlyCollection<string> keep);

    /// <summary>Hàm làm gì: xoá mọi tệp hết hạn. Trả về: số tệp đã xoá.</summary>
    /// <param name="now">Thời điểm hiện tại (UTC+7).</param>
    /// <returns>Số tệp.</returns>
    int PurgeExpired(DateTime now);
}
