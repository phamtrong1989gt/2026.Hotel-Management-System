// room-type.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/RoomType (api.yaml · model.yaml · screens.yaml). Tên module = entity = RoomType ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: RoomTypeDTO (đọc, khớp RoomTypeDTO của BE — KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò, A-83) · RoomTypeCommand (ghi — Create / Edit dùng chung một khung form; Create = CreateRoomTypeCommand, Edit thêm `id`)
// · RoomTypeNextOrderDTO (kết quả GetNextOrder — Thứ tự điền sẵn, M2 chế độ Thêm) · RoomTypeReferenceCountDTO (kết quả CountReferences, M3 / M4 / g-note CHILD_ACTIVE) · RoomTypeBatchReferenceCountDTO (kết quả CountReferencesBatch, M6).
// Không enum: Status là bit thật (model.yaml enums: []). Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-04-17; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const ROOM_TYPE_PAGE_SIZE = 50;

/** Sức chứa mặc định điền sẵn khi Thêm = 2 (R-02-04-7; model.yaml GuestNumber.default). */
export const ROOM_TYPE_GUEST_NUMBER_DEFAULT = 2;
/** Miền Sức chứa: số nguyên 1–20 (R-02-04-7; model.yaml GuestNumber.range) — máy chủ kiểm lần hai. */
export const ROOM_TYPE_GUEST_NUMBER_MIN = 1;
export const ROOM_TYPE_GUEST_NUMBER_MAX = 20;
/** Miền Thứ tự: số nguyên 0–9999 (R-02-04-8; model.yaml Order.range) — máy chủ kiểm lần hai. */
export const ROOM_TYPE_ORDER_MIN = 0;
export const ROOM_TYPE_ORDER_MAX = 9999;

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class RoomTypeDTO {
  id: number;
  code: string;
  name: string;
  guestNumber: number;
  order: number;
  status: boolean;
  /** «Không lưu trú» — phòng cho thuê không ở qua đêm như hội trường (R-02-04-22). */
  isNonLodging: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (ghi — trường của form Thêm / Sửa; CreateRoomTypeCommand + EditRoomTypeCommand cùng tập, Edit thêm `id`) ──
export class RoomTypeCommand {
  id?: number;
  /** Chỉ lệnh SỬA: mốc khoá lạc quan (`updatedDate ?? createdDate` NGUYÊN CHUỖI của bản ghi đang sửa — A-140 C2; dựng bằng `withEditStamp` của features/shared/catalog-edit-stamp.util). */
  expectedUpdatedDate?: string | null;
  code?: string;
  name?: string;
  guestNumber: number | null = ROOM_TYPE_GUEST_NUMBER_DEFAULT;
  order?: number | null;
  status: boolean;
  isNonLodging?: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới, Sức chứa mặc định 2). */
  constructor(dto?: RoomTypeDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Kết quả GetNextOrder: Thứ tự điền sẵn của hộp Thêm = lớn nhất + 1 của khách sạn đang mở (1 khi chưa có loại phòng; trần 9999 — api.yaml GetNextOrder). */
export interface RoomTypeNextOrderDTO {
  order: number;
}

/**
 * Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (Room · ReservationRoom · RoomMoveHistory · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn · NightAuditAvailability) đang trỏ tới loại phòng —
 * `count` mọi trạng thái (cộng các bảng ra N của «Không thể xóa vì đã có N bản ghi khác sử dụng»), `activeCount` CHỈ ở phần tử `Room` = số phòng đang Sử dụng (> 0 ⇒ Ngừng sử dụng bị máy chủ chặn CHILD_ACTIVE, R-02-04-11).
 * BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (DC-12).
 */
export interface RoomTypeReferenceCountDTO {
  tableName: string;
  count: number;
  activeCount: number;
}

/**
 * Một dòng kết quả CountReferencesBatch (M6): số bản ghi đang trỏ tới MỘT loại phòng đang Sử dụng. BE chỉ trả dòng có `count` > 0; `activeRoomCount` = số phòng đang Sử dụng của dòng — > 0 ⇒ dòng đó vẫn bị BatchDeactivate chặn
 * CHILD_ACTIVE dù đã xác nhận (hiện ở bảng kết quả từng dòng); tổng M6 VẪN tính dòng đó (decisions #4).
 */
export interface RoomTypeBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  activeRoomCount: number;
}
