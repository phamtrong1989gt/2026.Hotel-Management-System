using System.Globalization;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Common;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm DÙNG CHUNG của <see cref="ServiceService"/>: câu báo lỗi, gắn tên loại / đơn vị / kho + nhãn hiệu lực + «Chưa gắn sản phẩm» theo LÔ (không N+1), đếm tham chiếu DC-12, dựng dòng nhật ký «trường: cũ → mới» (A-67).
/// Chữ nhật ký dùng <see cref="ChangeLogText"/> của lõi (không tự viết Quote / FlagText — lessons #2).
/// </summary>
public partial class ServiceService
{
    private const string TextActive = "Sử dụng";
    private const string TextInactive = "Ngừng sử dụng";
    private const string TextYes = "Có";
    private const string TextNo = "Không";
    private const string TextMainWarehouse = "Kho chính";

    private const string MSG_TYPE_REQUIRED = "Loại dịch vụ không được để trống";
    private const string MSG_TYPE_NOT_FOUND = "Loại dịch vụ không tồn tại";
    private const string MSG_UNIT_REQUIRED = "Đơn vị tính không được để trống";
    private const string MSG_UNIT_INVALID = "Đơn vị tính không tồn tại hoặc đã ngừng sử dụng";
    private const string MSG_BILLTYPE_INVALID = "Cách ghi bill không hợp lệ";
    private const string MSG_WAREHOUSE_INVALID = "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng";
    private const string MSG_WAREHOUSE_INACTIVE_REENABLE = "Hãy đổi kho xuất của dịch vụ trước";
    private const string MSG_CASH_REQUIRED = "Chọn Có hoặc Không cho ô Vào tiền mặt của ca";
    private const string MSG_CASH_NOT_ALLOWED = "Dịch vụ công nợ không dùng cờ tiền mặt";
    private const string MSG_VALID_RANGE = "Ngày hết hiệu lực không được trước ngày bắt đầu hiệu lực";
    private const string MSG_DISCOUNT_WITH_PRODUCT = "Dịch vụ gắn sản phẩm không thể là giao dịch giảm giá";
    private const string MSG_DISCOUNT_NO_PRODUCT = "Dịch vụ giảm giá không thể gắn sản phẩm";
    private const string MSG_PRICING_NOT_REVENUE = "Chỉ dịch vụ doanh thu mới đổi giá, thuế, phí";
    private const string MSG_PAYMENT_SERVICE = "Dịch vụ thanh toán không có thuế suất / phí dịch vụ — bỏ qua";

    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";
    private static string KeyLockedMessage(int count) => $"Không thể đổi vì đã có {count} bản ghi khác sử dụng";
    private static string BillTypeLockedMessage(int count) => $"Không thể đổi vì còn {count} sản phẩm liên kết; hãy gỡ liên kết ở sản phẩm trước";
    private static string BoundMessage(string bindingCode) => $"Dịch vụ đang được gán cho cấu hình {bindingCode}; hãy bỏ gán trước";
    private static string BoundDiscountMessage(string bindingCode) => $"Dịch vụ đang được gán cho cấu hình {bindingCode} nên không thể là giao dịch giảm giá";
    private static string BoundKeepNetMessage(string bindingCode) => $"Dịch vụ đang được gán cho cấu hình {bindingCode} nên phải giữ IsNET bật";
    private static string ParentInactiveOnCreateMessage(string typeCode) => $"Loại dịch vụ {typeCode} đã ngừng sử dụng";
    private static string ParentInactiveOnReenableMessage(string typeCode) => $"Hãy dùng lại loại dịch vụ {typeCode} trước";

    /// <summary>Hàm làm gì: dựng phản hồi thất bại cho DTO dịch vụ (kèm khoá trường để giao diện đặt lỗi dưới đúng ô). Trả về: <c>APIResponse&lt;ServiceDTO&gt;</c> status false. Tác dụng phụ: không.</summary>
    private static APIResponse<ServiceDTO> Fail(string message, string? field = null)
        => APIResponseWith<ServiceDTO>.WithMessage(false, message, field);

