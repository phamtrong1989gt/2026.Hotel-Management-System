namespace App.Modules.PMS.Application;

/// <summary>
/// Kho tệp TẠM của file khai báo lưu trú (F-07-02 R-07-02-14, 16; A-130 mục 2): NGOÀI CSDL, ngoài thư mục công khai, thư mục cấu hình được, quyền chỉ tiến trình; mỗi khách sạn một ngăn.
/// Mỗi file kèm hạn giữ để tác vụ nền (<see cref="DeclarationFileSweeper"/>) dọn file hết hạn mà không cần CSDL. Bản mặc định: <see cref="DeclarationTempFileStore"/>.
/// </summary>
public interface IDeclarationFileStore
{
    /// <summary>
    /// Hàm làm gì: ghi nội dung file của một lô kèm hạn giữ. Tham số: khách sạn; tên file (không dữ liệu cá nhân); nội dung; hạn giữ (UTC+7); token huỷ.
    /// Trả về: tác vụ. Tác dụng phụ: tạo / ghi đè tệp + tệp hạn kèm theo.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fileName">Tên file.</param>
    /// <param name="content">Nội dung.</param>
    /// <param name="expiresAt">Hạn giữ file.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task SaveAsync(int hotelId, string fileName, byte[] content, DateTime expiresAt, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đọc nội dung file. Tham số: khách sạn; tên file; token huỷ. Trả về: nội dung hoặc <c>null</c> khi file không có trên máy này. Tác dụng phụ: đọc tệp.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fileName">Tên file.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Nội dung hoặc null.</returns>
    Task<byte[]?> ReadAsync(int hotelId, string fileName, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: xoá file (và tệp hạn kèm theo). Tham số: khách sạn; tên file. Trả về: true khi file CÓ trên máy này và đã xoá; false khi file vắng (người gọi KHÔNG được đánh dấu đã xoá). Tác dụng phụ: xoá tệp.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fileName">Tên file.</param>
    /// <returns>Đã xoá file có thật.</returns>
    bool Delete(int hotelId, string fileName);

    /// <summary>
    /// Hàm làm gì: dọn mọi file đã hết hạn giữ (mọi khách sạn). Tham số: giờ hiện tại (UTC+7). Trả về: số file đã xoá. Tác dụng phụ: xoá tệp.
    /// </summary>
    /// <param name="now">Giờ hiện tại.</param>
    /// <returns>Số file đã xoá.</returns>
    int PurgeExpired(DateTime now);
}
