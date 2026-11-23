using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="PartnerGroupService"/>: SearchPaged · Count (hàng chip) · GetById · SearchHotels (ô lọc Khách sạn) · CountReferences · CountReferencesBatch. Không ghi CSDL, không nhật ký.
/// Mặc định chỉ thấy nhóm của khách sạn của vai trò (repository có phạm vi — R-03-01-1); hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (bộ lọc <c>HotelScopeViolationFilter</c>).
/// ĐỌC CHÉO (R-03-01-2; A-93 mục 1): CHỈ <c>SearchPaged</c> và <c>Count</c> khi <c>HotelId</c> khác khách sạn của vai trò — đi bằng đường TƯỜNG MINH <c>ICrossHotelReadRepository.GetAllFromHotelAsync</c> của H1, khách sạn phải đang Sử dụng; KHÔNG nới repository mặc định.
/// </summary>
public partial class PartnerGroupService
{
    /// <summary>Tìm kiếm phân trang nhóm đối tác theo Mã / Tên / Nhóm OTA / Trạng thái; <c>HotelId</c> khác khách sạn của vai trò ⇒ đọc chéo CHỈ-ĐỌC.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp (+ <c>HotelId</c> của ô lọc Khách sạn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="PartnerGroupDTO"/> kèm tổng số dòng và tên khách sạn.</returns>
    /// <remarks>
    /// [Rule] Cỡ trang mặc định 50, tối đa 100 (R-03-01-20; <c>ListStandard.ClampPageSize</c>); thứ tự mặc định <c>Id</c> giảm dần (fallback của <c>OrderByDynamic</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// Khách sạn xem = khách sạn của vai trò (hoặc trống) ⇒ truy vấn có phạm vi, phân trang ở CSDL. Khác ⇒ khách sạn phải tồn tại và đang Sử dụng (không thì «Khách sạn không hợp lệ», field <c>HotelId</c>), rồi <c>GetAllFromHotelAsync</c> kèm CÙNG điều kiện,
    /// sắp + cắt trang TRONG BỘ NHỚ (hàm lõi không phân trang; số nhóm mỗi khách sạn rất ít) [AI-PROPOSED]. Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp. GIỚI HẠN [chưa kiểm trên SQL Server thật]: nhánh đọc chéo sắp CHUỖI trong bộ nhớ bằng comparer mặc định theo văn hoá còn nhánh khách sạn của vai trò sắp ở SQL Server theo collation ⇒ thứ tự chuỗi có dấu (Mã / Tên) có thể khác nhau giữa hai chế độ. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<PartnerGroupDTO>>> SearchPagedAsync(PartnerGroupSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(command.HotelId, ct);
            if (view.Error != null)
                return APIResponseWith<List<PartnerGroupDTO>>.WithMessage(false, view.Error, nameof(PartnerGroupSearchPagedCommand.HotelId));

