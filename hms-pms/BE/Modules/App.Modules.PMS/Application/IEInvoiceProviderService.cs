using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cấu hình nhà cung cấp hoá đơn điện tử và thiết lập của MỘT khách sạn (MOD-09 · F-09-04). KHÔNG có thao tác xoá cấu hình (R-09-04-15), KHÔNG gọi nhà cung cấp (đợt 1, D87). Không phản hồi nào mang giá trị khoá (R-09-04-38).
/// </summary>
public interface IEInvoiceProviderService : IService<EInvoiceProviderConfig>
{
    /// <summary>Đầu trang: tên khách sạn, cấu hình hiệu lực, cảnh báo Thử (R-09-04-20, -42).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tóm tắt.</returns>
    Task<APIResponse<EInvoiceProviderOverviewDTO>> GetOverviewAsync(CancellationToken ct = default);

    /// <summary>Danh sách dòng cấu hình phân trang, mới nhất trước (R-09-04-39, -40).</summary>
    /// <param name="command">Phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<EInvoiceProviderConfigDTO>>> SearchPagedAsync(EInvoiceProviderSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Một dòng cho hộp sửa kèm trạng thái khoá (R-09-04-9, -16).</summary>
    /// <param name="id">Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<EInvoiceProviderConfigDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Bốn bộ chuyển đổi đã cài (MINVOICE · FAST · VIETTEL · SIMULATOR giả lập — #34 A-144) kèm bảng khả năng (R-09-04-8, -26).</summary>
    /// <returns>Khai báo.</returns>
    APIResponse<List<EInvoiceProviderAdapterDTO>> GetAdapters();

    /// <summary>Thiết lập hiện hành hoặc mặc định (R-09-04-27).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thiết lập.</returns>
    Task<APIResponse<EInvoiceSettingDTO>> GetSettingAsync(CancellationToken ct = default);

    /// <summary>Thêm cấu hình (đổi nhà cung cấp); đóng dòng mở trong cùng giao dịch sau khi người dùng xác nhận (R-09-04-12, -34).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceProviderSaveResultDTO>> CreateEInvoiceProvider(CreateEInvoiceProviderCommand model, CancellationToken ct = default);

    /// <summary>Sửa cấu hình (R-09-04-9, -10, -16, -23).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceProviderSaveResultDTO>> Edit(EditEInvoiceProviderCommand model, CancellationToken ct = default);

    /// <summary>Lưu thiết lập; tạo dòng ở lần lưu đầu (R-09-04-27, -28).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceSettingSaveResultDTO>> EditSetting(EditEInvoiceSettingCommand model, CancellationToken ct = default);
}
