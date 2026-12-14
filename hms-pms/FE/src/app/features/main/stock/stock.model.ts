// stock.model.ts — kiểu dữ liệu và hằng của module Kho (#38 — api.yaml Stock; F-12-01, F-12-02, F-12-03, F-12-05). DTO ≠ lệnh: lệnh Nhập kho KHÔNG có HotelId / Type (máy chủ suy — A-83, R-12-05-20).
// Tên trường chép ĐÚNG các lớp BE `Application/DTO/Stock*.cs` và `Application/Command/*Stock*.cs` (camelCase của JSON).

/** Cỡ trang mặc định của mọi danh sách Kho (R-12-01-16, R-12-02-13, R-12-05-23, R-12-05-38); máy chủ kẹp tối đa 100. */
export const STOCK_PAGE_SIZE = 50;

/** Độ dài tối đa của ghi chú (R-12-03-8; BE `[MaxLength(500)]` trên `ReceiveStockCommand.Note`). */
export const STOCK_NOTE_MAX = 500;

/** Số lượng nhập lớn nhất (R-12-03-5; BE `StockRules.MsgQuantityTooLarge`). */
export const STOCK_QUANTITY_MAX = 9999999.999;

/** Số chữ số thập phân của số lượng / tồn (R-12-01-5, R-12-03-5). */
export const STOCK_DECIMALS = 3;

/** Trang «Đã huỷ» của Folio (`Transaction.Page` = 100 — F-12-05 M2 cột Trang). */
export const STOCK_CANCELLED_PAGE = 100;


/** Hành động của controller `Stock` ở SSO (script sso-106; decisions #4): đủ ba, không Edit / Delete / Export. */
export const STOCK_ROLE_ACTIONS = ['Index', 'Detail', 'Receive'] as const;

/** Mã kết quả của lệnh Nhập kho (`data.resultCode`; BE `StockTransferRules.Code*`, `StockRules.CodeHotelMismatch`). */
export const STOCK_RESULT = {
  Ok: 'OK',
  Duplicate: 'ERR-DUP',
  ErrState: 'ERR-STATE',
  ErrDay: 'ERR-DAY',
  ErrBusy: 'ERR-BUSY',
  ErrInput: 'ERR-INPUT',
  NoSystemDate: 'NO_SYSTEM_DATE',
  HotelMismatch: 'HOTEL_MISMATCH',
} as const;

/** Tình trạng tồn (`EStockLevel`, decisions #8). */
export const STOCK_LEVEL = { Disabled: 0, Negative: 1, BelowMinimum: 2, AboveMaximum: 3, Normal: 4 } as const;

/** Loại dòng sổ kho (`EStockMovementType`). */
export const STOCK_MOVEMENT_TYPE = { Import: 0, Export: 1, Adjustment: 2 } as const;

/** Nghiệp vụ của một dòng sổ (`EStockOperation` — R-12-02-25; tính ra ở máy chủ). */
export const STOCK_OPERATION = { Receive: 0, Sale: 1, Return: 2, SaleCancelled: 3, ReturnCancelled: 4, TransferOut: 5, TransferIn: 6, Count: 7 } as const;

/** Nhóm Nghiệp vụ của hàng chip và ô lọc M2 (`EStockOperationGroup` — R-12-02-27; tham số `OperationGroup`). */
export const STOCK_OPERATION_GROUP = { Receive: 0, Sale: 1, Transfer: 2, Count: 3 } as const;

/** Nguồn dòng tự sinh (`EStockSourceKind` — R-12-05-22). */
export const STOCK_SOURCE_KIND = { Sale: 0, PartialReturn: 1, SaleCancelled: 2, ReturnCancelled: 3 } as const;

/** Mức khi Đóng ngày (`NightAuditIssueLevel` của MOD-11 — byte). Bốn kiểm của MOD-12 chỉ phát 2 / 3 (F-12-05 M3). */
export const STOCK_ISSUE_LEVEL = { Block: 0, HighWarning: 1, ReasonWarning: 2, Warning: 3 } as const;

/** Bốn mã kiểm toàn vẹn kho của Đóng ngày (BE `StockIntegrityCollector.CloseChecks`; R-12-05-38). */
export const STOCK_INTEGRITY_CHECKS = ['NA-21', 'NA-27', 'NA-28', 'NA-29'] as const;

