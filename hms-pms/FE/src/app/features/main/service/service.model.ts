// service.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/Service (api.yaml · model.yaml · screens.yaml · PRD §12 · prep-prompt.md «DEV CHỐT 2026-11-22»). Tên module = entity = Service ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: ServiceDTO (đọc, khớp ServiceDTO của BE — KHÔNG có HotelId: khách sạn suy từ vai trò, A-83) · ServiceCommand (khung dữ liệu của hộp Thêm / Sửa) · CreateServicePayload / EditServicePayload / ChangePricingPayload
// (thân GỬI đi, dựng bằng hàm thuần ở service-payload.util.ts — CreateServiceCommand / EditServiceCommand / ChangeServicePricingCommand) · ServiceReferenceCountDTO (CountReferences, M2 xoá / ngừng) · ServiceBatchReferenceCountDTO (CountReferencesBatch)
// · các mục ô chọn (SearchServiceTypes · SearchWarehouses · SearchTaxLevels · SearchChargeLevels) · ServiceCreateDefaultsDTO (GetCreateDefaults) · ServiceBatchRateRequest (thân BatchSetTaxRate / BatchSetServiceCharge).
// Tệp THUẦN (chỉ `import type`) — nạp được vào `node --test` (scripts/tests/service-payload.util.test.mjs). Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.
// Enum của BE (EServiceTypeNature · EServiceTypePaymentKind · EBillType, kiểu nền byte) đi ra JSON dạng SỐ; FE chỉ giữ số để so sánh luật phụ thuộc. `EBillType` KHÔNG có `[CategoryEnum]` ở BE ⇒ categoryData KHÔNG có `billTypes`
// (spec screens.yaml khai `key: billTypes`) — nhãn hai giá trị do FE dựng từ i18n (`service.billTypeOption.0|1`); xem DEVIATIONS D-FE-1 của lượt FE.

import type { BatchActionRequest } from '@core/models/batch-action.model';

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-10-40; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100; màn đọc hằng này ở accessor `defaultPageSize`. */
export const SERVICE_PAGE_SIZE = 50;

/** Giá trị số của EServiceTypeNature (R-02-10-7): Revenue «Doanh thu» = 0 · Payment «Thanh toán» = 1. */
export const SERVICE_NATURE = { Revenue: 0, Payment: 1 } as const;

/** Giá trị số của EServiceTypePaymentKind (R-02-10-24/25): Payment = 0 · Deposit «Đặt cọc» = 1 · Refund «Hoàn tiền» = 2 · Receivable «Ghi công nợ đối tác» = 3. */
export const SERVICE_PAYMENT_KIND = { Payment: 0, Deposit: 1, Refund: 2, Receivable: 3 } as const;

/** Giá trị số của EBillType (R-02-10-19): Default = một dòng theo dịch vụ · BillItems = theo từng sản phẩm gắn dịch vụ. */
export const SERVICE_BILL_TYPE = { Default: 0, BillItems: 1 } as const;

/** Địa chỉ TƯƠNG ĐỐI của ô LỌC «Loại dịch vụ» ở tiêu đề cột (g-cell-find ghép `serverAPI`): mọi loại của khách sạn, kể cả đã ngừng (api.yaml SearchServiceTypes, `ActiveOnly` mặc định false). */
export const SERVICE_TYPE_FILTER_API = 'api/main/Service/SearchServiceTypes';

/** Tham số lọc «Đơn vị» (chọn nhiều) mà BE nhận: `UnitIds` (ServiceSearchPagedCommand.UnitIds) — KHÁC khoá cột `unitId` nên phải khai `find.param` (nếu không FE gửi `unitId` và BE bỏ qua lặng lẽ). */
export const SERVICE_UNIT_FILTER_PARAM = 'unitIds';

/** Khoá cột phẳng (hiện số theo định dạng Việt Nam) → khoá BE cho sắp (model.yaml search.sortableFields): bấm sắp «Thuế» / «Phí» phải gửi `taxRate` / `serviceCharge`, KHÔNG gửi `taxRateText` (BE rơi im về thứ tự mặc định). */
export const SERVICE_SORT_KEY: Readonly<Record<string, string>> = { taxRateText: 'taxRate', serviceChargeText: 'serviceCharge' };

/** Độ dài tối đa của Mã (R-02-10-2; model.yaml Code.maxLength) và của Tên (model.yaml Name.maxLength). */
export const SERVICE_CODE_MAX_LENGTH = 50;
export const SERVICE_NAME_MAX_LENGTH = 200;

