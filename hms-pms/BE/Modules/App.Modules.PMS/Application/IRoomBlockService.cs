using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ khoá phòng (<see cref="RoomBlock"/>; module <c>RoomBlock</c>, MOD-02 · F-02-06) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged (qua <see cref="ISearchPagedService{TDTO, TSearch}"/>) · Count · GetSystemDate ·
/// K78 <see cref="CreateRoomBlock"/> · K79 <see cref="ExtendRoomBlock"/> · K80 <see cref="CloseRoomBlock"/> · khoá hàng loạt <see cref="BatchCreateAsync"/>. KHÔNG Sửa / Xoá khoá (R-02-06-6), KHÔNG Nhập Excel.
/// Xuất Excel dùng <c>SearchPagedAsync</c> + <c>IExportRowsEnricher&lt;RoomBlockDTO&gt;</c> (lessons #11).
/// </summary>
public interface IRoomBlockService : IService<RoomBlock>, ISearchPagedService<RoomBlockDTO, RoomBlockSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Đang hiệu lực + Đã đóng theo bộ lọc hiện tại (bỏ lọc State).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<ERoomBlockState>>>> Count(RoomBlockCountCommand command, CancellationToken ct = default);

    /// <summary>Ngày hệ thống của khách sạn đang làm việc (cho ô «Ngày bắt đầu» mặc định — R-02-06-4).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống, hoặc lỗi «Khách sạn chưa có ngày hệ thống».</returns>
    Task<APIResponse<RoomBlockSystemDateDTO>> GetSystemDate(CancellationToken ct = default);

    /// <summary>K78 — khoá một phòng (R-02-06-1…5, 9…11, 13, 14, 24, 25, 27).</summary>
    /// <param name="model">Lệnh khoá phòng (kèm <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá vừa ghi + cảnh báo GATE-08, hoặc kết quả CŨ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    Task<APIResponse<RoomBlockSaveResultDTO>> CreateRoomBlock(CreateRoomBlockCommand model, CancellationToken ct = default);

    /// <summary>K79 — gia hạn khoá <c>OutOfOrder</c> chưa đóng: đóng khoá cũ rồi ghi khoá mới trong MỘT giao dịch (R-02-06-17…21, 24).</summary>
    /// <param name="model">Lệnh gia hạn (kèm <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá MỚI + cảnh báo GATE-08, hoặc kết quả CŨ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    Task<APIResponse<RoomBlockSaveResultDTO>> ExtendRoomBlock(ExtendRoomBlockCommand model, CancellationToken ct = default);

    /// <summary>K80 — đóng khoá (nút «Mở khoá»; R-02-06-15 / 16 / 24).</summary>
    /// <param name="model">Lệnh đóng (chỉ Id khoá).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá đã đóng, hoặc lỗi.</returns>
    Task<APIResponse<RoomBlockDTO>> CloseRoomBlock(CloseRoomBlockCommand model, CancellationToken ct = default);

    /// <summary>Khoá phòng HÀNG LOẠT — MỘT bộ giá trị cho cả lô phòng (R-02-05-36 / 40 / 44); hàng loạt CHUẨN của lõi, mỗi phòng một giao dịch.</summary>
    /// <param name="req">Lô phòng đã chọn (ID PHÒNG) + bộ giá trị khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng, hoặc lỗi giá trị TRƯỚC khi chạm phòng nào.</returns>
    Task<APIResponse<BatchActionResult>> BatchCreateAsync(RoomBlockBatchCreateRequest req, CancellationToken ct = default);
}
