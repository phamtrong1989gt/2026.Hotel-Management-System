// service-type.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/ServiceType (api.yaml · model.yaml · screens.yaml · PRD §12). Tên module = entity = ServiceType ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: ServiceTypeDTO (đọc, khớp ServiceTypeDTO của BE — KHÔNG có HotelId: khách sạn suy từ vai trò, A-83) · ServiceTypeCommand (khung dữ liệu của hộp Thêm / Sửa) · ServiceTypePayload (thân GỬI đi,
// dựng bằng hàm thuần ở service-type-payload.util.ts — CreateServiceTypeCommand / EditServiceTypeCommand) · ServiceTypeReferenceCountDTO (CountReferences, M2 / M3 / M4) · ServiceTypeBatchReferenceCountDTO (CountReferencesBatch, M6).
// Hai enum của BE (EServiceTypeNature · EServiceTypePaymentKind, kiểu nền byte) đi qua categoryData (khoá `serviceTypeNatures` · `serviceTypePaymentKinds`) — FE chỉ giữ SỐ nguyên của giá trị để so sánh luật phụ thuộc.
// Tệp THUẦN (không import Angular) — nạp được vào `node --test` (scripts/tests/service-type-payload.util.test.mjs). Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-09-22; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const SERVICE_TYPE_PAGE_SIZE = 50;

/** Icon của nhãn Bản chất trong lưới (UL25: mọi trạng thái hiện ICON + CHỮ); khoá = giá trị `EServiceTypeNature` (0 Doanh thu · 1 Thanh toán). */
export const SERVICE_TYPE_NATURE_ICONS: { [value: string]: string } = { 0: 'receipt_long', 1: 'payments' };

/** Icon của nhãn Loại thanh toán trong lưới; khoá = giá trị `EServiceTypePaymentKind` (0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Ghi công nợ đối tác). */
export const SERVICE_TYPE_PAYMENT_KIND_ICONS: { [value: string]: string } = { 0: 'payments', 1: 'savings', 2: 'undo', 3: 'account_balance' };

/** Giá trị số của EServiceTypeNature (model.yaml enums): Revenue «Doanh thu» = 0 · Payment «Thanh toán» = 1 (R-02-09-8). */
export const SERVICE_TYPE_NATURE = { Revenue: 0, Payment: 1 } as const;

/** Giá trị số của EServiceTypePaymentKind (model.yaml enums): Payment «Thanh toán» = 0 · Deposit «Đặt cọc» = 1 · Refund «Hoàn tiền» = 2 · Receivable «Ghi công nợ đối tác» = 3 (R-02-09-10; chỉ thêm giá trị ở CUỐI — R-02-09-11). */
export const SERVICE_TYPE_PAYMENT_KIND = { Payment: 0, Deposit: 1, Refund: 2, Receivable: 3 } as const;

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả; KHÔNG có HotelId) ────────────────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`). Enum khai `number` (JSON số — khớp id của categoryData).
export class ServiceTypeDTO {
  id: number;
  code: string;
  name: string;
  nature: number;
  requireRoom: boolean;
  paymentKind?: number | null;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (khung dữ liệu của hộp — sao chép DTO vào form; thân GỬI đi do service-type-payload.util dựng) ──
export class ServiceTypeCommand {
  id?: number;
  /** Chỉ lệnh SỬA: mốc khoá lạc quan (`updatedDate ?? createdDate` NGUYÊN CHUỖI của bản ghi đang sửa — A-140 C2; dựng bằng `withEditStamp` của features/shared/catalog-edit-stamp.util). */
  expectedUpdatedDate?: string | null;
  code?: string;
  name?: string;
  nature?: number | null;
  requireRoom?: boolean | null;
  paymentKind?: number | null;
  status: boolean;

  /** Dựng lệnh từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: ServiceTypeDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Giá trị thô của form hộp Thêm / Sửa (`form.getRawValue()` — kể cả ba ô đang khoá). Mọi ô có thể trống (`null`) cho tới khi người dùng chọn. */
export interface ServiceTypeFormValue {
  id?: number | null;
  code?: string | null;
  name?: string | null;
  nature?: number | string | null;
  requireRoom?: boolean | null;
  paymentKind?: number | string | null;
  status?: boolean | null;
}

/**
 * Thân GỬI lên máy chủ — hợp của CreateServiceTypeCommand (không `id`) và EditServiceTypeCommand (có `id`), api.yaml: tập trường suy từ model.yaml (HotelId KHÔNG có — A-83).
 * `paymentKind` LUÔN có mặt (null tường minh khi Bản chất = Doanh thu — R-02-09-10: PHẢI trống) và `requireRoom` là `boolean | null` (KHÔNG mặc định `false` — R-02-09-9).
 */
export interface ServiceTypePayload {
  id?: number;
  code: string;
  name: string;
  nature: number | null;
  requireRoom: boolean | null;
  paymentKind: number | null;
  status: boolean;
}

/** Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (hiện chỉ `Service`) đang trỏ tới loại dịch vụ, kèm `activeCount` = số dòng ĐANG Sử dụng (luật chặn Ngừng sử dụng, R-02-09-16). BE chỉ trả bảng có `count` > 0. */
export interface ServiceTypeReferenceCountDTO {
  tableName: string;
  count: number;
  activeCount: number;
}

/** Một dòng kết quả CountReferencesBatch (M6): số dịch vụ đang trỏ tới MỘT loại ĐANG Sử dụng. BE chỉ trả dòng có `count` > 0; `activeCount` > 0 ⇒ dòng đó sẽ bị máy chủ chặn (HAS_ACTIVE_CHILD). */
export interface ServiceTypeBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  activeCount: number;
}

/** Một mục của ô chọn «Gắn phòng» (danh sách tĩnh `serviceTypeRequireRooms`, spec G3): `id` là bool THẬT (Có = true · Không = false), `name` là nhãn đã dịch. */
export interface RequireRoomOption {
  id: boolean;
  name: string;
}
