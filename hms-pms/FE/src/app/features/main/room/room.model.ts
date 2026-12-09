// room.model.ts — gen bởi pt-dev (fe) từ _contracts/modules/Room (api.yaml · model.yaml · screens.yaml · decisions.md). Tên module = entity = Room ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: RoomDTO (đọc — khớp RoomDTO của BE; KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò, A-83; ZoneName / FloorName / RoomTypeName là chuỗi PHẲNG)
// · RoomCommand (khung form Thêm / Sửa — thân gửi thật do `buildCreatePayload` / `buildEditPayload` ở room.util.ts dựng) · các DTO nhỏ của ô chọn, đếm tham chiếu, cổng GATE-08 và Tạo theo dải.
// Kiểu lô (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại. Hai khối con (Phòng thông nhau / Ghi chú nâng cao) có kiểu riêng ở room-blocks.model.ts.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-05-19; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100. */
export const ROOM_PAGE_SIZE = 50;

/** Icon của nhãn Trạng thái buồng phòng trong lưới (UL25: mọi trạng thái hiện ICON + CHỮ); khoá = giá trị `EHousekeepingStatus` (0 Bẩn · 1 Đang dọn · 2 Đã dọn · 3 Đã kiểm tra · 4 Không làm phiền). */
export const ROOM_HOUSEKEEPING_ICONS: { [value: string]: string } = { 0: 'delete_sweep', 1: 'cleaning_services', 2: 'check_circle', 3: 'verified', 4: 'do_not_disturb_on' };

/** Miền Thứ tự: số nguyên 0–9999 (R-02-05-8; model.yaml Order.range) — máy chủ kiểm lần hai. */
export const ROOM_ORDER_MIN = 0;
export const ROOM_ORDER_MAX = 9999;

/** Độ dài tối đa của Mã (R-02-05-2; model.yaml Code.maxLength). */
export const ROOM_CODE_MAX_LENGTH = 50;

/**
 * Địa chỉ TƯƠNG ĐỐI của ba ô LỌC ở tiêu đề cột (g-cell-find ghép `serverAPI`): Khu vực / Tầng / Loại phòng (api.yaml SearchZones · SearchFloors · SearchRoomTypes).
 * Ô LỌC phải chọn được CẢ mục đã Ngừng sử dụng (phòng cũ vẫn nằm ở đó) ⇒ gửi `activeOnly=false` (review Room 2026-12-02); hộp Thêm / Sửa gọi `SearchZones` / `SearchRoomTypes` trần (mặc định chỉ mục Sử dụng).
 */
export const ROOM_ALL_STATES_PARAM = 'activeOnly=false';
export const ROOM_ZONE_FILTER_API = `api/main/Room/SearchZones?${ROOM_ALL_STATES_PARAM}`;
export const ROOM_FLOOR_FILTER_API = 'api/main/Room/SearchFloors';
export const ROOM_TYPE_FILTER_API = `api/main/Room/SearchRoomTypes?${ROOM_ALL_STATES_PARAM}`;

/** Số phòng tối đa mỗi lần Tạo theo dải (R-02-05-22) và số phòng tối đa mỗi lần hàng loạt / CheckGate (BE `RoomIds` 1–100, maxBatchSize 100). */
export const ROOM_RANGE_MAX_COUNT = 1000;
export const ROOM_BATCH_MAX = 100;

/** Miền các ô của Tạo theo dải (RoomRangeCommand của BE): Tiền tố ≤ 40, Số bắt đầu ≥ 0, Số lượng 1–1000, Bước nhảy ≥ 1, Số chữ số 1–20. */
export const ROOM_RANGE_LIMITS = {
  prefixMax: 40,
  startMin: 0, startMax: 999999999,
  countMin: 1, countMax: ROOM_RANGE_MAX_COUNT,
  stepMin: 1, stepMax: 1000000,
  digitsMin: 1, digitsMax: 20,
} as const;

/** Số dòng mỗi trang của bảng Xem trước / Kết quả Tạo theo dải (R-02-05-24: phân trang 100 ở giao diện, máy chủ trả toàn bộ ≤ 1000 dòng). */
export const ROOM_RANGE_PAGE_SIZE = 100;

/** Loại thay đổi mà cổng GATE-08 kiểm (ERoomChangeKind của BE, số): đổi loại phòng · ngừng sử dụng. */
export const ROOM_GATE_KIND = { ChangeRoomType: 0, Deactivate: 1 } as const;
export type RoomGateKind = (typeof ROOM_GATE_KIND)[keyof typeof ROOM_GATE_KIND];

/** Kết luận của cổng GATE-08 cho MỘT phòng (ERoomGateVerdict của BE, số): Hợp lệ · Cảnh báo (mềm) · Chặn. */
export const ROOM_GATE_VERDICT = { Valid: 0, Warning: 1, Blocked: 2 } as const;

