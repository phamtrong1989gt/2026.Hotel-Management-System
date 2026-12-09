using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ khai báo lưu trú (MOD-07 · F-07-01, 02, 03, 04, 06, 07 — module #37). Mọi đọc / ghi đi qua repository CÓ PHẠM VI khách sạn (H1); <c>HotelId</c> suy từ vai trò (A-83).
/// Lệnh ghi (trừ Làm mới) chống gửi trùng bằng <c>RequestId</c> + <c>CommandRequest</c>; nhật ký / dấu <c>RequestId</c> KHÔNG chứa dữ liệu cá nhân (DEV CHỐT 4).
/// </summary>
public interface IDeclarationService : IService<StayDeclaration>
{
    /// <summary>Hàm làm gì: lưới M1 (R-07-01-36…42). Tham số: lệnh tìm; token huỷ. Trả về: trang dòng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<DeclarationItemDTO>>> SearchPagedAsync(DeclarationSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: hàng chip trạng thái của M1 (mọi bộ lọc trừ trạng thái). Tham số: lệnh tìm; token huỷ. Trả về: chip. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EStayDeclarationStatus>>>> CountAsync(DeclarationSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thẻ đếm toàn khách sạn (R-07-04-15, 18). Tham số: token huỷ. Trả về: thẻ đếm. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thẻ đếm.</returns>
    Task<APIResponse<DeclarationOverdueCountsDTO>> GetOverdueCountsAsync(CancellationToken ct = default);

    /// <summary>Hàm làm gì: giá trị mặc định của bộ lọc (ngày hệ thống, ngưỡng tuổi, giờ giữ file, đầu in). Tham số: token huỷ. Trả về: DTO. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giá trị mặc định.</returns>
    Task<APIResponse<DeclarationFilterDefaultsDTO>> GetFilterDefaultsAsync(CancellationToken ct = default);

    /// <summary>Hàm làm gì: chi tiết một hồ sơ (R-07-01-43). Tham số: mã hồ sơ; token huỷ. Trả về: chi tiết hoặc «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã hồ sơ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<DeclarationDetailDTO>> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: lịch sử của một hồ sơ (con 1-N). Tham số: lệnh tìm; token huỷ. Trả về: trang lịch sử. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang lịch sử.</returns>
    Task<APIResponse<List<DeclarationHistoryDTO>>> SearchHistoryAsync(DeclarationHistorySearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: nút Làm mới dữ liệu (R-07-01-37, 38). Tham số: lệnh; token huỷ. Trả về: bốn số. Tác dụng phụ: ghi hồ sơ / lịch sử, một dòng nhật ký.</summary>
    /// <param name="command">Lệnh làm mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả làm mới.</returns>
    Task<APIResponse<DeclarationRefreshResultDTO>> RefreshAsync(DeclarationRefreshCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: lưới hồ sơ đủ điều kiện xuất (M4 — R-07-02-3). Tham số: lệnh tìm; token huỷ. Trả về: trang dòng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<DeclarationItemDTO>>> SearchExportableAsync(DeclarationSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: lưới lô đã xuất (R-07-02-28), trước đó xử lý lô treo / file hết hạn (R-07-02-16, 17). Tham số: lệnh; token huỷ. Trả về: trang lô. Tác dụng phụ: có thể ghi kết quả lô treo / <c>FileDeletedAt</c>.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang lô.</returns>
    Task<APIResponse<List<DeclarationExportBatchDTO>>> SearchExportsAsync(DeclarationExportSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Xác nhận xuất (K45 — R-07-02-1…27). Tham số: lệnh; token huỷ. Trả về: các lô + hồ sơ bị loại. Tác dụng phụ: tạo lô, đổi trạng thái, ghi file tạm, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="command">Lệnh xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả xuất.</returns>
    Task<APIResponse<DeclarationExportResultDTO>> ExportAsync(DeclarationExportCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tải file của lô (R-07-02-22, 25). Tham số: mã lô; token huỷ. Trả về: tệp hoặc lỗi. Tác dụng phụ: một dòng nhật ký; lô quá hạn ⇒ xoá file + <c>FileDeletedAt</c>.</summary>
    /// <param name="id">Mã lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp.</returns>
    Task<APIResponse<ExportFileDto>> DownloadExportAsync(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: lưới hồ sơ cần xử lý (M7 — R-07-03-6). Tham số: lệnh tìm; token huỷ. Trả về: trang dòng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<DeclarationItemDTO>>> SearchProcessingAsync(DeclarationSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Xác nhận đã khai báo (K46). Tham số: lệnh; token huỷ. Trả về: kết quả từng dòng. Tác dụng phụ: ghi trạng thái, lịch sử, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<DeclarationProcessResultDTO>> ConfirmAsync(DeclarationProcessCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Báo lỗi (K47). Tham số: lệnh; token huỷ. Trả về: kết quả từng dòng. Tác dụng phụ: như <see cref="ConfirmAsync"/>.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<DeclarationProcessResultDTO>> ReportErrorAsync(DeclarationProcessCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Thử lại (K48). Tham số: lệnh; token huỷ. Trả về: kết quả từng dòng. Tác dụng phụ: như <see cref="ConfirmAsync"/>.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<DeclarationProcessResultDTO>> RetryAsync(DeclarationProcessCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Khai báo lại (K49). Tham số: lệnh; token huỷ. Trả về: kết quả từng dòng. Tác dụng phụ: như <see cref="ConfirmAsync"/>; lý do chỉ vào nhật ký.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<DeclarationProcessResultDTO>> RedeclareAsync(DeclarationProcessCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: lưới Nhắc khai báo quá hạn (M12 — R-07-04-3…16). Tham số: lệnh tìm; token huỷ. Trả về: trang dòng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<DeclarationItemDTO>>> SearchOverdueAsync(DeclarationOverdueSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ba thẻ dữ liệu cá nhân (M13…M15 — R-07-06-27…30). Tham số: lệnh tìm; token huỷ. Trả về: trang dòng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<DeclarationPersonalDataItemDTO>>> SearchPersonalDataAsync(DeclarationPersonalDataSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: danh sách khách lưu trú (M16 Xem — R-07-07-5…22, 32, 34). Tham số: lệnh; token huỷ. Trả về: trang dòng. Tác dụng phụ: một dòng nhật ký khi <c>LogView</c>.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<DeclarationGuestListRowDTO>>> SearchGuestListAsync(DeclarationGuestListCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Xuất Excel danh sách khách lưu trú (R-07-07-28, 31, 34). Tham số: lệnh; token huỷ. Trả về: tệp xlsx. Tác dụng phụ: một dòng nhật ký.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp.</returns>
    Task<APIResponse<ExportFileDto>> ExportGuestListAsync(DeclarationGuestListCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: dữ liệu bản in danh sách khách lưu trú (R-07-07-29). Tham số: lệnh; token huỷ. Trả về: đầu in + mọi dòng. Tác dụng phụ: một dòng nhật ký.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu in.</returns>
    Task<APIResponse<DeclarationGuestListPrintDTO>> PrintGuestListAsync(DeclarationGuestListCommand command, CancellationToken ct = default);
}
