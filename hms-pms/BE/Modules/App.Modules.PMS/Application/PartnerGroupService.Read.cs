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
    /// sắp + cắt trang TRONG BỘ NHỚ (hàm lõi không phân trang; số nhóm mỗi khách sạn rất ít) [AI-PROPOSED], có TRẦN <see cref="MaxCrossHotelRows"/> (quá ⇒ lỗi rõ, field <c>HotelId</c>). Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp;
    /// các trang của cùng request dùng lại MỘT ảnh chụp (<see cref="LoadCrossHotelAsync"/>) — xuất không còn đọc lại toàn bộ mỗi trang. GIỚI HẠN [chưa kiểm trên SQL Server thật]: nhánh đọc chéo sắp CHUỖI trong bộ nhớ bằng comparer mặc định theo văn hoá còn nhánh khách sạn của vai trò sắp ở SQL Server theo collation ⇒ thứ tự chuỗi có dấu (Mã / Tên) có thể khác nhau giữa hai chế độ. [Side-effect] Không ghi.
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
                // ĐỌC CHÉO tường minh, CHỈ ĐỌC (không theo dõi thay đổi): sắp rồi cắt trang trong bộ nhớ; khoá phụ Id giảm dần để thứ tự tất định. Quá trần ⇒ lỗi rõ (A-140, A-131(2)).
                var rows = await LoadCrossHotelAsync(view.HotelId, predicate, CrossHotelKey(view.HotelId, command.Code, command.Name, command.IsOta, command.Status), ct);
                if (rows is null)
                    return APIResponseWith<List<PartnerGroupDTO>>.WithMessage(false, CrossHotelTooManyMessage, nameof(PartnerGroupSearchPagedCommand.HotelId));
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
                var rows = await LoadCrossHotelAsync(view.HotelId, predicate, CrossHotelKey(view.HotelId, command.Code, command.Name, command.IsOta, null), ct);
                if (rows is null)
                    return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.WithMessage(false, CrossHotelTooManyMessage, nameof(PartnerGroupCountCommand.HotelId));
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

            var readable = (await _crossHotel.ReadableHotelIdsAsync(ct)).ToList();   // A-243: chỉ khách sạn người dùng được xem
            var hotels = await _hotelRepository.SearchTopAsync(
                MaxHotelOptions,
                x => (x.Id == current || readable.Contains(x.Id)) && (keyword == "" || x.Code.ToLower().Contains(keyword) || x.Name.ToLower().Contains(keyword)),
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

            var items = (await CountReferencesAsync([id], ct)).Items(id);
            var orders = items.Find(x => x.TableName == PartnerGroupReferenceCounts.TableReservation);
            if (orders != null)   // phần ĐANG MỞ cho hộp cảnh báo Ngừng sử dụng (A-241)
                orders.OpenCount = (await _reservationRepository.CountOpenByPartnerGroupAsync([id], ct)).GetValueOrDefault(id);
            return APIResponseWith<List<PartnerGroupReferenceCountDTO>>.StatusOk(items);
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
            var open = await _reservationRepository.CountOpenByPartnerGroupAsync(groups.Where(x => x.Status).Select(x => x.Id).ToList(), ct);   // A-241: dòng đã Ngừng ⇒ 0 (không còn gì để cảnh báo)

            var items = groups
                .Select(x => new PartnerGroupBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts.Total(x.Id), OpenCount = open.GetValueOrDefault(x.Id) })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<PartnerGroupBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerGroupBatchReferenceCountDTO>>(ex); }
    }

    /// <summary>
    /// Trần CỨNG số nhóm khớp bộ lọc khi ĐỌC CHÉO khách sạn khác (A-140 «PartnerGroup đọc chéo có trần»; A-131(2)). Hàm đọc chéo của H1 (<c>GetAllFromHotelAsync</c>) không phân trang ở CSDL nên nhánh đọc chéo sắp + cắt trang
    /// trong bộ nhớ; quá trần ⇒ lỗi rõ «hãy lọc hẹp hơn» thay vì trả trang từ một tập không giới hạn. [AI-PROPOSED: 1000 — một khách sạn thường chỉ vài chục nhóm; phân trang ở CSDL cần thêm hàm vào lớp nền HotelScope (ngoài module — backlog).]
    /// </summary>
    public const int MaxCrossHotelRows = 1000;

    /// <summary>Câu báo khi đọc chéo vượt <see cref="MaxCrossHotelRows"/>.</summary>
    private static readonly string CrossHotelTooManyMessage = $"Khách sạn đang xem có hơn {MaxCrossHotelRows} nhóm đối tác khớp bộ lọc — hãy lọc hẹp hơn theo Mã / Tên";

    /// <summary>
    /// Ảnh chụp lượt đọc chéo gần nhất TRONG request này (dịch vụ có vòng đời theo request): Xuất Excel gọi <see cref="SearchPagedAsync"/> lại từng trang với CÙNG bộ lọc ⇒ đọc CSDL MỘT lần rồi cắt trang từ ảnh chụp
    /// (trước đây mỗi trang đọc lại toàn bộ — O(N²)); các trang của một lần xuất cũng nhất quán với nhau. Khoá = khách sạn + bộ lọc (không gồm trang / sắp xếp).
    /// </summary>
    private (string Key, List<PartnerGroup> Rows)? _crossHotelSnapshot;

    /// <summary>Hàm làm gì: dựng khoá ảnh chụp đọc chéo từ khách sạn + bộ lọc. Tham số: khách sạn xem và các ô lọc. Trả về: chuỗi khoá. Tác dụng phụ: không.</summary>
    /// <param name="hotelId">Khách sạn đang xem.</param>
    /// <param name="code">Ô lọc Mã.</param>
    /// <param name="name">Ô lọc Tên.</param>
    /// <param name="isOta">Ô lọc Nhóm OTA.</param>
    /// <param name="status">Ô lọc Trạng thái (null cho Count — cột chip không lọc theo chính nó).</param>
    /// <returns>Khoá.</returns>
    private static string CrossHotelKey(int hotelId, string? code, string? name, bool? isOta, bool? status)
        => string.Join('\u001F', hotelId, code ?? string.Empty, name ?? string.Empty, isOta?.ToString() ?? "-", status?.ToString() ?? "-");

    /// <summary>
    /// Hàm làm gì: đọc chéo CHỈ-ĐỌC các nhóm của khách sạn <paramref name="hotelId"/> khớp <paramref name="predicate"/>, dùng lại ảnh chụp khi cùng khoá; vượt <see cref="MaxCrossHotelRows"/> ⇒ null (nơi gọi báo lỗi rõ).
    /// Tham số: khách sạn xem, điều kiện lọc, khoá ảnh chụp, token huỷ. Trả về: danh sách (không theo dõi) hoặc null khi quá trần. Tác dụng phụ: tối đa MỘT lần đọc CSDL cho mỗi khoá trong request.
    /// </summary>
    /// <param name="hotelId">Khách sạn đang xem (khác khách sạn của vai trò).</param>
    /// <param name="predicate">Điều kiện lọc của lưới.</param>
    /// <param name="key">Khoá ảnh chụp (<see cref="CrossHotelKey"/>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các nhóm, hoặc null khi quá trần.</returns>
    private async Task<List<PartnerGroup>?> LoadCrossHotelAsync(int hotelId, System.Linq.Expressions.Expression<Func<PartnerGroup, bool>> predicate, string key, CancellationToken ct)
    {
        if (_crossHotelSnapshot is not { } snapshot || snapshot.Key != key)
        {
            snapshot = (key, await _repository.GetAllFromHotelAsync(hotelId, predicate, ct));
            _crossHotelSnapshot = snapshot;
        }
        return snapshot.Rows.Count > MaxCrossHotelRows ? null : snapshot.Rows;
    }
}
