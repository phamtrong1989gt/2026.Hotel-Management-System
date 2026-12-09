// floor.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/Floor (api.yaml · model.yaml · screens.yaml). Tên module = entity = Floor ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: FloorDTO (đọc, khớp FloorDTO của BE — KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò, A-83; `zoneName` là chuỗi PHẲNG do dịch vụ gắn, decisions #13)
// · FloorCommand (ghi — Create / Edit dùng chung một khung form; Create = CreateFloorCommand mang `zoneId`, Edit = EditFloorCommand thêm `id` và KHÔNG có `zoneId`: khu vực BẤT BIẾN sau khi tạo, decisions #1 / R-02-03-2)
// · FloorNextOrderDTO (kết quả GetNextOrder — Thứ tự điền sẵn THEO KHU VỰC, M2 chế độ Thêm) · FloorZoneOptionDTO (một mục SearchZones / SearchActiveZones — ô lọc / ô chọn Khu vực)
// · FloorReferenceCountDTO (kết quả CountReferences, M3 / M4) · FloorBatchReferenceCountDTO (kết quả CountReferencesBatch, M6).
// Không enum: Status là bit thật (model.yaml enums: []). Kiểu lô (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-03-18; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (ClampPageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const FLOOR_PAGE_SIZE = 50;

/** Miền Thứ tự: số nguyên 0–9999 (R-02-03-8; model.yaml Order.range; CK_Floor_Order) — máy chủ kiểm lần hai. */
export const FLOOR_ORDER_MIN = 0;
export const FLOOR_ORDER_MAX = 9999;

/** Độ dài tối đa của Mã (R-02-03-3; model.yaml Code.maxLength) và của Tên (R-02-03-5; model.yaml Name.maxLength). */
export const FLOOR_CODE_MAX_LENGTH = 50;
export const FLOOR_NAME_MAX_LENGTH = 200;

/** Địa chỉ TƯƠNG ĐỐI của ô LỌC Khu vực ở tiêu đề cột (g-cell-find ghép `serverAPI`): mọi khu vực của khách sạn, kể cả đã ngừng (api.yaml SearchZones). */
export const FLOOR_ZONE_FILTER_API = 'api/main/Floor/SearchZones';

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class FloorDTO {
  id: number;
  zoneId: number;
  zoneName: string;
  code: string;
  name: string;
  order: number;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (ghi — trường của form Thêm / Sửa; thân gửi thật do `buildSavePayload` ở floor.util.ts dựng) ──
export class FloorCommand {
  id?: number;
  /** Chỉ lệnh SỬA: mốc khoá lạc quan (`updatedDate ?? createdDate` NGUYÊN CHUỖI của bản ghi đang sửa — A-140 C2; dựng bằng `withEditStamp` của features/shared/catalog-edit-stamp.util). */
  expectedUpdatedDate?: string | null;
  zoneId?: number | null;
  zoneName?: string | null;
  code?: string;
  name?: string;
  order: number | null;
  status: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu, gồm `zoneName` cho ô Khu vực chỉ đọc); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: FloorDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một mục khu vực rút gọn của ô lọc / ô chọn (FloorZoneOptionDTO của BE): `displayName` = «Mã - Tên» (nhãn trong ô chọn). */
export interface FloorZoneOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
}

/** Kết quả GetNextOrder (FloorNextOrderDTO của BE): Thứ tự điền sẵn của khu vực đã chọn (0..9999). */
export interface FloorNextOrderDTO {
  order: number;
}

/**
 * Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (theo DDL chỉ `Room`) đang trỏ tới tầng — `count` mọi trạng thái (là N của «Không thể xóa vì đã có N bản ghi khác sử dụng»),
 * `activeCount` chỉ phần phòng đang Sử dụng (> 0 ⇒ Ngừng sử dụng bị máy chủ chặn CHILD_ACTIVE, R-02-03-12). BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (DC-12).
 */
export interface FloorReferenceCountDTO {
  tableName: string;
  count: number;
  activeCount: number;
}

/**
 * Một dòng kết quả CountReferencesBatch (M6): số phòng đang trỏ tới MỘT tầng đang Sử dụng. BE chỉ trả dòng có `count` > 0; `activeRoomCount` > 0 ⇒ dòng đó sẽ bị BatchDeactivate chặn CHILD_ACTIVE dù đã xác nhận —
 * M6 vẫn tính dòng đó vào tổng và ghi «sẽ bị chặn» ở chính dòng (thống nhất với Zone / RoomType / ServiceType, điều phối chốt 2026-11-22; decisions #8).
 */
export interface FloorBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  activeRoomCount: number;
}
