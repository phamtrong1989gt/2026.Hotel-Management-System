using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Ánh xạ mức thuế sang loại thuế suất của MỘT khách sạn (MOD-09 · F-09-05). Không đọc / sửa hoá đơn (R-09-05-15), không sự kiện.</summary>
public interface IEInvoiceTaxRateMapService : IService<EInvoiceTaxRateMap>
{
    /// <summary>Danh sách ánh xạ + khung mức chưa ánh xạ (R-09-05-16, -17).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Toàn bộ màn.</returns>
    Task<APIResponse<EInvoiceTaxRateMapOverviewDTO>> GetOverviewAsync(CancellationToken ct = default);

    /// <summary>Một dòng ánh xạ.</summary>
    /// <param name="id">Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng.</returns>
    Task<APIResponse<EInvoiceTaxRateMapDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Thêm ánh xạ (R-09-05-3…7).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> CreateEInvoiceTaxRateMap(CreateEInvoiceTaxRateMapCommand model, CancellationToken ct = default);

    /// <summary>Đổi loại thuế suất (R-09-05-13).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> Edit(EditEInvoiceTaxRateMapCommand model, CancellationToken ct = default);

    /// <summary>Xoá cứng một ánh xạ (R-09-05-14).</summary>
    /// <param name="id">Id.</param>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> Delete(int id, string? requestId, CancellationToken ct = default);

    /// <summary>Thêm ba mức phổ biến còn thiếu (R-09-05-9, -10).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceTaxRateMapSaveResultDTO>> SeedDefault(SeedDefaultEInvoiceTaxRateMapCommand model, CancellationToken ct = default);
}