/** Trần của Giá niêm yết: số nguyên đồng 0…9.999.999.999.999 (R-02-10-9; model.yaml Price.range; `PRICE_RANGE`). */
export const SERVICE_PRICE_MIN = 0;
export const SERVICE_PRICE_MAX = 9999999999999;

/** Miền của Thuế suất / Phí dịch vụ: 0…100, tối đa 2 chữ số thập phân (R-02-10-10/11; CK_Service_TaxRate; `TAX_RATE_INVALID` / `SERVICE_CHARGE_RANGE`). */
export const SERVICE_RATE_MIN = 0;
export const SERVICE_RATE_MAX = 100;
export const SERVICE_RATE_MAX_DECIMALS = 2;

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả; ServiceDTO) ───────────────────────────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`); `validFrom` / `validTo` là chuỗi `yyyy-MM-dd` (BE DateOnly). Enum khai `number` (JSON số).
// Bốn trường `warnLabel` / `billTypeText` / `taxRateText` / `serviceChargeText` là chuỗi PHẲNG do màn gắn sau mỗi lần tải lưới (afterLoadData) cho ô nhãn cạnh Tên, cột Cách ghi bill và hai cột Thuế / Phí (số theo định dạng Việt Nam «10,5») — BE KHÔNG trả.
export class ServiceDTO {
  id: number;
  serviceTypeId: number;
  serviceTypeName: string;
  nature?: number | null;
  paymentKind?: number | null;
  requireRoom: boolean;
  code: string;
  name: string;
  unitId?: number | null;
  unitName: string;
  price: number;
  taxRate: number;
  serviceCharge: number;
  isNET: boolean;
  billType: number;
  isAllowEditPrice: boolean;
  isDiscountTrans: boolean;
  isCash: boolean;
  requirePaymentRef: boolean;
  warehouseId?: number | null;
  warehouseName: string;
  validFrom?: string | null;
  validTo?: string | null;
  status: boolean;
  isNotYetValid: boolean;
  isExpired: boolean;
  noProduct: boolean;
  productCount: number;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
  warnLabel?: string;
  billTypeText?: string;
  taxRateText?: string;
  serviceChargeText?: string;
}

// ─── Command (khung dữ liệu của hộp — sao chép DTO vào form; thân GỬI đi do service-payload.util dựng) ──────────
// Bool bắt buộc CHỌN (isCash) khai `boolean | null` và KHÔNG có giá trị đầu (bẫy falsy — recipe fe-patterns §B25 mục 6).
export class ServiceCommand {
  id?: number;
  serviceTypeId?: number | null;
  serviceTypeName?: string | null;
  code?: string;
  name?: string;
  unitId?: number | null;
  price?: number | null;
  taxRate?: number | null;
  serviceCharge?: number | null;
  isNET?: boolean | null;
  billType: number = SERVICE_BILL_TYPE.Default;
  isAllowEditPrice: boolean = false;
  isDiscountTrans: boolean = false;
  isCash?: boolean | null;
  requirePaymentRef?: boolean | null;
  warehouseId?: number | null;
  validFrom?: string | Date | null;
  validTo?: string | Date | null;
  status: boolean = true;

  /** Dựng lệnh từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới, Trạng thái bật sẵn). */
  constructor(dto?: ServiceDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Giá trị thô của form hộp Thêm / Sửa (`form.getRawValue()` — kể cả các ô đang khoá). Mọi ô có thể trống (`null`) cho tới khi người dùng chọn. */
export interface ServiceFormValue {
  id?: number | null;
  serviceTypeId?: number | string | null;
  code?: string | null;
  name?: string | null;
  unitId?: number | string | null;
  price?: number | string | null;
  taxRate?: number | string | null;
  serviceCharge?: number | string | null;
  isNET?: boolean | null;
  billType?: number | string | null;
  isAllowEditPrice?: boolean | null;
  isDiscountTrans?: boolean | null;
  isCash?: boolean | null;
  requirePaymentRef?: boolean | null;
  warehouseId?: number | string | null;
  validFrom?: Date | string | null;
  validTo?: Date | string | null;
  status?: boolean | null;
}

/** Thân GỬI của Thêm (CreateServiceCommand): MỌI khoá luôn có mặt (null tường minh — `JSON.stringify` bỏ khoá `undefined`); KHÔNG `hotelId` (máy chủ suy từ vai trò, A-83). */
export interface CreateServicePayload {
  serviceTypeId: number | null;
  code: string;
  name: string;
  unitId: number | null;
  price: number | null;
  taxRate: number | null;
  serviceCharge: number | null;
  isNET: boolean | null;
  billType: number;
  isAllowEditPrice: boolean;
  isDiscountTrans: boolean;
  isCash: boolean | null;
  requirePaymentRef: boolean | null;
  warehouseId: number | null;
  validFrom: string | null;
  validTo: string | null;
  status: boolean;
}

/** Thân GỬI của Sửa (EditServiceCommand): KHÔNG `serviceTypeId` (bất biến, R-02-10-5) và KHÔNG `price` / `taxRate` / `serviceCharge` / `isNET` (đổi qua ChangePricing, R-02-10-15); `isCash` / `requirePaymentRef` null ⇒ máy chủ giữ giá trị đang lưu. */
export interface EditServicePayload {
  id: number;
  code: string;
  name: string;
  unitId: number | null;
  billType: number;
  isAllowEditPrice: boolean;
  isDiscountTrans: boolean;
  isCash: boolean | null;
  requirePaymentRef: boolean | null;
  warehouseId: number | null;
  validFrom: string | null;
  validTo: string | null;
  status: boolean;
}

/** Thân GỬI của ChangePricing (ChangeServicePricingCommand): cả bốn ô bắt buộc (null ⇒ máy chủ từ chối, không mặc định). */
export interface ChangePricingPayload {
  id: number;
  price: number | null;
  taxRate: number | null;
  serviceCharge: number | null;
  isNET: boolean | null;
  /** Mốc khoá lạc quan của bản ghi lúc mở hộp (A-142) — gắn bằng `withEditStamp` lúc gửi, nguyên chuỗi máy chủ trả. */
  expectedUpdatedDate?: string | null;
}

/**
 * Thân của BatchSetTaxRate / BatchSetServiceCharge (ServiceBatchRateRequest của BE): BatchActionRequest của lõi + `value` — MỘT giá trị 0–100 (≤ 2 chữ số thập phân) áp cho mọi dòng chọn.
 * Khung chưa có hàng loạt «nhập một giá trị» ⇒ lớp dẫn xuất này (GAP G1 của spec).
 */
export interface ServiceBatchRateRequest extends BatchActionRequest<unknown> {
  value: number;
}

/**
 * Một dòng kết quả CountReferences: số bản ghi của MỘT bảng đang trỏ tới dịch vụ — `count` mọi trạng thái (cộng các bảng ra N của «Không thể xóa vì đã có N bản ghi khác sử dụng»; bảng `Transaction` · `PartnerReceipt`
 * · `HotelServiceBinding`), `activeCount` chỉ phần CHẶN ngừng sử dụng (dòng gán cấu hình — R-02-10-36; > 0 ⇒ máy chủ chặn BOUND_TO_CONFIG dù đã xác nhận). `bindingCode` khi là dòng gán. BE chỉ trả bảng có `count` > 0.
 */
export interface ServiceReferenceCountDTO {
  tableName: string;
  count: number;
  activeCount: number;
  bindingCode?: string | null;
}

/** Một dòng kết quả CountReferencesBatch: số tham chiếu của MỘT dịch vụ đang Sử dụng (BE chỉ trả dòng có `count` > 0); `activeCount` > 0 ⇒ dòng đó sẽ bị BatchDeactivate chặn BOUND_TO_CONFIG dù xác nhận. */
export interface ServiceBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  activeCount: number;
  bindingCode?: string | null;
}

/** Một mục loại dịch vụ của ô chọn / ô lọc (ServiceTypeOptionDTO): `displayName` = «Mã - Tên»; `nature` / `paymentKind` / `requireRoom` nuôi bố cục hộp Thêm (R-02-10-7). */
export interface ServiceTypeOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
  nature: number;
  paymentKind?: number | null;
  requireRoom: boolean;
  status: boolean;
}

/** Một mục kho xuất của ô chọn (ServiceWarehouseOptionDTO): `displayName` = «Mã - Tên». */
export interface ServiceWarehouseOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
}

/** Một mức thuế / phí của khách sạn (ServiceRateLevelDTO): CHỈ giá trị `percentage` được dùng (KHÔNG lưu Id — prep-prompt mục 5). */
export interface ServiceRateLevelDTO {
  percentage: number;
  displayName: string;
}

/** Mức mặc định của khách sạn để điền sẵn lúc THÊM dịch vụ Revenue (ServiceCreateDefaultsDTO; null khi cột trống ⇒ ô để trống — R-02-10-12). */
export interface ServiceCreateDefaultsDTO {
  defaultTaxRate: number | null;
  defaultServiceCharge: number | null;
}
