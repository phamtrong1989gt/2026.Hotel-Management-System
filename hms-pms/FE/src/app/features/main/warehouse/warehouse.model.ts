// warehouse.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/Warehouse (api.yaml · model.yaml · screens.yaml). Tên module = entity = Warehouse ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: WarehouseDTO (đọc, khớp WarehouseDTO của BE — KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò, A-83; KHÔNG có cờ Kho chính: nhận biết bằng Mã `KHO_CHINH`, decisions.md #5 / #18) · WarehouseRow (dòng lưới = DTO + nhãn
// «Kho mặc định» do FE gắn) · WarehouseCommand (ghi — Create / Edit dùng chung một khung form; Create = CreateWarehouseCommand, Edit thêm `id`) · WarehouseReferenceCountDTO (kết quả CountReferences, M3 / M4 / câu chặn kho xuất của dịch vụ)
// · WarehouseBatchReferenceCountDTO (kết quả CountReferencesBatch, M6).
// Cột trạng thái tên `isActive` (KHÔNG `status` — R-02-16-10, decisions.md #3). Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-16-19; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const WAREHOUSE_PAGE_SIZE = 50;

/** Tên sáu bảng tham chiếu mà CountReferences có thể trả (DC-12, R-02-16-12): nhãn từng bảng ở khoá i18n `warehouse.refTable.<tên>`. */
export const WAREHOUSE_REFERENCE_TABLES = ['Service', 'TransactionItem', 'StockMovement', 'StockCount', 'StockTransfer', 'StockReceipt'] as const;

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class WarehouseDTO {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Dòng của lưới M1: DTO + `mainLabel` — chữ «Kho mặc định» do FE gắn cho dòng Kho chính sau mỗi lần tải (`withMainLabel`); lõi vẽ thành pill sau Mã (`suffixText`). KHÔNG do BE trả, KHÔNG gửi lên BE. */
export interface WarehouseRow extends WarehouseDTO {
  mainLabel?: string;
}

// ─── Command (ghi — trường của form Thêm / Sửa; CreateWarehouseCommand + EditWarehouseCommand cùng tập, Edit thêm `id`) ──
export class WarehouseCommand {
  id?: number;
  code?: string;
  name?: string;
  isActive: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới; Trạng thái bật sẵn do giá trị đầu của form). */
  constructor(dto?: WarehouseDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/**
 * Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (`Service` · `TransactionItem` · `StockMovement` · `StockCount` · `StockTransfer` · `StockReceipt`) đang trỏ tới kho — `count` mọi trạng thái (cộng các bảng ra N của «Không thể xoá vì đã có N bản ghi
 * khác sử dụng»). Chỉ dòng `Service` mang `activeCount` (số dịch vụ ĐANG Sử dụng dùng kho làm kho xuất — > 0 ⇒ Ngừng sử dụng bị máy chủ chặn USED_BY_ACTIVE_SERVICE, R-02-16-11b) và `activeCodes` (≤ 10 mã dịch vụ đó, theo Mã tăng dần);
 * bảng khác `activeCount` 0 và `activeCodes` rỗng. BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (decisions.md #17).
 */
export interface WarehouseReferenceCountDTO {
  tableName: string;
  count: number;
  activeCount: number;
  activeCodes: string[];
}

/**
 * Một dòng kết quả CountReferencesBatch (M6): số bản ghi tham chiếu MỘT kho đang Sử dụng. BE chỉ trả dòng có `count` > 0 HOẶC là Kho chính (`isMain`) HOẶC có dịch vụ đang dùng làm kho xuất (`activeCount` > 0). Dòng `isMain` hoặc `activeCount` > 0
 * sẽ bị BatchDeactivate chặn dù đã xác nhận (MAIN_WAREHOUSE_NO_DEACTIVATE / USED_BY_ACTIVE_SERVICE) — M6 vẫn tính dòng đó vào tổng và ghi «sẽ bị chặn (…)» ở chính dòng (decisions.md #10, điều phối chốt 2026-11-22).
 */
export interface WarehouseBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  activeCount: number;
  isMain: boolean;
}