            var predicate = SearchBuilder.BuildPredicate<PartnerGroup, PartnerGroupSearchPagedCommand>(command);
            var size = ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            APIResponse<List<PartnerGroup>> data;
            if (!view.IsCrossHotel)
            {
                data = await _repository.SearchPagedAsync(command.PageIndex, size, predicate, q => q.OrderByDynamic(sortBy, ascending), cancellationToken: ct);
            }
            else
            {
                // ĐỌC CHÉO tường minh, CHỈ ĐỌC (không theo dõi thay đổi): sắp rồi cắt trang trong bộ nhớ; khoá phụ Id giảm dần để thứ tự tất định.
                var rows = await _repository.GetAllFromHotelAsync(view.HotelId, predicate, ct);
                var page = Math.Max(command.PageIndex, 1);
                var items = rows.AsQueryable().OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id).Skip((page - 1) * size).Take(size).ToList();
                data = APIResponseWith<List<PartnerGroup>>.WithData(items, rows.Count, size, page);
            }

            var result = await _response.WithSearchPaged<PartnerGroup, PartnerGroupDTO>(data);
            await _userMapping.MapUserObjectsAsync<PartnerGroupDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            await HydrateHotelNamesAsync(result.Data, ct);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerGroupDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (G1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên / Nhóm OTA / Khách sạn; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16); khách sạn xem khác khách sạn của vai trò ⇒ đếm trên kết quả đọc chéo. [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(PartnerGroupCountCommand command, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(command.HotelId, ct);
            if (view.Error != null)
                return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.WithMessage(false, view.Error, nameof(PartnerGroupCountCommand.HotelId));

            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<PartnerGroup, PartnerGroupCountCommand>(command);

            Dictionary<bool, int> raw;
            if (!view.IsCrossHotel)
            {
                raw = await _repository.CountByStatusAsync(predicate, ct);
            }
            else
            {
                var rows = await _repository.GetAllFromHotelAsync(view.HotelId, predicate, ct);
                raw = rows.GroupBy(x => x.Status).ToDictionary(g => g.Key, g => g.Count());
            }
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy nhóm mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-03-01 luồng Sửa bước 1).</summary>
    /// <param name="id">Id nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn; thuộc khách sạn khác ⇒ 403, không trả dữ liệu (R-03-01-1). KHÔNG dùng để đọc chéo.</returns>
    public async Task<APIResponse<PartnerGroupDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.8).
            if (entity == null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<PartnerGroupDTO>.StatusOk(await ToDtoAsync(entity, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerGroupDTO>(ex); }
    }

    /// <summary>Danh sách khách sạn cho ô lọc Khách sạn (VW-07): mọi khách sạn đang Sử dụng + khách sạn của vai trò.</summary>
    /// <param name="key">Từ khoá Mã / Tên (không phân biệt hoa thường); trống = 10 mục đầu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 10 khách sạn, khách sạn của vai trò (<c>IsCurrent</c>) xếp đầu rồi theo Mã.</returns>
    /// <remarks>
    /// [Rule] Khách sạn Ngừng sử dụng KHÔNG có trong danh sách (R-03-01-2), trừ khách sạn của vai trò (luôn có mặt để người dùng đổi về). Giai đoạn 1 danh sách chọn gồm MỌI khách sạn Sử dụng (A-10, D12 luồng phẳng).
    /// Nợ bảo mật lõi (A-84 vòng ba mục 6a): chưa kiểm vai trò ở khách sạn nguồn — hợp lệ giai đoạn 1. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<PartnerGroupHotelOptionDTO>>> SearchHotels(string? key, CancellationToken ct = default)
    {
        try
        {
            var current = await _hotelContext.RequireHotelIdAsync(ct);
            var keyword = (key ?? string.Empty).Trim().ToLower();

            var hotels = await _hotelRepository.SearchTopAsync(
                MaxHotelOptions,
                x => (x.Status || x.Id == current) && (keyword == "" || x.Code.ToLower().Contains(keyword) || x.Name.ToLower().Contains(keyword)),
                q => q.OrderBy(x => x.Id == current ? 0 : 1).ThenBy(x => x.Code),
                cancellationToken: ct);

            var options = hotels
                .Select(x => new PartnerGroupHotelOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}", IsCurrent = x.Id == current })
                .ToList();
            return APIResponseWith<List<PartnerGroupHotelOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerGroupHotelOptionDTO>>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một nhóm theo từng bảng (cho hộp xoá G3 — R-03-01-13).</summary>
    /// <param name="id">Id nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng) chỉ gồm bảng có tổng &gt; 0; rỗng = không còn tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Đếm TRONG khách sạn của vai trò (repository có phạm vi) [AI-PROPOSED]. Id nhóm của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (hàm THEO ID nhất quán — A-84 mục 5); Id không còn ⇒ danh sách rỗng (không báo lỗi).
    /// [Side-effect] Chỉ đọc, không nhật ký; thêm MỘT truy vấn tồn tại theo Id.
    /// </remarks>
    public async Task<APIResponse<List<PartnerGroupReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Nhóm của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<PartnerGroupReferenceCountDTO>>.StatusOk([]);

            return APIResponseWith<List<PartnerGroupReferenceCountDTO>>.StatusOk((await CountReferencesAsync([id], ct)).Items(id));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerGroupReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp đếm-trước của «Xoá hàng loạt» (recipe B24): mọi dòng đã chọn có tổng tham chiếu &gt; 0.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng) có tổng &gt; 0, sắp theo Id; rỗng = đi thẳng bước xoá hàng loạt của lõi.</returns>
    /// <remarks>
    /// [Rule] Mọi trạng thái (khác Zone: KHÔNG phục vụ Ngừng sử dụng — R-03-01-12). Id không còn bị bỏ qua. Có Id của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, không trả một phần (<c>GetByIdsAsync</c> có phạm vi — A-84 mục 5; giao diện chỉ gửi Id của trang đang xem).
    /// Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác. [Side-effect] Một truy vấn tải dòng + MỘT GROUP BY mỗi bảng; không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED].
    /// </remarks>
    public async Task<APIResponse<List<PartnerGroupBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<PartnerGroupBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<PartnerGroupBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var groups = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var counts = await CountReferencesAsync(groups.Select(x => x.Id).ToList(), ct);

            var items = groups
                .Select(x => new PartnerGroupBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts.Total(x.Id) })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<PartnerGroupBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerGroupBatchReferenceCountDTO>>(ex); }
    }
}
