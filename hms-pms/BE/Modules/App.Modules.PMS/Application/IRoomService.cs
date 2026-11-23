using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của phòng (<see cref="Room"/>; module <c>Room</c>, MOD-02 · F-02-05) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged (qua <see cref="ISearchPagedService{TDTO, TSearch}"/>) · Count · GetById · GetNextOrder · bốn hàm tra ô chọn · đếm tham chiếu (một dòng / theo lô) · CheckGate ·
/// Create · Edit · Delete · ba thao tác hàng loạt (Đổi loại · Gán ghi chú · Ngừng sử dụng) · Tạo theo dải (Xem trước + Tạo). KHÔNG xoá hàng loạt / bật lại hàng loạt (R-02-05-43, OQ-M02-046) nên KHÔNG dùng <c>ICrudServiceSplit</c> (đòi <c>BatchDeleteAsync</c>).
/// Xuất Excel dùng <c>SearchPagedAsync</c> + <c>IExportRowsEnricher&lt;RoomDTO&gt;</c> (lessons #11); Nhập Excel ở <c>RoomImportService</c>.
/// </summary>
public interface IRoomService : IService<Room>, ISearchPagedService<RoomDTO, RoomSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Ngừng sử dụng theo bộ lọc hiện tại (bỏ lọc Trạng thái).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(RoomCountCommand command, CancellationToken ct = default);

    /// <summary>Nạp phòng mới nhất theo Id (trước khi mở hộp Sửa), kèm số tham chiếu DC-12.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<RoomDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Thứ tự điền sẵn của một tầng (lớn nhất cùng tầng + 1).</summary>
    /// <param name="command">Tầng cần tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự gợi ý.</returns>
    Task<APIResponse<RoomNextOrderDTO>> GetNextOrder(RoomNextOrderCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn Khu vực (chỉ loại <c>Hotel</c>, đang Sử dụng).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách khu vực rút gọn.</returns>
    Task<APIResponse<List<RoomZoneOptionDTO>>> SearchZones(RoomLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn Tầng phụ thuộc Khu vực.</summary>
    /// <param name="command">Khu vực + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách tầng rút gọn.</returns>
    Task<APIResponse<List<RoomFloorOptionDTO>>> SearchFloors(RoomFloorLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn Loại phòng (đang Sử dụng).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách loại phòng rút gọn.</returns>
    Task<APIResponse<List<RoomTypeLookupDTO>>> SearchRoomTypes(RoomLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn Ghi chú nâng cao cho hộp hàng loạt «Gán ghi chú» (đang Sử dụng).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách ghi chú rút gọn.</returns>
    Task<APIResponse<List<RoomNoteOptionDTO>>> SearchAdvancedNotes(RoomLookupCommand command, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu DC-12 của MỘT phòng (hộp Xoá / cảnh báo Ngừng sử dụng).</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng «bảng — số dòng» (chỉ bảng có số &gt; 0).</returns>
    Task<APIResponse<List<RoomReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu của nhiều phòng đã chọn (hộp B24 «Ngừng sử dụng hàng loạt»).</summary>
    /// <param name="req">Lô phòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các phòng đang Sử dụng còn tham chiếu.</returns>
    Task<APIResponse<List<RoomBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Xem trước kết quả GATE-08 cho một tập phòng — KHÔNG ghi.</summary>
    /// <param name="command">Tập phòng + loại thay đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    Task<APIResponse<List<RoomGateItemDTO>>> CheckGate(RoomGateCheckCommand command, CancellationToken ct = default);

    /// <summary>Thêm phòng (một giao dịch, EV-31 <c>THEM_PHONG</c>).</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu hoặc lỗi dưới đúng ô.</returns>
    Task<APIResponse<RoomDTO>> Create(CreateRoomCommand model, CancellationToken ct = default);

    /// <summary>Sửa phòng (qua GATE-08 khi đổi loại / tắt Trạng thái; EV-31 theo R-02-05-16/17).</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu hoặc lỗi.</returns>
    Task<APIResponse<RoomDTO>> Edit(EditRoomCommand model, CancellationToken ct = default);

    /// <summary>Xoá THẬT phòng khi DC-12 đếm bằng 0 (xoá cùng các dòng RoomConnection / RoomAdvancedNote của phòng).</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá hoặc lỗi.</returns>
    Task<APIResponse<RoomDTO>> Delete(int id, CancellationToken ct = default);

    /// <summary>Hàng loạt «Đổi loại phòng» (qua GATE-08; EV-31 <c>DOI_LOAI_PHONG</c> từng phòng).</summary>
    /// <param name="req">Lô phòng + loại phòng mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchChangeRoomTypeAsync(RoomBatchChangeTypeRequest req, CancellationToken ct = default);

    /// <summary>Hàng loạt «Gán ghi chú nâng cao» (không qua GATE-08).</summary>
    /// <param name="req">Lô phòng + ghi chú.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchAssignNoteAsync(RoomBatchAssignNoteRequest req, CancellationToken ct = default);

    /// <summary>Hàng loạt «Ngừng sử dụng» (qua GATE-08; EV-31 <c>NGUNG_SU_DUNG</c> từng phòng).</summary>
    /// <param name="req">Lô phòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Tạo theo dải — XEM TRƯỚC (không ghi): bảng từng mã Hợp lệ / Bỏ qua / Chặn.</summary>
    /// <param name="command">Thông số dải.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng xem trước.</returns>
    Task<APIResponse<RoomRangeResultDTO>> PreviewRange(RoomRangeCommand command, CancellationToken ct = default);

    /// <summary>Tạo theo dải — GHI từng phòng một giao dịch (kiểm lại ở máy chủ; có dòng Chặn ⇒ không tạo phòng nào).</summary>
    /// <param name="command">Thông số dải.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả từng mã.</returns>
    Task<APIResponse<RoomRangeResultDTO>> CreateRange(RoomRangeCommand command, CancellationToken ct = default);
}
