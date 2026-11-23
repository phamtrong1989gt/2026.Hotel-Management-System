using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của khách sạn (<see cref="Hotel"/>; module <c>Hotel</c>, MOD-02 · F-02-01) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged (qua <see cref="ISearchPagedService{TDTO, TSearch}"/> — Export dùng chính hàm này) · Count · GetById · CreateHotel (K77) · Edit
/// · ChannelSync · CountReferences (DC-12) · SearchDepartments · GetDefaultRateOptions. KHÔNG Create / Delete / Import / hàng loạt (R-02-01-36, listStandard.exclude): vì vậy KHÔNG thuộc <c>ICrudServiceSplit</c>.
/// </summary>
public interface IHotelService :
    IService<Hotel>,
    ISearchPagedService<HotelDTO, HotelSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Không sử dụng, theo bộ lọc Mã / Tên / MST / Điện thoại / Email (bỏ qua cột chip).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(HotelCountCommand command, CancellationToken ct = default);

    /// <summary>Nạp khách sạn mới nhất theo Id (trước khi mở hộp khách sạn).</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<HotelDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>THÊM khách sạn — K77: MỘT giao dịch ghi Hotel + 3 mức thuế phí + Kho chính + EV-18 + nhật ký <c>CreateHotel</c> (R-02-01-30…33).</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn vừa tạo; hoặc lỗi dưới đúng ô / danh sách cảnh báo mềm cần xác nhận.</returns>
    Task<APIResponse<HotelDTO>> CreateHotel(CreateHotelCommand model, CancellationToken ct = default);

    /// <summary>SỬA khách sạn (kể cả Ngừng sử dụng / bật lại) — không ghi <c>ChannelSyncEnabled</c> / <c>ChannelSyncChangedAt</c> (R-02-01-40).</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn đã lưu; hoặc lý do bị từ chối.</returns>
    Task<APIResponse<HotelDTO>> Edit(EditHotelCommand model, CancellationToken ct = default);

    /// <summary>Bật / tắt KẾT NỐI KÊNH BÁN kèm lý do bắt buộc (R-02-01-40…44).</summary>
    /// <param name="model">Lệnh bật / tắt.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn mới nhất; hoặc lý do bị từ chối.</returns>
    Task<APIResponse<HotelDTO>> ChannelSync(HotelChannelSyncCommand model, CancellationToken ct = default);

    /// <summary>Đếm số bản ghi đang tham chiếu khách sạn theo từng bảng (DC-12, R-02-01-37) — cho hộp cảnh báo Ngừng sử dụng M5.</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ các bảng có số đếm &gt; 0; rỗng = ngừng thẳng được.</returns>
    Task<APIResponse<List<HotelReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Tìm ĐƠN VỊ chọn được cho ô «Đơn vị / Mã» (mã khác rỗng, Status true, chưa gắn khách sạn — trừ đơn vị của chính khách sạn đang sửa), tối đa 20 mục.</summary>
    /// <param name="command">Từ khoá + khách sạn đang sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các đơn vị (Code, Name, Id đơn vị).</returns>
    Task<APIResponse<List<HotelDepartmentOptionDTO>>> SearchDepartments(HotelDepartmentLookupCommand command, CancellationToken ct = default);

    /// <summary>Hai danh sách mức mặc định chọn được (phí dịch vụ, thuế) của MỘT khách sạn — các mức đang Sử dụng của <c>TaxAndServiceCharge</c> cùng khách sạn (R-02-01-45, 46).</summary>
    /// <param name="id">Id khách sạn ĐANG MỞ (không phải khách sạn của vai trò).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hai danh sách mức; hoặc «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<HotelDefaultRateOptionsDTO>> GetDefaultRateOptions(int id, CancellationToken ct = default);
}
