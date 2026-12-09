using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ Rà soát dữ liệu (MOD-11 · F-11-06, đợt 3 A-135) — endpoint <c>Scan*</c> của controller <c>NightAudit</c>. CHỈ ĐỌC dữ liệu nghiệp vụ (R-11-06-2): không khoá <c>TimeSystem</c>, không ghi
/// <c>NightAuditLog</c>, không sự kiện; chỉ ghi nhật ký lõi khi chạy / xuất (R-11-06-3) và bản tạm ở bộ nhớ đệm của lõi. Khách sạn suy từ vai trò (H1).
/// </summary>
public interface INightAuditScanService
{
    /// <summary>Hàm làm gì: đầu màn (ngày hệ thống, trần khoảng, khoảng mặc định, danh mục bộ lọc, lượt gần nhất). Tham số: token. Trả về: dữ liệu đầu màn. Tác dụng phụ: không.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đầu màn.</returns>
    Task<APIResponse<NightAuditScanInfoDTO>> ScanInfo(CancellationToken ct = default);

    /// <summary>Hàm làm gì: chạy một lượt rà soát (R-11-06-2…29). Tham số: lệnh, token (huỷ ⇒ dừng, không lưu). Trả về: kết quả tổng. Tác dụng phụ: một dòng nhật ký lõi + bản tạm.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tổng.</returns>
    Task<APIResponse<NightAuditScanResultDTO>> Scan(NightAuditScanCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: chạy lại riêng một ngày của lượt (R-11-06-26). Tham số: lệnh, token. Trả về: kết quả tổng. Tác dụng phụ: một dòng nhật ký lõi + cập nhật bản tạm.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tổng.</returns>
    Task<APIResponse<NightAuditScanResultDTO>> ScanDay(NightAuditScanDayCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đọc lại kết quả tổng của lượt + trang vướng theo bộ lọc. Tham số: truy vấn, token. Trả về: kết quả. Tác dụng phụ: làm mới hạn trượt.</summary>
    /// <param name="query">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tổng.</returns>
    Task<APIResponse<NightAuditScanResultDTO>> ScanResult(NightAuditScanQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một trang dòng vướng của lượt. Tham số: truy vấn, token. Trả về: trang. Tác dụng phụ: làm mới hạn trượt.</summary>
    /// <param name="query">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang vướng.</returns>
    Task<APIResponse<NightAuditScanIssuePageDTO>> ScanIssues(NightAuditScanQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xuất Excel đúng phần đang hiển thị (R-11-06-30). Tham số: truy vấn (bộ lọc), token. Trả về: tệp. Tác dụng phụ: một dòng nhật ký lõi TRƯỚC khi dựng tệp.</summary>
    /// <param name="query">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp.</returns>
    Task<APIResponse<ExportFileDto>> ScanExport(NightAuditScanQuery query, CancellationToken ct = default);
}
