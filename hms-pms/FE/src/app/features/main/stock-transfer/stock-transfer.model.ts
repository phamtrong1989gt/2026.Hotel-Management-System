// stock-transfer.model.ts — kiểu dữ liệu và hằng của module Chuyển kho (api.yaml StockTransfer; F-12-07). DTO ≠ lệnh: lệnh chuyển kho KHÔNG có HotelId / ngày phiếu (máy chủ suy — A-83, R-12-07-12).

/** Cỡ trang mặc định của danh sách (R-12-07-26); máy chủ kẹp tối đa 100. */
export const STOCK_TRANSFER_PAGE_SIZE = 50;

/** Độ dài tối đa của ghi chú (R-12-07-13). */
export const STOCK_TRANSFER_NOTE_MAX = 500;

/** Số lượng chuyển lớn nhất (R-12-07-8). */
export const STOCK_TRANSFER_QUANTITY_MAX = 9999999.999;

/** Số chữ số thập phân của số lượng / tồn (R-12-07-8, -23). */
export const STOCK_TRANSFER_DECIMALS = 3;

/** Một mục của ô lọc nạp sẵn (GET /GetFilterOptions): sản phẩm (tên kèm đuôi tình trạng — R-12-07-25) hoặc người tạo phiếu. */
export interface StockTransferFilterOptionDTO {
  id: number;
  name: string;
}

/** Hai danh sách của ô lọc nạp sẵn (StockTransferFilterOptionsDTO). */
export interface StockTransferFilterOptionsDTO {
  products: StockTransferFilterOptionDTO[];
  creators: StockTransferFilterOptionDTO[];
}

/** Mã kết quả của lệnh chuyển kho (`data.resultCode`). */
export const STOCK_TRANSFER_RESULT = {
  Ok: 'OK',
  Duplicate: 'ERR-DUP',
  ErrState: 'ERR-STATE',
  ErrDay: 'ERR-DAY',
  ErrBusy: 'ERR-BUSY',
  ErrInput: 'ERR-INPUT',
  NoSystemDate: 'NO_SYSTEM_DATE',
} as const;

/** Loại dòng sổ kho (`EStockMovementType`) mà hộp xem phiếu hiện. */
export const STOCK_TRANSFER_MOVEMENT = { Import: 0, Export: 1 } as const;

/** Hành động của controller `StockTransfer` ở SSO (script sso-088): đủ ba, không Edit / Delete / Export (DEV CHỐT 2). */
export const STOCK_TRANSFER_ROLE_ACTIONS = ['Index', 'Detail', 'Create'] as const;

export interface MinUserRef {
  id: number;
  userName?: string;
  displayName?: string;
}

/** Một phiếu của danh sách (StockTransferDTO). */
export interface StockTransferDTO {
  id: number;
  date: string;
  productId: number;
  productCode: string;
  productName: string;
  fromWarehouseId: number;
  fromWarehouseName: string;
  fromWarehouseActive: boolean;
  toWarehouseId: number;
  toWarehouseName: string;
  toWarehouseActive: boolean;
  quantity: number;
  note?: string | null;
  createdDate: string;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
}

/** Một dòng sổ kho của phiếu (StockTransferMovementDTO). */
export interface StockTransferMovementDTO {
  id: number;
  type: number;
  warehouseId: number;
  warehouseName: string;
  warehouseActive: boolean;
  quantity: number;
  stockChange: number;
}

/** Dữ liệu hộp xem phiếu (StockTransferDetailDTO). */
export interface StockTransferDetailDTO extends StockTransferDTO {
  unitName: string;
}

/** Một sản phẩm của ô chọn. */
export interface StockTransferProductOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
  unitName: string;
}

/** Một kho của ô chọn. */
export interface StockTransferWarehouseDTO {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  isMain: boolean;
}

/** Ngày hệ thống + danh sách kho (GET GetFormContext). */
export interface StockTransferFormContextDTO {
  systemDate: string | null;
  warehouses: StockTransferWarehouseDTO[];
}

/** Tồn hai kho tại ngày hệ thống (GET GetStock). */
export interface StockTransferStockDTO {
  systemDate: string | null;
  unitName: string;
  fromStock: number | null;
  toStock: number | null;
}

/** Thân lệnh chuyển kho (CreateStockTransferCommand) — LUÔN đủ tám trường. */
export interface CreateStockTransferPayload {
  productId: number | null;
  fromWarehouseId: number | null;
  toWarehouseId: number | null;
  quantity: number | null;
  note: string | null;
  expectedDate: string | null;
  expectedStock: number | null;
  requestId: string;
}

/** Kết quả lệnh chuyển kho (StockTransferSaveResultDTO). */
export interface StockTransferSaveResultDTO {
  transfer?: StockTransferDTO | null;
  unitName?: string;
  isDuplicate?: boolean;
  resultCode?: string;
  currentSourceStock?: number | null;
  systemDate?: string | null;
}
