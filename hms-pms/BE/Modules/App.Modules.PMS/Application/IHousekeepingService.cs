using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ cập nhật trạng thái buồng phòng (MOD-05 · F-05-03, module #30 — K65). Module KHÔNG sở hữu bảng: chỉ ghi ba cột buồng phòng của <see cref="Room"/> (R-05-03-3) và bảng lô dùng chung.
/// Mọi đọc / ghi qua repository có phạm vi khách sạn (H1 — R-05-03-2). K66 / K67 ở các bên nhận sự kiện (<see cref="HousekeepingCheckedOutHandler"/> …), không ở đây.
/// </summary>
public interface IHousekeepingService : IService<Room>, ISearchPagedService<HousekeepingRoomDTO, HousekeepingSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip Buồng phòng («Tất cả» + 5 trạng thái) theo bộ lọc, bỏ lọc trạng thái buồng phòng.</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EHousekeepingStatus>>>> Count(HousekeepingCountCommand command, CancellationToken ct = default);

    /// <summary>Nạp lại một phòng cho hộp M1 (kèm tên vị trí + nhãn Ghi chú nâng cao — R-05-03-13).</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng hoặc «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<HousekeepingRoomDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Ngày hệ thống + CF-10 + CF-11 cho hộp lô.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<HousekeepingContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>«Chọn tất cả theo bộ lọc» — Id + mã + trạng thái đang lưu (R-05-03-16).</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các phòng.</returns>
    Task<APIResponse<HousekeepingSelectAllDTO>> SelectAll(HousekeepingSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Danh sách chọn Khu vực loại Hotel cho ô lọc lưới (decisions #25).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 20 mục.</returns>
    Task<APIResponse<List<HousekeepingOptionDTO>>> SearchZones(HousekeepingLookupCommand command, CancellationToken ct = default);

    /// <summary>Danh sách chọn Tầng cho ô lọc lưới; thu hẹp theo khu vực nếu có.</summary>
    /// <param name="command">Từ khoá + khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 20 mục.</returns>
    Task<APIResponse<List<HousekeepingOptionDTO>>> SearchFloors(HousekeepingLookupCommand command, CancellationToken ct = default);

    /// <summary>Danh sách chọn Loại phòng cho ô lọc lưới.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 20 mục.</returns>
    Task<APIResponse<List<HousekeepingOptionDTO>>> SearchRoomTypes(HousekeepingLookupCommand command, CancellationToken ct = default);

    /// <summary>Bảng kết quả gộp của một ý định lô.</summary>
    /// <param name="command">Mã ý định gốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<HousekeepingBatchResultDTO>> GetBatch(HousekeepingBatchQueryCommand command, CancellationToken ct = default);

    /// <summary>K65 M1 — cập nhật trạng thái + ghi chú của một phòng (TX-12).</summary>
    /// <param name="command">Lệnh cập nhật.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<HousekeepingUpdateResultDTO>> Update(HousekeepingUpdateCommand command, CancellationToken ct = default);

    /// <summary>K65 M2 — đổi nhanh (giữ ghi chú).</summary>
    /// <param name="command">Lệnh đổi nhanh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<HousekeepingUpdateResultDTO>> QuickUpdate(HousekeepingQuickUpdateCommand command, CancellationToken ct = default);

    /// <summary>K65 M3 — đặt trạng thái cho nhiều phòng theo lô.</summary>
    /// <param name="command">Lệnh lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<HousekeepingBatchResultDTO>> BatchUpdate(HousekeepingBatchCommand command, CancellationToken ct = default);

    /// <summary>M3 — Thử lại dòng lỗi.</summary>
    /// <param name="command">Lệnh Thử lại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<HousekeepingBatchResultDTO>> BatchRetry(HousekeepingBatchRetryCommand command, CancellationToken ct = default);

    /// <summary>M4 — Tiếp tục lô Dừng do ERR-DAY.</summary>
    /// <param name="command">Lệnh Tiếp tục.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<HousekeepingBatchResultDTO>> BatchResume(HousekeepingBatchResumeCommand command, CancellationToken ct = default);
}