/** Kết quả MỘT dòng của Tạo theo dải (RoomRangeItemDTO.Result, chuỗi): xem trước VALID · SKIPPED · BLOCKED; sau Tạo CREATED · SKIPPED · FAILED. */
export const ROOM_RANGE_RESULT = { Valid: 'VALID', Skipped: 'SKIPPED', Blocked: 'BLOCKED', Created: 'CREATED', Failed: 'FAILED' } as const;

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class RoomDTO {
  id: number;
  zoneId: number;
  zoneName: string;
  floorId: number;
  floorName: string;
  roomTypeId: number;
  roomTypeName: string;
  code: string;
  housekeepingStatus: number;
  housekeepingNote?: string | null;
  housekeepingUpdatedAt?: Date | null;
  order: number;
  status: boolean;
  /** Tổng số bản ghi tham chiếu DC-12 (chỉ GetById điền): > 0 ⇒ khoá ô Mã (R-02-05-13). */
  referenceCount: number;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (ghi — trường của form Thêm / Sửa) ─────────────────────────────
export class RoomCommand {
  id?: number | null;
  zoneId?: number | null;
  floorId?: number | null;
  roomTypeId?: number | null;
  code?: string;
  order: number | null;
  /** Cờ Sử dụng: bool THẬT hoặc null khi chưa chọn (lệnh Sửa dùng `bool?` + [Required] — lessons #13). */
  status?: boolean | null = true;
  /** Chỉ lệnh Sửa: người dùng đã xác nhận cảnh báo mềm GATE-08 (R-02-05-11). */
  confirmWarnings?: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: RoomDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một mục Khu vực rút gọn của ô lọc / ô chọn (RoomZoneOptionDTO): `displayName` = «Mã - Tên». */
export interface RoomZoneOptionDTO { id: number; code: string; name: string; displayName: string; }

/** Một mục Tầng rút gọn của ô chọn phụ thuộc Khu vực (RoomFloorOptionDTO). */
export interface RoomFloorOptionDTO { id: number; zoneId: number; code: string; name: string; displayName: string; }

/** Một mục Loại phòng rút gọn của ô lọc / ô chọn / hộp «Đổi loại phòng» (RoomTypeLookupDTO). */
export interface RoomTypeOptionDTO { id: number; code: string; name: string; displayName: string; }

/** Một mục Ghi chú nâng cao đang Sử dụng của hộp «Gán ghi chú» (RoomNoteOptionDTO; `type` trống = Chưa phân loại). */
export interface RoomNoteOptionDTO { id: number; code: string; name: string; type?: number | null; displayName: string; }

/** Kết quả GetNextOrder (RoomNextOrderDTO): Thứ tự điền sẵn của tầng đã chọn (0..9999). */
export interface RoomNextOrderDTO { order: number; }

/** Một dòng CountReferences (DC-12): số bản ghi của MỘT bảng đang trỏ tới phòng. BE chỉ trả bảng có `count` > 0. Không có `activeCount`: mọi tham chiếu đều chỉ là cảnh báo / chặn xoá. */
export interface RoomReferenceCountDTO { tableName: string; count: number; }

/** Một dòng CountReferencesBatch: phòng ĐANG Sử dụng còn tham chiếu và tổng số (BE chỉ trả dòng `count` > 0). */
export interface RoomBatchReferenceCountDTO { id: number; code: string; count: number; }

/** Kết quả GATE-08 của MỘT phòng (RoomGateItemDTO): `verdict` Hợp lệ 0 / Cảnh báo 1 / Chặn 2 + thông điệp của bên đăng ký (MOD-06). */
export interface RoomGateItemDTO { roomId: number; code: string; verdict: number; message: string; }

/** Một dòng bảng Xem trước / Kết quả của Tạo theo dải (RoomRangeItemDTO). */
export interface RoomRangeItemDTO { index: number; code: string; order: number; result: string; reason: string; }

/** Toàn bộ kết quả Xem trước / Tạo theo dải (RoomRangeResultDTO): các dòng (≤ 1000) + ba bộ đếm + `canCreate`. */
export interface RoomRangeResultDTO {
  items: RoomRangeItemDTO[];
  validCount: number;
  skippedCount: number;
  blockedCount: number;
  canCreate: boolean;
}

/** Thân lệnh Tạo theo dải (RoomRangeCommand): Xem trước và Tạo dùng chung; mọi số khai `number | null` (BE từ chối đúng ô khi trống, không âm thầm 0). */
export interface RoomRangePayload {
  zoneId: number | null;
  floorId: number | null;
  roomTypeId: number | null;
  prefix: string;
  startNumber: number | null;
  count: number | null;
  step: number | null;
  digits: number | null;
}

/** Thân lệnh Sửa phòng gửi lên máy chủ (EditRoomCommand): ĐỦ trường, kể cả `confirmWarnings` (lessons #13 — client bỏ trường ⇒ lặng lẽ đổi giá trị). */
export interface RoomEditPayload {
  id: number | null;
  zoneId: number | null;
  floorId: number | null;
  roomTypeId: number | null;
  code: string;
  order: number | null;
  status: boolean | null;
  confirmWarnings: boolean;
}

/** Thân lệnh Thêm phòng gửi lên máy chủ (CreateRoomCommand): KHÔNG HotelId (A-83) và không cột buồng phòng (R-02-05-7). */
export interface RoomCreatePayload {
  zoneId: number | null;
  floorId: number | null;
  roomTypeId: number | null;
  code: string;
  order: number | null;
}
