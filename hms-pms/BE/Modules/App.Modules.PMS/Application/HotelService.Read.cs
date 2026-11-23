using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="HotelService"/>: SearchPaged · Count (hàng chip) · GetById · CountReferences (DC-12) · SearchDepartments · GetDefaultRateOptions. Không ghi CSDL, không nhật ký. Hotel là dữ liệu CHUNG: MỌI khách sạn kể cả Ngừng sử dụng, không lọc theo khách sạn của vai trò (R-02-01-39, 48).
/// </summary>
public partial class HotelService
{
    /// <summary>Số đơn vị tối đa trả về cho ô «Đơn vị / Mã» (PRD 5.8).</summary>
    private const int MaxDepartmentOptions = 20;

    /// <summary>Tìm kiếm phân trang khách sạn theo Mã / Tên / MST / Điện thoại / Email / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="HotelDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Cỡ trang mặc định 50, tối đa 100; thứ tự mặc định <c>Code</c> tăng dần (entity <c>[SearchDefaultSort]</c>; R-02-01-51); cột sắp ngoài danh sách cho phép rơi về mặc định, không báo lỗi. Địa chỉ KHÔNG tìm được.
    /// Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<HotelDTO>>> SearchPagedAsync(HotelSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<Hotel, HotelSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, NormalizePageSize(command.PageSize), predicate,
                q => q.OrderByDynamic(ValidateSortBy(command.SortBy), command.SortType == "asc"),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Hotel, HotelDTO>(data);
            await _userMapping.MapUserObjectsAsync<HotelDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HotelDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên / MST / Điện thoại / Email; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2). [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(HotelCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<Hotel, HotelCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy khách sạn mới nhất theo Id — nạp lại trước khi mở hộp khách sạn (F-02-01 luồng Sửa bước 1).</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đủ cột tab 1 (kể cả kết nối kênh bán + người sửa cuối), hoặc «Dữ liệu không tồn tại».</returns>
    public async Task<APIResponse<HotelDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi → «Dữ liệu không tồn tại» (PRD 9.10).
            if (entity == null)
                return APIResponseWith<HotelDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HotelDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu khách sạn theo TỪNG bảng (DC-12) — cho hộp cảnh báo Ngừng sử dụng M5.</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>CHỈ bảng có số đếm &gt; 0; rỗng = ngừng thẳng được. «Dữ liệu không tồn tại» khi không còn khách sạn.</returns>
    /// <remarks>
    /// [Rule] Đếm theo <c>HotelId = id</c> trên MỌI bảng ở <see cref="HotelReferenceTables"/> (70 bảng, trừ Hotel) qua bộ đếm KẾT NỐI RIÊNG — ngoài bộ lọc phạm vi (G4). Quy tắc cha–con KHÔNG áp cho khách sạn. Lỗi hạ tầng / thiếu bảng ⇒ báo lỗi RÕ, KHÔNG trả danh sách một phần (fail-closed).
    /// [Side-effect] Chỉ đọc, không nhật ký.
    /// </remarks>
    public async Task<APIResponse<List<HotelReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<HotelReferenceCountDTO>>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<List<HotelReferenceCountDTO>>.StatusOk(await CountReferenceItemsAsync(id, ct));
        }
        catch (HotelReferenceCountException ex)
        {
            _logger.LogError(ex, "Không đếm được số bản ghi tham chiếu của khách sạn (DC-12)");
            return APIResponseWith<List<HotelReferenceCountDTO>>.WithMessage(false, MSG_COUNT_FAILED);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HotelReferenceCountDTO>>(ex); }
    }

    /// <summary>Tìm ĐƠN VỊ cho ô «Đơn vị / Mã» (R-02-01-4): mã khác rỗng, Status true, CHƯA gắn khách sạn nào — trừ đơn vị đang gắn chính khách sạn <c>HotelId</c> (khi sửa).</summary>
    /// <param name="command">Từ khoá (mã / tên chứa) + khách sạn đang sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 20 đơn vị sắp theo Code; chỉ Code / Name / Id đơn vị.</returns>
    /// <remarks>[Rule] PMS CHỈ ĐỌC <c>adm.Department</c> qua danh bạ của lõi (đọc thẳng CSDL, không cache — đơn vị vừa đồng bộ phải thấy ngay). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<HotelDepartmentOptionDTO>>> SearchDepartments(HotelDepartmentLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = command.Key.Trim();
            var departments = await _departments.ListAsync(ct);
            // CHIẾU đúng hai cột (Id, DepartmentMappingId) + AsNoTracking (SearchAsync<TResult> của lõi): hộp tìm gọi mỗi lần gõ phím, không nạp 38 cột × mọi khách sạn.
            var hotels = await _repository.SearchAsync(select: h => new { h.Id, h.DepartmentMappingId }, cancellationToken: ct);
            var taken = hotels.ToDictionary(h => h.DepartmentMappingId, h => h.Id);   // UX_Hotel_DepartmentMappingId: mỗi đơn vị tối đa một khách sạn

            var options = departments
                .Where(d => !string.IsNullOrWhiteSpace(d.Code) && d.IsActive)
                .Where(d => !taken.TryGetValue(d.Id, out var owner) || (command.HotelId is { } editing && owner == editing))
                .Where(d => key.Length == 0
                            || d.Code.Contains(key, StringComparison.OrdinalIgnoreCase)
                            || d.Name.Contains(key, StringComparison.OrdinalIgnoreCase))
                .OrderBy(d => d.Code.Trim(), StringComparer.OrdinalIgnoreCase)
                .Take(MaxDepartmentOptions)
                .Select(d => new HotelDepartmentOptionDTO { Code = d.Code.Trim(), Name = d.Name, DepartmentId = d.Id })
                .ToList();
            return APIResponseWith<List<HotelDepartmentOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HotelDepartmentOptionDTO>>(ex); }
    }

    /// <summary>Hai danh sách mức mặc định chọn được của MỘT khách sạn (R-02-01-45, 46): phí dịch vụ (0–100) và thuế (CHỈ 0 / 5 / 8 / 10), chỉ mức đang Sử dụng.</summary>
    /// <param name="id">Id khách sạn ĐANG MỞ — KHÔNG phải khách sạn của vai trò (ai có quyền <c>Hotel/Edit</c> sửa được mọi khách sạn — R-02-01-48).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hai danh sách sắp theo phần trăm tăng dần; «Dữ liệu không tồn tại» khi không còn khách sạn.</returns>
    /// <remarks>[Rule] Đọc CHÉO khách sạn qua <c>ICrossHotelReadRepository.GetAllFromHotelAsync</c> (đường tường minh của H1); KHÔNG categoryData / cache danh mục (entity theo khách sạn). Mức Tax ngoài {0, 5, 8, 10} (dữ liệu có trước) KHÔNG hiện. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<HotelDefaultRateOptionsDTO>> GetDefaultRateOptions(int id, CancellationToken ct = default)
    {
        try
        {
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<HotelDefaultRateOptionsDTO>.WithMessage(false, ResponseMessages.NotFound);

            var rates = await _taxes.GetAllFromHotelAsync(id, x => x.Status, ct);
            var result = new HotelDefaultRateOptionsDTO
            {
                ServiceCharges = rates.Where(x => x.Type == ETaxServiceChargeType.ServiceCharge).OrderBy(x => x.Percentage).Select(ToRateOption).ToList(),
                TaxRates = rates.Where(x => x.Type == ETaxServiceChargeType.Tax && HotelDefaults.AllowedTaxRates.Contains(x.Percentage)).OrderBy(x => x.Percentage).Select(ToRateOption).ToList(),
            };
            return APIResponseWith<HotelDefaultRateOptionsDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HotelDefaultRateOptionsDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: đếm tham chiếu DC-12 của khách sạn qua bộ đếm kết nối riêng và đổi sang DTO — dùng chung cho <see cref="CountReferences"/> (cho giao diện) và <c>Edit</c> (đếm lại ở máy chủ khi Ngừng sử dụng).
    /// Tham số: <paramref name="hotelId"/> — khách sạn; <paramref name="ct"/> — token huỷ. Trả về: chỉ bảng có Count &gt; 0. Tác dụng phụ: chỉ đọc; ném <see cref="HotelReferenceCountException"/> khi không đếm được.
    /// </summary>
    /// <param name="hotelId">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tham chiếu theo bảng.</returns>
    private async Task<List<HotelReferenceCountDTO>> CountReferenceItemsAsync(int hotelId, CancellationToken ct)
        => (await _references.CountAsync(hotelId, ct)).Select(r => new HotelReferenceCountDTO { TableName = r.TableName, Count = r.Count }).ToList();

    /// <summary>Hàm làm gì: một dòng mức thuế / phí → mục của ô chọn. Tham số: <paramref name="rate"/> — dòng mức. Trả về: DTO nhỏ (Id, phần trăm).</summary>
    /// <param name="rate">Dòng mức thuế / phí.</param>
    /// <returns>Mục ô chọn.</returns>
    private static HotelRateOptionDTO ToRateOption(TaxAndServiceCharge rate) => new() { Id = rate.Id, Percentage = rate.Percentage };

    /// <summary>Hàm làm gì: chuẩn hoá cỡ trang theo R-02-01-51 — không gửi / ≤ 0 → 50; vượt 100 → cắt về 100. Tham số: <paramref name="requested"/> — cỡ trang client gửi (0 = không gửi). Trả về: cỡ trang dùng thật (1…100).</summary>
    /// <param name="requested">Cỡ trang client gửi.</param>
    /// <returns>Cỡ trang dùng thật.</returns>
    private static int NormalizePageSize(int requested)
        => requested <= 0 ? DefaultPageSize : Math.Min(requested, MaxPageSize);

    /// <summary>Hàm làm gì: chỉ cho sắp theo cột trong danh sách cho phép (chặn sắp theo cột lạ). Tham số: <paramref name="sortBy"/> — cột client yêu cầu. Trả về: chính nó nếu hợp lệ, ngược lại chuỗi rỗng (rơi về sắp mặc định Code tăng dần).</summary>
    /// <param name="sortBy">Cột client yêu cầu (có thể rỗng).</param>
    /// <returns>Cột sắp hợp lệ hoặc chuỗi rỗng.</returns>
    private static string ValidateSortBy(string? sortBy)
        => !string.IsNullOrWhiteSpace(sortBy) && _sortableFields.Contains(sortBy.Split(',')[0].Trim()) ? sortBy : string.Empty;
}