/** Kiểm theo trạng thái HIỆN TẠI (không theo ngày): lọc một trong hai ⇒ khoá ô Ngày kiểm (UI-12-05-6). */
export const STOCK_CURRENT_STATE_CHECKS: readonly string[] = ['NA-27', 'NA-28'];

export interface MinUserRef {
  id: number;
  userName?: string;
  displayName?: string;
}

/** Một dòng M1 (StockInventoryDTO — R-12-01-3, 7, 13). */
export interface StockInventoryDTO {
  productId: number;
  productCode: string;
  productName: string;
  productActive: boolean;
  useWarehouse: boolean;
  unitName: string;
  warehouseId?: number | null;
  warehouseName?: string | null;
  warehouseActive?: boolean | null;
  stock: number;
  minimumInventory?: number | null;
  maximumInventory?: number | null;
  level: number;
  asOfDate?: string | null;
}

/** Một dòng sổ M2 (StockMovementDTO — R-12-02-5…17). */
export interface StockMovementDTO {
  id: number;
  date: string;
  productId: number;
  productCode: string;
  productName: string;
  warehouseId: number;
  warehouseName: string;
  warehouseActive: boolean;
  type: number;
  quantity: number;
  stockChange: number;
  isAuto: boolean;
  referenceTransactionItemId?: number | null;
  transferId?: number | null;
  operation?: number | null;
  transactionId?: number | null;
  stockCountId?: number | null;
  note?: string | null;
  createdDate: string;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
}

/** Hộp M3 (StockMovementDetailDTO): mọi trường dòng sổ + đơn vị tính. */
export interface StockMovementDetailDTO extends StockMovementDTO {
  unitName: string;
}

/** Một mục ô chọn sản phẩm (StockProductOptionDTO). */
export interface StockProductOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
  unitName: string;
}

/** Một kho của ô chọn / lọc (StockWarehouseOptionDTO). */
export interface StockWarehouseOptionDTO {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  isMain: boolean;
}

/** Ngày hệ thống + danh sách kho (StockFormContextDTO — GET GetFormContext). `systemDate` đã đổi về `yyyy-MM-dd`. */
export interface StockFormContextDTO {
  systemDate: string | null;
  warehouses: StockWarehouseOptionDTO[];
}

/** Dải tồn của hộp Nhập kho (StockReceiveStockDTO — GET GetStock). */
export interface StockReceiveStockDTO {
  systemDate: string | null;
  unitName: string;
  stock: number | null;
  hasAnyMovement: boolean;
}

/** Thân lệnh Nhập kho (ReceiveStockCommand) — LUÔN đủ bảy trường (lessons #13); trống = null tường minh. */
export interface ReceiveStockPayload {
  productId: number | null;
  warehouseId: number | null;
  quantity: number | null;
  date: string | null;
  note: string | null;
  expectedDate: string | null;
  requestId: string;
}

/** Kết quả lệnh Nhập kho (StockReceiveResultDTO). */
export interface StockReceiveResultDTO {
  movement?: StockMovementDTO | null;
  unitName?: string;
  isDuplicate?: boolean;
  resultCode?: string;
  systemDate?: string | null;
  stockAfter?: number | null;
}

/** Một dòng tự sinh M5 / M6 (StockReconciliationDTO — R-12-05-21, 22). */
export interface StockReconciliationDTO {
  id: number;
  date: string;
  productId: number;
  productCode: string;
  productName: string;
  warehouseId: number;
  warehouseName: string;
  warehouseActive: boolean;
  type: number;
  quantity: number;
  sourceKind?: number | null;
  note?: string | null;
  referenceTransactionItemId?: number | null;
  transactionId?: number | null;
  transactionDate?: string | null;
  serviceName?: string | null;
  itemQuantity?: number | null;
  page?: number | null;
  createdDate: string;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
}

/** Một vướng M7 / M8 (StockIntegrityIssueDTO — R-12-05-39). */
export interface StockIntegrityIssueDTO {
  checkCode: string;
  issueCode: string;
  level: number;
  message: string;
  date?: string | null;
  productId?: number | null;
  productName?: string | null;
  objectId?: number | null;
  userId?: number | null;
  userObject?: MinUserRef | null;
  actedAt?: string | null;
  fixLink?: string | null;
}
