// stock-receipt.model.ts — kiểu dữ liệu và hằng của module Phiếu nhập kho (api.yaml StockReceipt; F-12-03). DTO ≠ lệnh: lệnh KHÔNG có HotelId / ngày phiếu (máy chủ suy — A-83); `expectedDate` là ngày hệ thống hộp đã đọc.

/** Cỡ trang mặc định của danh sách; máy chủ kẹp tối đa 100. */
export const STOCK_RECEIPT_PAGE_SIZE = 50;

/** Độ dài tối đa của ghi chú, lý do huỷ (R-12-03) và nhà cung cấp. */
export const STOCK_RECEIPT_NOTE_MAX = 500;
export const STOCK_RECEIPT_REASON_MAX = 500;
export const STOCK_RECEIPT_SUPPLIER_MAX = 200;

/** Số dòng tối đa của một phiếu. */
export const STOCK_RECEIPT_LINES_MAX = 200;

/** Số lượng nhập lớn nhất của một dòng. */
export const STOCK_RECEIPT_QUANTITY_MAX = 9999999.999;

/** Số chữ số thập phân của số lượng / tồn. */
export const STOCK_RECEIPT_DECIMALS = 3;

/** Số gợi ý tối đa hiện ở ô tìm sản phẩm (danh sách đã lọc cục bộ). */
export const STOCK_RECEIPT_SUGGEST_MAX = 50;

/** Trạng thái phiếu (`EStockReceiptStatus`). */
export const STOCK_RECEIPT_STATUS = { Posted: 1, Cancelled: 2 } as const;

/** Mã kết quả của lệnh nhập / huỷ (`data.resultCode`). */
export const STOCK_RECEIPT_RESULT = {
  Ok: 'OK',
  Duplicate: 'ERR-DUP',
  ErrState: 'ERR-STATE',
  ErrDay: 'ERR-DAY',
  ErrBusy: 'ERR-BUSY',
  ErrInput: 'ERR-INPUT',
  NoSystemDate: 'NO_SYSTEM_DATE',
} as const;

/** Hành động của controller `StockReceipt` ở SSO: Index · Detail · Create · Cancel (không Edit / Delete / Export). */
export const STOCK_RECEIPT_ROLE_ACTIONS = ['Index', 'Detail', 'Create', 'Cancel'] as const;

export interface MinUserRef {
  id: number;
  userName?: string;
  displayName?: string;
}

/** Một phiếu của danh sách (StockReceiptDTO). `productNames` = tên tối đa 2 sản phẩm đầu; «A, B +N» ghép bằng `lineCount`. */
export interface StockReceiptDTO {
  id: number;
  date: string;
  warehouseId: number;
  warehouseName: string;
  warehouseActive: boolean;
  supplierName?: string | null;
  note?: string | null;
  status: number;
  lineCount: number;
  productNames: string[];
  createdDate: string;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  cancelledDate?: string | null;
  cancelledUser?: number | null;
  cancelledUserObject?: MinUserRef | null;
  cancelReason?: string | null;
}

/** Một dòng của phiếu đang xem (`currentStock` = tồn HIỆN TẠI của (kho của phiếu, sản phẩm) — để báo trước sản phẩm âm kho khi huỷ). */
export interface StockReceiptLineDTO {
  productId: number;
  productCode: string;
  productName: string;
  unitName: string;
  quantity: number;
  currentStock: number;
}

/** Một phiếu kèm các dòng (StockReceiptDetailDTO). */
export interface StockReceiptDetailDTO extends StockReceiptDTO {
  lines: StockReceiptLineDTO[];
  systemDate?: string | null;
}

/** Số đếm cho ba chip (StockReceiptCountDTO). */
export interface StockReceiptCountDTO {
  all: number;
  posted: number;
  cancelled: number;
}

/** Một hàng đếm theo trạng thái mà hàng chip của lõi đọc (`status` null = tất cả). */
export interface StockReceiptCountRow {
  status: number | null;
  count: number;
}

/** Một mục của ô lọc nạp sẵn: kho (kèm `active`), sản phẩm (kèm mã) hoặc người lập / huỷ phiếu. */
export interface StockReceiptFilterOptionDTO {
  id: number;
  name: string;
  code?: string;
  active?: boolean;
}

/** Ba danh sách của ô lọc nạp sẵn (StockReceiptFilterOptionsDTO). */
export interface StockReceiptFilterOptionsDTO {
  warehouses: StockReceiptFilterOptionDTO[];
  products: StockReceiptFilterOptionDTO[];
  users: StockReceiptFilterOptionDTO[];
}

/** Tồn của một sản phẩm ở một kho (ngày hệ thống). */
export interface StockReceiptStockDTO {
  warehouseId: number;
  quantity: number;
}

/** Kho của ô chọn ở hộp lập phiếu (chỉ kho đang Sử dụng). */
export interface StockReceiptWarehouseDTO {
  id: number;
  code: string;
  name: string;
  isMain: boolean;
}

/** Sản phẩm gợi ý của hộp lập phiếu (chỉ sản phẩm theo dõi kho và đang sử dụng) kèm tồn từng kho. */
export interface StockReceiptProductDTO {
  id: number;
  code: string;
  name: string;
  unitName: string;
  stocks?: StockReceiptStockDTO[] | null;
}

/** Ngữ cảnh một lần cho cả hộp lập phiếu (StockReceiptFormContextDTO). `systemDate` dạng `yyyy-MM-dd`, null khi khách sạn chưa có. */
export interface StockReceiptFormContextDTO {
  systemDate: string | null;
  warehouses: StockReceiptWarehouseDTO[];
  products: StockReceiptProductDTO[];
}

/** Một dòng của lệnh nhập. */
export interface CreateStockReceiptLine {
  productId: number;
  quantity: number;
}

/** Lệnh lập phiếu nhập (CreateStockReceiptCommand): KHÔNG có HotelId / ngày phiếu. */
export interface CreateStockReceiptPayload {
  requestId: string;
  expectedDate: string | null;
  warehouseId: number | null;
  supplierName: string | null;
  note: string | null;
  lines: CreateStockReceiptLine[];
}

/** Lệnh huỷ phiếu nhập (CancelStockReceiptCommand). */
export interface CancelStockReceiptPayload {
  requestId: string;
  id: number;
  reason: string;
}

/** Sản phẩm còn tồn âm sau lệnh. */
export interface StockReceiptNegativeDTO {
  productId: number;
  productName: string;
  stockAfter: number;
}

/** Kết quả lệnh nhập / huỷ (StockReceiptSaveResultDTO). */
export interface StockReceiptSaveResultDTO {
  receipt?: StockReceiptDTO | null;
  isDuplicate: boolean;
  resultCode: string;
  systemDate?: string | null;
  negativeProducts?: StockReceiptNegativeDTO[] | null;
}
