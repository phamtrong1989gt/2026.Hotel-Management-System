using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần LUẬT của <see cref="ServiceService"/>: chuẩn hoá + kiểm các ô theo Nature của loại cha (R-02-10-7…11, 22–25, 28, 30, 32), kiểm miền Giá / Thuế / Phí (dùng chung với Đổi giá thuế phí và Nhập Excel), các khoá khi SỬA (IsCash · BillType · IsDiscountTrans · Status).
/// Không tự ghi CSDL; chỉ đọc qua repository có phạm vi.
/// </summary>
public partial class ServiceService
{
    /// <summary>
    /// Hàm làm gì: chuẩn hoá <paramref name="target"/> theo Nature của loại cha và kiểm các ô; KHÔNG tin giá trị gửi lên ở ô không áp dụng (Payment: ép Price 0 · UnitId trống · TaxRate 0 · ServiceCharge 0 · IsNET false · BillType Default · cờ giá / Discount false · kho / ngày trống — R-02-10-7).
    /// Tham số: <paramref name="target"/> — bản ghi sẽ lưu (thêm: mới; sửa: bản ghi đang theo dõi, ĐÃ chụp <paramref name="before"/>); <paramref name="before"/> — giá trị cũ (null khi thêm); <paramref name="input"/> — giá trị gửi lên; <paramref name="type"/> — loại cha; <paramref name="ct"/> — token huỷ.
    /// Trả về: lỗi dưới đúng ô (kèm khoá trường) hoặc null khi hợp lệ. Tác dụng phụ: ghi vào <paramref name="target"/> (không lưu CSDL).
    /// </summary>
    private async Task<APIResponse<ServiceDTO>?> ApplyNatureRulesAsync(Service target, Service? before, ServiceInput input, ServiceType type, CancellationToken ct)
    {
        if (type.Nature == EServiceTypeNature.Revenue)
            return await ApplyRevenueRulesAsync(target, before, input, ct);

        // ── Payment (Nature 1): các ô Revenue không áp dụng — lưu giá trị cố định (R-02-10-7, BR-M02-154) ──
        target.UnitId = null;
        target.Price = 0;
        target.TaxRate = 0;
        target.ServiceCharge = 0;
        target.IsNET = false;
        target.BillType = EBillType.Default;
        target.IsAllowEditPrice = false;
        target.IsDiscountTrans = false;
        target.WarehouseId = null;
        target.ValidFrom = null;
        target.ValidTo = null;

        if (type.PaymentKind == EServiceTypePaymentKind.Receivable)
        {
            // [Guard] Loại ghi công nợ: ô tiền mặt ẩn, lưu false; lệnh mang IsCash true ⇒ CASH_NOT_ALLOWED (R-02-10-25).
            if (input.IsCash == true)
                return Fail(MSG_CASH_NOT_ALLOWED, nameof(CreateServiceCommand.IsCash));
            target.IsCash = false;
        }
        else
        {
            // [Guard] Thêm bắt buộc chọn Có / Không, KHÔNG điền sẵn (R-02-10-24); sửa không gửi ⇒ giữ giá trị đang lưu.
            var cash = input.IsCash ?? before?.IsCash;
            if (cash is null)
                return Fail(MSG_CASH_REQUIRED, nameof(CreateServiceCommand.IsCash));
            target.IsCash = cash.Value;
        }

        // RequirePaymentRef (R-02-10-28, dev 2026-12-09 «không ép mã tham chiếu»): đủ điều kiện khi Payment và IsCash false — thêm không gửi ⇒ false; sửa không gửi ⇒ giữ nếu trước đó cũng đủ điều kiện, ngược lại false; không đủ điều kiện ⇒ false bất kể giá trị gửi lên.
        if (target.IsCash)
            target.RequirePaymentRef = false;
        else
        {
            var wasEligible = before is { IsCash: false };
            target.RequirePaymentRef = input.RequirePaymentRef ?? (wasEligible && before!.RequirePaymentRef);
        }
        return null;
    }

