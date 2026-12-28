// product.model.ts — gen bởi fe-developer. ProductDTO khớp BE `Application/DTO/ProductDTO.cs`; thân lệnh khớp `CreateProductCommand` / `EditProductCommand` / `EditProductPricingCommand` (JSON camelCase).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có trường HotelId ở bất kỳ kiểu nào — khách sạn do máy chủ suy từ vai trò đang dùng.

/** Cỡ trang mặc định của màn (R-02-11-24; BE kẹp tối đa 100). */
export const PRODUCT_PAGE_SIZE = 50;

/** Tham số lọc cột «Đơn vị»: BE nhận `unitIds` (chọn nhiều) — KHÁC khoá cột `unitId`. */
export const PRODUCT_UNIT_FILTER_PARAM = 'unitIds';

/** Trần số dịch vụ máy chủ trả MỖI lượt tìm (BE `ProductService.MaxLookupItems`) và độ trễ gõ trước khi tìm dịch vụ. */
export const PRODUCT_SERVICE_LOOKUP_LIMIT = 50;
export const PRODUCT_SERVICE_SEARCH_DEBOUNCE_MS = 300;

/** Độ dài tối đa của Mã / Tên (R-02-11-2; model.yaml). */
export const PRODUCT_CODE_MAX_LENGTH = 50;
export const PRODUCT_NAME_MAX_LENGTH = 200;

/** Miền Giá bán / Giá nhập: số nguyên đồng (R-02-11-7; BE `ProductRules.MaxPrice`). */
export const PRODUCT_PRICE_MIN = 0;
export const PRODUCT_PRICE_MAX = 9999999999999;

/** Miền Tồn tối thiểu / tối đa: từ 0, tối đa 2 chữ số thập phân, trần theo `decimal(10,2)` (R-02-11-8; BE `ProductRules.MaxInventory`). */
export const PRODUCT_INVENTORY_MIN = 0;
export const PRODUCT_INVENTORY_MAX = 99999999.99;
export const PRODUCT_INVENTORY_MAX_DECIMALS = 2;

/** Người dùng rút gọn BE trả kèm để hiện tooltip người / giờ tạo, sửa. */
export interface MinUserRef {
  id: number;
  userName?: string;
  displayName?: string;
}

/** Một dịch vụ ở ô chọn / danh sách liên kết (`ProductServiceOptionDTO`). */
export interface ProductServiceOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
  billType: number | string;
  status: boolean;
}

/** Bản ghi đọc của một sản phẩm (`ProductDTO`). */
export interface ProductDTO {
  id: number;
  code: string;
  name: string;
  unitId: number;
  unitName: string;
  price: number;
  importPrice: number;
  minimumInventory?: number | null;
  maximumInventory?: number | null;
  useWarehouse: boolean;
  status: boolean;
  serviceIds: number[];
  services: ProductServiceOptionDTO[];
  serviceNames: string;
  hasNoService: boolean;
  /** Chỉ `true` ở phản hồi của EditPricing khi cờ theo dõi kho đổi Không → Có (R-02-11-18). */
  needsOpeningStock?: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Lệnh nền của hộp (lớp nền dựng từ DTO rồi đổ vào form); thân GỬI ĐI dựng bằng hàm thuần ở `product-payload.util`. */
export class ProductCommand {
  id?: number;
  code?: string;
  name?: string;
  unitId?: number | null;
  price?: number | null;
  importPrice?: number | null;
  minimumInventory?: number | null;
  maximumInventory?: number | null;
  useWarehouse?: boolean | null;
  serviceIds?: number[];
  status: boolean = true;

  /** Dựng lệnh từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới, Trạng thái bật sẵn). */
  constructor(dto?: ProductDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Giá trị thô của form (`form.getRawValue()` — kể cả ô đang khoá). Ô có thể trống (`null`) cho tới khi người dùng chọn. */
export interface ProductFormValue {
  id?: number | null;
  code?: string | null;
  name?: string | null;
  unitId?: number | string | null;
  price?: number | string | null;
  importPrice?: number | string | null;
  minimumInventory?: number | string | null;
  maximumInventory?: number | string | null;
  useWarehouse?: boolean | null;
  serviceIds?: ReadonlyArray<number | string | null> | null;
  status?: boolean | null;
}

/** Thân POST /Create — ĐỦ mọi trường của `CreateProductCommand`. */
export interface CreateProductPayload {
  code: string;
  name: string;
  unitId: number | null;
  price: number | null;
  importPrice: number | null;
  minimumInventory: number | null;
  maximumInventory: number | null;
  useWarehouse: boolean | null;
  serviceIds: number[];
  status: boolean | null;
}

/** Thân PUT /Edit — ĐỦ mọi trường của `EditProductCommand`; KHÔNG giá / giá nhập / cờ kho (R-02-11-16). */
export interface EditProductPayload {
  id: number;
  code: string;
  name: string;
  unitId: number | null;
  minimumInventory: number | null;
  maximumInventory: number | null;
  serviceIds: number[];
  status: boolean | null;
}

/** Thân PUT /EditPricing (`EditProductPricingCommand`; quyền riêng EditPricing — R-02-11-28). */
export interface EditProductPricingPayload {
  id: number;
  price: number | null;
  importPrice: number | null;
  useWarehouse: boolean | null;
  /** Mốc khoá lạc quan của bản ghi lúc mở hộp (A-142) — gắn bằng `withEditStamp` lúc gửi, nguyên chuỗi máy chủ trả. */
  expectedUpdatedDate?: string | null;
}

/** Số tham chiếu theo TỪNG BẢNG của một sản phẩm (`ProductReferenceCountDTO`). */
export interface ProductReferenceCountDTO {
  tableName: string;
  count: number;
  /** Phần của `count` thuộc việc đang mở (A-241). */
  openCount: number;
}

/** Số tham chiếu theo TỪNG DÒNG đã chọn (`ProductBatchReferenceCountDTO`; chỉ dòng đang Sử dụng có số > 0). */
export interface ProductBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  /** Phần của `count` thuộc việc đang mở (A-241). */
  openCount: number;
}