    /// <summary>Hàm làm gì: chữ số hiển thị trong nhật ký — bỏ số 0 thừa sau dấu thập phân, luôn dấu chấm (cố định văn hoá). Trả về: chuỗi. Tác dụng phụ: không.</summary>
    private static string FormatNumber(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: ngày hiển thị trong nhật ký (dd/MM/yyyy) hoặc «(trống)». Trả về: chuỗi. Tác dụng phụ: không.</summary>
    private static string FormatDate(DateOnly? value) => value is { } date ? ChangeLogText.Quote(date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)) : ChangeLogText.Empty;

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="ServiceDTO"/>, gắn tên loại / đơn vị / kho, nhãn hiệu lực và «Chưa gắn sản phẩm», rồi người tạo / sửa (<see cref="MinApplicationUserDTO"/>).
    /// Tham số: <paramref name="entity"/> — entity nguồn; <paramref name="ct"/> — token huỷ. Trả về: DTO đầy đủ. Tác dụng phụ: vài truy vấn đọc (loại / đơn vị / kho / ngày hệ thống / số sản phẩm).
    /// </summary>
    private async Task<ServiceDTO> ToDtoAsync(Service entity, CancellationToken ct)
    {
        var dto = _mapper.Map<ServiceDTO>(entity);
        await HydrateAsync([dto], ct);
        await _userMapping.MapUserObjectAsync<ServiceDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: gắn thuộc tính phẳng cho CẢ trang DTO bằng MỘT truy vấn mỗi bảng (không N+1): tên loại + Nature / PaymentKind / RequireRoom (loại của khách sạn), tên đơn vị (của khách sạn), tên kho, số sản phẩm liên kết (chỉ dịch vụ BillItems), và ngày hệ thống cho nhãn «Chưa hiệu lực» / «Hết hiệu lực» (R-02-10-33).
    /// Tham số: <paramref name="items"/> — các DTO cần gắn; <paramref name="ct"/> — token huỷ. Trả về: không. Tác dụng phụ: đọc CSDL. Loại / đơn vị / kho không còn ⇒ để rỗng; khách sạn chưa có dòng <c>TimeSystem</c> ⇒ hai nhãn hiệu lực KHÔNG hiện [AI-PROPOSED].
    /// </summary>
    private async Task HydrateAsync(List<ServiceDTO>? items, CancellationToken ct)
    {
        if (items == null || items.Count == 0) return;

        var types = (await _serviceTypeRepository.GetByIdsAsync(items.Select(x => x.ServiceTypeId).Distinct().ToList(), ct)).ToDictionary(x => x.Id);

        var unitIds = items.Where(x => x.UnitId is > 0).Select(x => x.UnitId!.Value).Distinct().ToList();
        // Truy vấn THEO ĐIỀU KIỆN (lọc theo khách sạn): đơn vị lạc khách sạn (dữ liệu chưa chuyển theo A-97) để trống tên, không làm cả danh sách bị 403.
        Dictionary<int, string> units = unitIds.Count == 0 ? [] : (await _unitRepository.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);

        var warehouseIds = items.Where(x => x.WarehouseId is > 0).Select(x => x.WarehouseId!.Value).Distinct().ToList();
        Dictionary<int, string> warehouses = warehouseIds.Count == 0 ? [] : (await _warehouseRepository.GetByIdsAsync(warehouseIds, ct)).ToDictionary(x => x.Id, x => x.Name);

        var billItemIds = items.Where(x => x.BillType == EBillType.BillItems).Select(x => x.Id).ToList();
        Dictionary<int, int> products = billItemIds.Count == 0 ? [] : await _productsServiceRepository.CountByServiceAsync(billItemIds, ct);

        var businessDate = await _timeSystemRepository.GetBusinessDateAsync(ct);
        DateOnly? today = businessDate is { } date ? DateOnly.FromDateTime(date) : null;

        foreach (var item in items)
        {
            if (types.TryGetValue(item.ServiceTypeId, out var type))
            {
                item.ServiceTypeName = type.Name;
                item.Nature = type.Nature;
                item.PaymentKind = type.PaymentKind;
                item.RequireRoom = type.RequireRoom;
            }
            if (item.UnitId is > 0 && units.TryGetValue(item.UnitId.Value, out var unitName))
                item.UnitName = unitName;
            if (item.WarehouseId is > 0 && warehouses.TryGetValue(item.WarehouseId.Value, out var warehouseName))
                item.WarehouseName = warehouseName;

            item.ProductCount = products.GetValueOrDefault(item.Id);
            item.NoProduct = item.BillType == EBillType.BillItems && item.ProductCount == 0;   // R-02-10-19
            if (today is { } now && item.IsDiscountTrans)
            {
                item.IsNotYetValid = item.ValidFrom is { } from && from > now;   // R-02-10-33: chỉ để nhìn
                item.IsExpired = item.ValidTo is { } to && to < now;
            }
        }
    }

    /// <summary>
    /// Hàm làm gì: đếm tham chiếu DC-12 của một TẬP dịch vụ bằng MỘT truy vấn mỗi bảng (Transaction, PartnerReceipt, HotelServiceBinding) — CHỈ trong khách sạn của request (repository có phạm vi); KHÔNG tính <c>ProductsService</c> (R-02-10-37).
    /// Tham số: <paramref name="serviceIds"/> — Id dịch vụ (đã được nạp bằng repository có phạm vi); <paramref name="ct"/> — token huỷ. Trả về: <see cref="ServiceReferenceCounts"/>. Tác dụng phụ: ba lần đọc CSDL, không ghi.
    /// </summary>
    private async Task<ServiceReferenceCounts> CountAllReferencesAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct)
    {
        var ids = serviceIds.Distinct().ToList();
        var transactions = await _transactionRepository.CountByServiceAsync(ids, ct);
        var receipts = await _receiptRepository.CountByServiceAsync(ids, ct);
        var bindings = (await _bindingRepository.GetByServiceIdsAsync(ids, ct)).ToDictionary(x => x.ServiceId, x => x.BindingCode);
        return new ServiceReferenceCounts(transactions, receipts, bindings);
    }

