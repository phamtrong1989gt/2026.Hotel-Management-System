using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="BatchOperationItem"/> (bảng NỀN TẢNG dùng chung, KHÔNG <c>HotelId</c>): phạm vi khách sạn do DỊCH VỤ bảo đảm — chỉ gọi với Id lô ĐÃ nạp qua <see cref="IBatchOperationRepository"/> có phạm vi
/// (mẫu <see cref="IRoomConnectionRepository"/>). Khoá tổ hợp ⇒ hàm theo Id của lớp nền KHÔNG dùng được.
/// </summary>
public interface IBatchOperationItemRepository : IEntityBaseRepository<BatchOperationItem>, IRoutedRepository<IBatchOperationItemRepository>
{
    /// <summary>
    /// Hàm làm gì: đọc mọi dòng của các lô đã kiểm phạm vi, sắp theo (lô, số dòng). Tham số: <paramref name="batchIds"/> — Id lô (đã nạp có phạm vi); <paramref name="tracking"/> — theo dõi để sửa; <paramref name="ct"/> — token huỷ.
    /// Trả về: các dòng. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="batchIds">Id các lô.</param>
    /// <param name="tracking">Theo dõi thực thể để sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng của lô.</returns>
    Task<List<BatchOperationItem>> GetByBatchIdsAsync(IReadOnlyCollection<int> batchIds, bool tracking, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm số dòng của các lô có loại thao tác bắt đầu bằng <paramref name="operationTypePrefix"/> tham chiếu mỗi phòng (<c>TargetId</c> = Id phòng) — nguồn của bảng «BatchOperationItem» trong bộ đếm tham chiếu phòng (DC-12, R-02-05-14).
    /// Tham số: <paramref name="roomIds"/> — Id phòng cần đếm (đã được dịch vụ Phòng kiểm phạm vi); <paramref name="operationTypePrefix"/> — tiền tố loại thao tác của lô cần tính (do dịch vụ truyền vào; KHÔNG được null / rỗng / chỉ khoảng trắng);
    /// <paramref name="ct"/> — token huỷ. Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng (tập rỗng ⇒ từ điển rỗng). Tác dụng phụ: một lần đọc. Lỗi: tiền tố null / rỗng / chỉ khoảng trắng ⇒ <see cref="ArgumentException"/> (tránh <c>LIKE '%'</c> đếm hết mọi lô).
    /// </summary>
    /// <param name="roomIds">Id các phòng.</param>
    /// <param name="operationTypePrefix">Tiền tố loại thao tác của lô cần tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng lô theo phòng.</returns>
    /// <remarks>
    /// [Rule] Cột <c>TargetId</c> ĐA NGHĨA (phòng / phòng-đơn / khách tuỳ loại lô; Folio, Xoá khách, Nhập danh sách khách cùng ghi vào bảng) ⇒ KHÔNG BAO GIỜ đếm theo <c>TargetId</c> trần: chỉ tính dòng của lô có
    /// <c>OperationType</c> bắt đầu bằng tiền tố do nơi gọi truyền (với bộ đếm phòng: tiền tố lô Buồng phòng, <c>TargetId</c> = Id phòng — R-05-03-22). Một câu GROUP BY (dòng ⋉ lô cùng <c>BatchId</c>); khoá chính <c>(BatchId, ItemNo)</c>,
    /// có chỉ mục <c>IX_BatchOperationItem_TargetId</c> (script <c>2026-12-09_batch-operation-item-chi-muc-target-id.sql</c>, chờ chạy; chưa chạy thì câu quét bảng). THỨ TỰ TRIỂN KHAI: chạy script TRƯỚC khi triển khai bản API mới — Xoá phòng chạy SERIALIZABLE nên khi CHƯA có chỉ mục, phép đếm này quét cả bảng và giữ khoá khoảng ⇒ chặn ghi vào <c>BatchOperationItem</c> của MỌI loại lô trong lúc Xoá phòng; khoá khoảng HẸP chỉ có khi đã có chỉ mục (kết quả đếm vẫn đúng dù chưa có). Bộ đếm chạy khi bấm Xoá và khi xem số tham chiếu (<c>CountReferences</c> / <c>CountReferencesBatch</c>); <c>GetById</c> KHÔNG còn đếm (dev 2026-12-09).
    /// Vì sao an toàn dù bảng KHÔNG có <c>HotelId</c>: Id phòng là toàn cục (IDENTITY) và nơi gọi chỉ đưa vào Id phòng ĐÃ nạp qua repository phòng CÓ phạm vi; lô loại khác không thể trùng tiền tố lọc; phần nối <c>BatchOperation</c> vẫn chịu bộ lọc
    /// truy vấn trung tâm theo khách sạn của request (cùng phạm vi với phòng đã kiểm) — hàm KHÔNG nhận tham số HotelId. EF Core tự cắt <c>IN</c> rỗng nên tập rỗng không sinh truy vấn có nghĩa; dòng trả về sớm trong cài đặt chỉ là lối tắt rõ nghĩa.
    /// </remarks>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, string operationTypePrefix, CancellationToken ct = default);
}