    /// <summary>Hàm làm gì: nhánh Revenue của <see cref="ApplyNatureRulesAsync"/> — bắt buộc Đơn vị / Giá / Thuế / Phí / IsNET khi THÊM, Cách ghi bill, Giao dịch Discount, Kho xuất, ngày hiệu lực; IsCash / RequirePaymentRef ép false (R-02-10-25, 28).</summary>
    private async Task<APIResponse<ServiceDTO>?> ApplyRevenueRulesAsync(Service target, Service? before, ServiceInput input, CancellationToken ct)
    {
        // [Guard] Đơn vị tính bắt buộc (R-02-10-8).
        if (input.UnitId is not > 0)
            return Fail(MSG_UNIT_REQUIRED, nameof(CreateServiceCommand.UnitId));
        // [Guard] Đơn vị phải cùng khách sạn ở MỌI lần ghi, kể cả khi giữ nguyên (R-02-10-1 / 8, A-84 mục 2 — không có khoá ngoại vật lý): khách sạn khác ⇒ HotelAccessDeniedException (403), không tồn tại ⇒ lỗi dưới ô.
        if (!await _unitRepository.ExistsInSameHotelAsync(input.UnitId.Value, ct))
            return Fail(MSG_UNIT_INVALID, nameof(CreateServiceCommand.UnitId));
        // [Guard] Chỉ nhận đơn vị đang Sử dụng — kiểm khi THÊM hoặc khi ĐỔI đơn vị (đơn vị cũ đã ngừng vẫn giữ được khi không đổi).
        if (before == null || before.UnitId != input.UnitId)
        {
            var unit = await _unitRepository.GetByIdAsync(input.UnitId.Value, cancellationToken: ct);
            if (unit is not { Status: true })
                return Fail(MSG_UNIT_INVALID, nameof(CreateServiceCommand.UnitId));
        }
        target.UnitId = input.UnitId;

        // Giá / Thuế / Phí / IsNET: nhập khi THÊM; sửa giữ nguyên (đổi qua ChangePricing — R-02-10-15, lệnh sửa không mang).
        if (before == null)
        {
            var invalid = ValidatePricing<ServiceDTO>(input.Price, input.TaxRate, input.ServiceCharge, input.IsNET);
            if (invalid != null)
                return invalid;
            target.Price = input.Price!.Value;
            target.TaxRate = input.TaxRate!.Value;
            target.ServiceCharge = input.ServiceCharge!.Value;
            target.IsNET = input.IsNET!.Value;
        }

        // [Guard] BillType chỉ 0 / 1 — giá trị số ngoài miền vẫn giải mã được từ JSON nên phải kiểm tường minh (R-02-10-19).
        if (!Enum.IsDefined(input.BillType))
            return Fail(MSG_BILLTYPE_INVALID, nameof(CreateServiceCommand.BillType));
        target.BillType = input.BillType;
        target.IsAllowEditPrice = input.IsAllowEditPrice;
        target.IsDiscountTrans = input.IsDiscountTrans;

        // [Guard] DISCOUNT_CONFLICT (R-02-10-23a/c): dịch vụ gắn sản phẩm không là giao dịch giảm giá; đã là giảm giá thì không đổi sang gắn sản phẩm.
        if (target.IsDiscountTrans && target.BillType == EBillType.BillItems)
        {
            return before is { IsDiscountTrans: true }
                ? Fail(MSG_DISCOUNT_NO_PRODUCT, nameof(CreateServiceCommand.BillType))
                : Fail(MSG_DISCOUNT_WITH_PRODUCT, nameof(CreateServiceCommand.IsDiscountTrans));
        }

        // Kho xuất chỉ ở BillType 1; trống = Kho chính (R-02-10-30). Chỉ kiểm khi đặt kho MỚI (R-02-10-30: lệnh sửa không đổi kho thì không kiểm lại).
        if (target.BillType == EBillType.BillItems && input.WarehouseId is > 0)
        {
            var warehouseId = input.WarehouseId.Value;
            if (before == null || before.WarehouseId != warehouseId)
            {
                try
                {
                    await _warehouseRepository.RequireSameHotelAsync(warehouseId, ct);   // khách sạn KHÁC ⇒ HotelAccessDeniedException (403)
                }
                catch (HotelReferenceNotFoundException)
                {
                    return Fail(MSG_WAREHOUSE_INVALID, nameof(CreateServiceCommand.WarehouseId));
                }
                var warehouse = await _warehouseRepository.GetByIdAsync(warehouseId, cancellationToken: ct);
                if (warehouse == null || !warehouse.IsActive)
                    return Fail(MSG_WAREHOUSE_INVALID, nameof(CreateServiceCommand.WarehouseId));
            }
            target.WarehouseId = warehouseId;
        }
        else
            target.WarehouseId = null;

        // Ngày hiệu lực chỉ ở dịch vụ Discount; để trống cả hai = luôn có hiệu lực; cả hai có giá trị thì ValidTo không nhỏ hơn ValidFrom (R-02-10-32).
        if (target.IsDiscountTrans)
        {
            if (input.ValidFrom is { } from && input.ValidTo is { } to && to < from)
                return Fail(MSG_VALID_RANGE, nameof(CreateServiceCommand.ValidTo));
            target.ValidFrom = input.ValidFrom;
            target.ValidTo = input.ValidTo;
        }
        else
        {
            target.ValidFrom = null;
            target.ValidTo = null;
        }

        // Ở loại Revenue IsCash lưu false (R-02-10-25) và RequirePaymentRef không đủ điều kiện ⇒ false bất kể giá trị gửi lên (R-02-10-28).
        target.IsCash = false;
        target.RequirePaymentRef = false;
        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm miền Giá / Thuế / Phí / IsNET (thiếu hoặc ngoài miền ⇒ lỗi dưới đúng ô) — MỘT nguồn cho Thêm và Đổi giá thuế phí (R-02-10-9/10/11).
    /// Tham số: bốn giá trị gửi lên. Trả về: lỗi (kèm khoá trường) hoặc null khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    private static APIResponse<T>? ValidatePricing<T>(decimal? price, decimal? taxRate, decimal? serviceCharge, bool? isNet)
    {
        if (price is null)
            return APIResponseWith<T>.WithMessage(false, "Giá không được để trống", nameof(ChangeServicePricingCommand.Price));
        if (!ServiceRules.IsValidPrice(price.Value))
            return APIResponseWith<T>.WithMessage(false, ServiceRules.MsgPriceRange, nameof(ChangeServicePricingCommand.Price));
        if (taxRate is null)
            return APIResponseWith<T>.WithMessage(false, "Thuế suất không được để trống", nameof(ChangeServicePricingCommand.TaxRate));
        if (!ServiceRules.IsValidTaxRate(taxRate.Value))
            return APIResponseWith<T>.WithMessage(false, ServiceRules.MsgTaxRate, nameof(ChangeServicePricingCommand.TaxRate));
        if (serviceCharge is null)
            return APIResponseWith<T>.WithMessage(false, "Phí dịch vụ không được để trống", nameof(ChangeServicePricingCommand.ServiceCharge));
        if (ServiceRules.ServiceChargeError(serviceCharge.Value) is { } chargeError)
            return APIResponseWith<T>.WithMessage(false, chargeError, nameof(ChangeServicePricingCommand.ServiceCharge));
        if (isNet is null)
            return APIResponseWith<T>.WithMessage(false, "Giá đã gồm thuế phí không được để trống", nameof(ChangeServicePricingCommand.IsNET));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: các khoá khi SỬA, chạy TRONG giao dịch ghi (đếm lại ngay trước khi ghi): khoá <c>IsCash</c> khi đã có tham chiếu (KEY_ATTRIBUTE_LOCKED — R-02-10-26) · khoá <c>BillType</c> 1 → 0 khi còn sản phẩm liên kết (BILL_TYPE_LOCKED — R-02-10-20) ·
    /// đổi <c>BillType</c> sang 1 hoặc bật <c>IsDiscountTrans</c> khi đang gán cấu hình (R-02-10-20/23) · tắt Status khi đang gán (BOUND_TO_CONFIG — R-02-10-36) · bật lại Status cần loại cha + kho xuất đang Sử dụng (R-02-10-6/31).
    /// Tham số: <paramref name="before"/> — giá trị cũ; <paramref name="after"/> — bản ghi sau chuẩn hoá; <paramref name="type"/> — loại cha; <paramref name="ct"/> — token huỷ. Trả về: lỗi hoặc null. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<APIResponse<ServiceDTO>?> CheckEditGuardsAsync(Service before, Service after, ServiceType type, CancellationToken ct)
    {
        var id = after.Id;
        var boundCode = (await _bindingRepository.GetByServiceIdsAsync([id], ct)).FirstOrDefault()?.BindingCode;

        // [Guard] IsCash là thuộc tính KHOÁ: DC-12 đếm tham chiếu > 0 thì KHÔNG đổi được (R-02-10-26).
        if (before.IsCash != after.IsCash)
        {
            var counts = await CountAllReferencesAsync([id], ct);
            if (counts.Total(id) > 0)
                return Fail(KeyLockedMessage(counts.Total(id)), nameof(EditServiceCommand.IsCash));
        }

        // [Guard] BillType 1 → 0 khi còn sản phẩm liên kết ⇒ BILL_TYPE_LOCKED (R-02-10-20); quy tắc riêng, không phải kết quả hàm đếm DC-12.
        if (before.BillType == EBillType.BillItems && after.BillType == EBillType.Default)
        {
            var products = (await _productsServiceRepository.CountByServiceAsync([id], ct)).GetValueOrDefault(id);
            if (products > 0)
                return Fail(BillTypeLockedMessage(products), nameof(EditServiceCommand.BillType));
        }

        // [Guard] Đổi BillType sang 1 khi đang gán cấu hình bị chặn (R-02-10-20).
        if (before.BillType == EBillType.Default && after.BillType == EBillType.BillItems && boundCode != null)
            return Fail(BoundMessage(boundCode), nameof(EditServiceCommand.BillType));

        // [Guard] Bật IsDiscountTrans khi đang gán cấu hình ⇒ DISCOUNT_CONFLICT (R-02-10-23b).
        if (!before.IsDiscountTrans && after.IsDiscountTrans && boundCode != null)
            return Fail(BoundDiscountMessage(boundCode), nameof(EditServiceCommand.IsDiscountTrans));

        // [Guard] Ngừng sử dụng khi đang gán cấu hình ⇒ BOUND_TO_CONFIG (R-02-10-36).
        if (before.Status && !after.Status && boundCode != null)
            return Fail(BoundMessage(boundCode), nameof(EditServiceCommand.Status));

        // [Guard] Bật lại: loại cha và kho xuất phải đang Sử dụng — đọc lại TRONG giao dịch ghi (R-02-10-6/31).
        if (!before.Status && after.Status)
        {
            var current = await _serviceTypeRepository.GetByIdAsync(after.ServiceTypeId, cancellationToken: ct);
            if (current is { Status: false })
                return Fail(ParentInactiveOnReenableMessage(current.Code), nameof(EditServiceCommand.Status));
            if (after.WarehouseId is { } warehouseId)
            {
                var warehouse = await _warehouseRepository.GetByIdAsync(warehouseId, cancellationToken: ct);
                if (warehouse is { IsActive: false })
                    return Fail(MSG_WAREHOUSE_INACTIVE_REENABLE, nameof(EditServiceCommand.WarehouseId));
            }
        }
        return null;
    }

    /// <summary>Hàm làm gì: gom giá trị gửi lên của lệnh THÊM về <see cref="ServiceInput"/>. Trả về: đối tượng đầu vào. Tác dụng phụ: không.</summary>
    private static ServiceInput FromCreate(CreateServiceCommand model) => new()
    {
        UnitId = model.UnitId,
        Price = model.Price,
        TaxRate = model.TaxRate,
        ServiceCharge = model.ServiceCharge,
        IsNET = model.IsNET,
        BillType = model.BillType,
        IsAllowEditPrice = model.IsAllowEditPrice,
        IsDiscountTrans = model.IsDiscountTrans,
        IsCash = model.IsCash,
        RequirePaymentRef = model.RequirePaymentRef,
        WarehouseId = model.WarehouseId,
        ValidFrom = model.ValidFrom,
        ValidTo = model.ValidTo,
    };

    /// <summary>Hàm làm gì: gom giá trị gửi lên của lệnh SỬA về <see cref="ServiceInput"/>; Giá / Thuế / Phí / IsNET lấy từ giá trị ĐANG LƯU (lệnh sửa không mang — R-02-10-15). Trả về: đối tượng đầu vào. Tác dụng phụ: không.</summary>
    private static ServiceInput FromEdit(EditServiceCommand model, Service before) => new()
    {
        UnitId = model.UnitId,
        Price = before.Price,
        TaxRate = before.TaxRate,
        ServiceCharge = before.ServiceCharge,
        IsNET = before.IsNET,
        BillType = model.BillType!.Value,   // đã được Edit kiểm khác null trước khi gọi
        IsAllowEditPrice = model.IsAllowEditPrice!.Value,
        IsDiscountTrans = model.IsDiscountTrans!.Value,
        IsCash = model.IsCash,
        RequirePaymentRef = model.RequirePaymentRef,
        WarehouseId = model.WarehouseId,
        ValidFrom = model.ValidFrom,
        ValidTo = model.ValidTo,
    };

    /// <summary>Hàm làm gì: sao chép mọi cột của dịch vụ (ảnh chụp giá trị cũ trước khi chuẩn hoá đè lên bản ghi đang theo dõi). Trả về: bản sao không theo dõi. Tác dụng phụ: không.</summary>
    private static Service CloneOf(Service source) => new()
    {
        Id = source.Id,
        HotelId = source.HotelId,
        ServiceTypeId = source.ServiceTypeId,
        Code = source.Code,
        Name = source.Name,
        UnitId = source.UnitId,
        Price = source.Price,
        TaxRate = source.TaxRate,
        ServiceCharge = source.ServiceCharge,
        IsNET = source.IsNET,
        BillType = source.BillType,
        IsAllowEditPrice = source.IsAllowEditPrice,
        IsDiscountTrans = source.IsDiscountTrans,
        IsCash = source.IsCash,
        RequirePaymentRef = source.RequirePaymentRef,
        WarehouseId = source.WarehouseId,
        ValidFrom = source.ValidFrom,
        ValidTo = source.ValidTo,
        Status = source.Status,
        CreatedDate = source.CreatedDate,
        CreatedUser = source.CreatedUser,
        UpdatedDate = source.UpdatedDate,
        UpdatedUser = source.UpdatedUser,
    };
}