    /// <summary>Hàm làm gì: tên đơn vị / kho cho dòng nhật ký (một truy vấn mỗi bảng, chỉ Id xuất hiện trong các bản ghi). Trả về: hai từ điển Id → tên. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<(Dictionary<int, string> Units, Dictionary<int, string> Warehouses)> LookupNamesAsync(IEnumerable<Service> rows, CancellationToken ct)
    {
        var list = rows.ToList();
        var unitIds = list.Where(x => x.UnitId is > 0).Select(x => x.UnitId!.Value).Distinct().ToList();
        var warehouseIds = list.Where(x => x.WarehouseId is > 0).Select(x => x.WarehouseId!.Value).Distinct().ToList();
        // Đơn vị đọc THEO ĐIỀU KIỆN (lọc theo khách sạn): đơn vị cũ lạc khách sạn ghi Id vào nhật ký, không chặn lần sửa.
        Dictionary<int, string> units = unitIds.Count == 0 ? [] : (await _unitRepository.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        Dictionary<int, string> warehouses = warehouseIds.Count == 0 ? [] : (await _warehouseRepository.GetByIdsAsync(warehouseIds, ct)).ToDictionary(x => x.Id, x => x.Name);
        return (units, warehouses);
    }

    private static string UnitText(int? id, Dictionary<int, string> units)
        => id is > 0 ? ChangeLogText.Quote(units.GetValueOrDefault(id.Value) ?? id.Value.ToString(CultureInfo.InvariantCulture)) : ChangeLogText.Empty;

    private static string WarehouseText(int? id, Dictionary<int, string> warehouses)
        => id is > 0 ? ChangeLogText.Quote(warehouses.GetValueOrDefault(id.Value) ?? id.Value.ToString(CultureInfo.InvariantCulture)) : ChangeLogText.Quote(TextMainWarehouse);

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng «trường: (trống) → giá trị» (R-02-10-39, A-67). Revenue ghi đủ cột nghiệp vụ; Payment chỉ Mã · Tên · Loại · Vào tiền mặt · Bắt buộc mã tham chiếu · Trạng thái.
    /// Tham số: <paramref name="data"/> — bản ghi vừa chuẩn hoá; <paramref name="type"/> — loại cha; <paramref name="ct"/> — token huỷ. Trả về: các dòng nhật ký. Tác dụng phụ: đọc tên đơn vị / kho.
    /// </summary>
    private async Task<List<string>> BuildCreateLogLinesAsync(Service data, ServiceType type, CancellationToken ct)
    {
        var (units, warehouses) = await LookupNamesAsync([data], ct);
        var empty = ChangeLogText.Empty;
        var lines = new List<string>
        {
            $"Mã: {empty} → {ChangeLogText.Quote(data.Code)}",
            $"Tên: {empty} → {ChangeLogText.Quote(data.Name)}",
            $"Loại dịch vụ: {empty} → {ChangeLogText.Quote(type.Name)}",
        };
        if (type.Nature == EServiceTypeNature.Revenue)
        {
            lines.Add($"Đơn vị tính: {empty} → {UnitText(data.UnitId, units)}");
            lines.Add($"Giá: {empty} → {FormatNumber(data.Price)}");
            lines.Add($"Thuế suất: {empty} → {FormatNumber(data.TaxRate)}");
            lines.Add($"Phí dịch vụ: {empty} → {FormatNumber(data.ServiceCharge)}");
            lines.Add($"Giá đã gồm thuế phí: {empty} → {ChangeLogText.FlagText(data.IsNET, TextYes, TextNo)}");
            lines.Add($"Cách ghi bill: {empty} → {data.BillType.ToDisplayName()}");
            lines.Add($"Cho sửa giá: {empty} → {ChangeLogText.FlagText(data.IsAllowEditPrice, TextYes, TextNo)}");
            lines.Add($"Giao dịch Discount: {empty} → {ChangeLogText.FlagText(data.IsDiscountTrans, TextYes, TextNo)}");
            if (data.BillType == EBillType.BillItems)
                lines.Add($"Kho xuất: {empty} → {WarehouseText(data.WarehouseId, warehouses)}");
            if (data.IsDiscountTrans && (data.ValidFrom != null || data.ValidTo != null))
            {
                lines.Add($"Có hiệu lực từ ngày: {empty} → {FormatDate(data.ValidFrom)}");
                lines.Add($"Có hiệu lực đến ngày: {empty} → {FormatDate(data.ValidTo)}");
            }
        }
        else
        {
            lines.Add($"Vào tiền mặt: {empty} → {ChangeLogText.FlagText(data.IsCash, TextYes, TextNo)}");
            lines.Add($"Bắt buộc mã tham chiếu thanh toán: {empty} → {ChangeLogText.FlagText(data.RequirePaymentRef, TextYes, TextNo)}");
        }
        lines.Add($"Trạng thái: {empty} → {ChangeLogText.FlagText(data.Status, TextActive, TextInactive)}");
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: so giá trị cũ với bản ghi sau chuẩn hoá và dựng MỘT dòng nhật ký «trường: cũ → mới» cho mỗi trường thực sự đổi (R-02-10-21/22/39, A-67). Giá / Thuế / Phí / IsNET KHÔNG nằm ở lệnh sửa nên không bao giờ có dòng ở đây (đổi qua ChangePricing).
    /// Tham số: <paramref name="before"/> — giá trị cũ; <paramref name="after"/> — giá trị mới; <paramref name="type"/> — loại cha; <paramref name="ct"/> — token huỷ. Trả về: các dòng nhật ký (rỗng = không đổi gì). Tác dụng phụ: đọc tên đơn vị / kho.
    /// </summary>
    private async Task<List<string>> BuildChangeLinesAsync(Service before, Service after, ServiceType type, CancellationToken ct)
    {
        var (units, warehouses) = await LookupNamesAsync([before, after], ct);
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (type.Nature == EServiceTypeNature.Revenue)
        {
            if (before.UnitId != after.UnitId)
                lines.Add($"Đơn vị tính: {UnitText(before.UnitId, units)} → {UnitText(after.UnitId, units)}");
            if (before.BillType != after.BillType)
                lines.Add($"Cách ghi bill: {before.BillType.ToDisplayName()} → {after.BillType.ToDisplayName()}");
            if (before.IsAllowEditPrice != after.IsAllowEditPrice)
                lines.Add($"Cho sửa giá: {ChangeLogText.FlagText(before.IsAllowEditPrice, TextYes, TextNo)} → {ChangeLogText.FlagText(after.IsAllowEditPrice, TextYes, TextNo)}");
            if (before.IsDiscountTrans != after.IsDiscountTrans)
                lines.Add($"Giao dịch Discount: {ChangeLogText.FlagText(before.IsDiscountTrans, TextYes, TextNo)} → {ChangeLogText.FlagText(after.IsDiscountTrans, TextYes, TextNo)}");
            if (before.WarehouseId != after.WarehouseId)
                lines.Add($"Kho xuất: {WarehouseText(before.WarehouseId, warehouses)} → {WarehouseText(after.WarehouseId, warehouses)}");
            if (before.ValidFrom != after.ValidFrom)
                lines.Add($"Có hiệu lực từ ngày: {FormatDate(before.ValidFrom)} → {FormatDate(after.ValidFrom)}");
            if (before.ValidTo != after.ValidTo)
                lines.Add($"Có hiệu lực đến ngày: {FormatDate(before.ValidTo)} → {FormatDate(after.ValidTo)}");
        }
        else
        {
            if (before.IsCash != after.IsCash)
                lines.Add($"Vào tiền mặt: {ChangeLogText.FlagText(before.IsCash, TextYes, TextNo)} → {ChangeLogText.FlagText(after.IsCash, TextYes, TextNo)}");
            if (before.RequirePaymentRef != after.RequirePaymentRef)
                lines.Add($"Bắt buộc mã tham chiếu thanh toán: {ChangeLogText.FlagText(before.RequirePaymentRef, TextYes, TextNo)} → {ChangeLogText.FlagText(after.RequirePaymentRef, TextYes, TextNo)}");
        }
        if (before.Status != after.Status)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, TextActive, TextInactive)} → {ChangeLogText.FlagText(after.Status, TextActive, TextInactive)}");
        return lines;
    }
}
