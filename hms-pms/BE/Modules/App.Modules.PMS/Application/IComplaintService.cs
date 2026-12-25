using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ KHIẾU NẠI VÀ ĐỀN BÙ (<see cref="Complaint"/>; MOD-13 · F-13-01…04, module #41) — THEO KHÁCH SẠN (H1, A-83 / A-84). Đọc ×11 · ghi ×11; mọi lệnh ghi mang <c>RequestId</c> (DC-08), chỉ OK và ERR-STATE lưu.
/// Đền bù ghi QUA Folio (<see cref="IFolioCompensationPoster"/>), giao dịch đọc QUA VW-05 (<see cref="IFolioTransactionView"/>) — KHÔNG ghi / đọc thẳng bảng <c>Transaction</c>. K56 / GATE-11 / EV-15 hoãn (DEV CHỐT 1).
/// </summary>
public interface IComplaintService : IService<Complaint>
{
    /// <summary>Hàm làm gì: một trang danh sách khiếu nại (F-13-04). Tham số: <paramref name="command"/> — bộ lọc / trang / sắp; <paramref name="canViewDetail"/>; <paramref name="ct"/>. Trả về: trang dòng hoặc lỗi lọc. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="canViewDetail">Người gọi giữ quyền <c>Complaint/Detail</c> (controller kiểm bằng <c>PermissionFilter.Holds</c>); false ⇒ <c>Description</c> của mọi dòng rỗng (R-13-04-17).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang khiếu nại.</returns>
    Task<APIResponse<List<ComplaintItemDTO>>> SearchPagedAsync(ComplaintSearchPagedCommand command, bool canViewDetail, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đếm cho hàng chip trạng thái theo mọi bộ lọc TRỪ trạng thái. Tham số: <paramref name="command"/>; <paramref name="ct"/>. Trả về: chip «Tất cả» + ba trạng thái. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EComplaintStatus>>>> Count(ComplaintSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ba thẻ đếm (R-13-04-16). Tham số: <paramref name="ct"/>. Trả về: ba số. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba thẻ đếm.</returns>
    Task<APIResponse<ComplaintSummaryDTO>> Summary(CancellationToken ct = default);

    /// <summary>Hàm làm gì: chi tiết một khiếu nại (M9). Tham số: <paramref name="id"/>; <paramref name="ct"/>. Trả về: chi tiết hoặc «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc; khách sạn khác ⇒ 403.</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<ComplaintDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô tìm đơn (R-13-01-5 / 6). Tham số: <paramref name="command"/>; <paramref name="ct"/>. Trả về: ≤ 20 đơn + cờ còn nữa. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Chuỗi tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tìm.</returns>
    Task<APIResponse<ComplaintReservationSearchDTO>> SearchReservations(ComplaintReservationSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: danh sách của ô «Phòng / đơn» (R-13-01-5 / 6). Tham số: <paramref name="key"/> — chuỗi gõ (trống = đơn đang ở); <paramref name="ct"/>. Trả về: ≤ 20 gợi ý. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="key">Chuỗi tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Gợi ý đơn.</returns>
    Task<APIResponse<List<ComplaintReservationChoiceDTO>>> ReservationOptions(string? key, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đơn đã chọn + phòng-đơn. Tham số: <paramref name="id"/> — mã đơn; <paramref name="ct"/>. Trả về: đơn hoặc «Không tìm thấy đơn trong khách sạn này». Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đơn.</returns>
    Task<APIResponse<ComplaintReservationDTO>> GetReservation(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: loại đang Sử dụng + loại đang được khiếu nại tham chiếu (VW-10). Tham số: <paramref name="ct"/>. Trả về: danh sách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Loại khiếu nại.</returns>
    Task<APIResponse<List<ComplaintCategoryOptionDTO>>> CategoryOptions(CancellationToken ct = default);

    /// <summary>Hàm làm gì: người dùng chưa khoá của lõi khớp tên (≤ 20). Tham số: <paramref name="key"/> — từ khoá; <paramref name="ct"/>. Trả về: danh sách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="key">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Người dùng.</returns>
    Task<APIResponse<List<ComplaintUserOptionDTO>>> SearchAssignees(string? key, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ngữ cảnh mở hộp ghi đền bù (M4). Tham số: <paramref name="id"/>; <paramref name="ct"/>. Trả về: ngữ cảnh (kèm mã chặn nếu có). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<ComplaintCompensationContextDTO>> GetCompensationContext(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: giao dịch đền bù hiệu lực của đơn chưa gắn khiếu nại nào (M6). Tham số: <paramref name="id"/> — mã khiếu nại; <paramref name="ct"/>. Trả về: danh sách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ứng viên.</returns>
    Task<APIResponse<List<ComplaintTransactionDTO>>> CompensationCandidates(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: giao dịch hoàn tiền (điều chỉnh) hiệu lực của đơn chưa gắn khiếu nại nào (M13). Tham số: <paramref name="id"/>; <paramref name="ct"/>. Trả về: danh sách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ứng viên.</returns>
    Task<APIResponse<List<ComplaintTransactionDTO>>> RefundCandidates(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K51 ghi khiếu nại. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả / cảnh báo trùng / từ chối. Tác dụng phụ: INSERT Complaint + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> Create(CreateComplaintCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: sửa khiếu nại. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> Edit(EditComplaintCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: phân công. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE AssignedUserId + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> Assign(AssignComplaintCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K52 bắt đầu xử lý. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE Status + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> Start(ComplaintStateCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K53 đã xử lý xong. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> Resolve(ResolveComplaintCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K54 mở lại. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> Reopen(ReopenComplaintCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K55 ghi đền bù qua Folio và gắn vào khiếu nại (một đơn vị nguyên tử). Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả (mã giao dịch, số dư bill). Tác dụng phụ: INSERT Transaction (qua Folio) + UPDATE Complaint + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> Compensate(CompensateComplaintCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: gắn đền bù đã ghi. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE TransactionId + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> LinkCompensation(LinkComplaintTransactionCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: gỡ gắn đền bù. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE TransactionId = NULL + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> UnlinkCompensation(UnlinkComplaintTransactionCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: gắn hoàn tiền. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE RefundTransactionId + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> LinkRefund(LinkComplaintTransactionCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: gỡ gắn hoàn tiền. Tham số: <paramref name="model"/>; <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: UPDATE RefundTransactionId = NULL + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ComplaintSaveResultDTO>> UnlinkRefund(UnlinkComplaintTransactionCommand model, CancellationToken ct = default);
}
