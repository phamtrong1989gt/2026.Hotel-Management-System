using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Báo cáo khách (MOD-15, module #48 — A-133): sáu báo cáo CHỈ ĐỌC của khách sạn đang làm việc (F-15-14 … F-15-19) + hộp chi tiết đơn + Xuất / In. KHÔNG ghi bảng nào của PMS (R-15-14-1).
/// Root kỹ thuật = <see cref="ReservationRoom"/> dùng chung (chủ Reservation #28).
/// </summary>
public interface IGuestReportService : IService<ReservationRoom>
{
    /// <summary>Hàm làm gì: ngữ cảnh màn (D, mặc định ngày, trần, ô lọc). Tham số: token. Trả về: ngữ cảnh. Tác dụng phụ: không ghi.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<GuestReportContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô lọc Đối tác tìm qua máy chủ (R-15-19-8). Tham số: chuỗi tìm + trang. Trả về: trang đối tác. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Chuỗi tìm + trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang đối tác.</returns>
    Task<APIResponse<List<GuestReportOptionDTO>>> GetPartners(GuestReportPartnerQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-14 khách theo quốc tịch và hạng khách. Tham số: bộ lọc. Trả về: bảng + khối tổng hợp. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<GuestReportGuestPageDTO>> GetGuestsByNationality(GuestReportRangeQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-15 tỷ lệ huỷ và NoShow. Tham số: bộ lọc. Trả về: bảng. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<GuestReportCancelPageDTO>> GetCancelNoShow(GuestReportCancelQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-16 số đêm lưu trú trung bình và số khách. Tham số: bộ lọc. Trả về: bảng. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<GuestReportStayPageDTO>> GetStayLength(GuestReportStayQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-17 danh sách dịch vụ sử dụng. Tham số: bộ lọc. Trả về: trang giao dịch + hàng Tổng. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<GuestReportServiceUsagePageDTO>> GetServiceUsage(GuestReportServiceUsageQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-18 thanh toán của khách. Tham số: bộ lọc. Trả về: trang giao dịch + hai bảng tổng. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<GuestReportPaymentPageDTO>> GetGuestPayments(GuestReportPaymentQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-19 báo cáo theo đơn — lần gọi đầu. Tham số: bộ lọc. Trả về: trang đầu + hàng Tổng + danh sách mã đơn. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<GuestReportOrderPageDTO>> GetOrders(GuestReportOrderQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-19 lật trang — tiền của đúng các đơn gửi lên. Tham số: mã đơn + mốc đọc. Trả về: dòng đơn. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Mã đơn + mốc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng đơn.</returns>
    Task<APIResponse<List<GuestReportOrderRowDTO>>> GetOrderRows(GuestReportOrderRowsQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: hộp chi tiết một đơn (M7). Tham số: mã đơn + trang. Trả về: trang giao dịch + tổng theo nhóm. Tác dụng phụ: không ghi.</summary>
    /// <param name="query">Mã đơn + trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<GuestReportOrderDetailDTO>> GetOrderDetail(GuestReportOrderDetailQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Xuất Excel báo cáo đang xem. Tham số: lệnh. Trả về: tệp. Tác dụng phụ: một dòng adm.Log TRƯỚC khi dựng tệp.</summary>
    /// <param name="command">Lệnh Xuất.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    Task<APIResponse<ExportFileDto>> Export(GuestReportOutputCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: In báo cáo đang xem. Tham số: lệnh. Trả về: đầu báo cáo + mọi dòng. Tác dụng phụ: một dòng adm.Log TRƯỚC khi trả bản in.</summary>
    /// <param name="command">Lệnh In.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Bản in.</returns>
    Task<APIResponse<GuestReportPrintDTO>> Print(GuestReportOutputCommand command, CancellationToken ct = default);
}
