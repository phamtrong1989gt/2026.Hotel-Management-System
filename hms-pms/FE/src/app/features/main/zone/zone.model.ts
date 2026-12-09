// zone.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/Zone (api.yaml · model.yaml · screens.yaml). Tên module = entity = Zone ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: ZoneDTO (đọc, khớp ZoneDTO của BE — KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò, A-83) · ZoneCommand (ghi — Create / Edit dùng chung một khung form; Create = CreateZoneCommand, Edit thêm `id`)
// · ZoneReferenceCountDTO (kết quả CountReferences, M3 / M4 / g-note CHILD_ACTIVE) · ZoneBatchReferenceCountDTO (kết quả CountReferencesBatch, M6).
// Loại là enum object-backed EZoneType (byte 0..3) ⇒ nhãn do categoryData `zoneTypes` (model.yaml enums, [CategoryEnum]) cấp cho cột / ô lọc / ô chọn; ở đây CHỈ giữ các hằng số mà màn cần so sánh (Khác) và icon cột.
// Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-02-18; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const ZONE_PAGE_SIZE = 50;

/** Giá trị EZoneType (model.yaml enums.EZoneType; BR-M02-023): chỉ Hotel (0) hiện trên sơ đồ phòng và gán được cho phòng (R-02-02-9). */
export const ZONE_TYPE_HOTEL = 0;
/** Loại «Khác» (EZoneType.Other = 3): MẶC ĐỊNH của lệnh Thêm (R-02-02-7) và là loại duy nhất bật cảnh báo mềm không chặn (R-02-02-8, OQ-M02-051 dev chốt 2026-11-22). */
export const ZONE_TYPE_OTHER = 3;

/**
 * Icon đứng trước nhãn Loại ở cột lưới (cellCategory pill, tông trung tính «pill xám có icon» — F-02-02 M1; tông / icon do FE-gen chọn, PRD §12 [AI-PROPOSED]). Khoá = giá trị THÔ của EZoneType.
 * Tên icon là biểu tượng Material (hotel · restaurant · spa · category).
 */
export const ZONE_TYPE_ICONS: { [value: string]: string } = {
  0: 'hotel',
  1: 'restaurant',
  2: 'spa',
  3: 'category',
};

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`). `type` là số 0..3 (EZoneType nền byte).
export class ZoneDTO {
  id: number;
  code: string;
  name: string;
  type: number;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (ghi — trường của form Thêm / Sửa; CreateZoneCommand + EditZoneCommand cùng tập, Edit thêm `id`) ──
export class ZoneCommand {
  id?: number;
  /** Chỉ lệnh SỬA: mốc khoá lạc quan (`updatedDate ?? createdDate` NGUYÊN CHUỖI của bản ghi đang sửa — A-140 C2; dựng bằng `withEditStamp` của features/shared/catalog-edit-stamp.util). */
  expectedUpdatedDate?: string | null;
  code?: string;
  name?: string;
  type: number = ZONE_TYPE_OTHER;
  status: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới, Loại mặc định Khác). */
  constructor(dto?: ZoneDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/**
 * Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (`Floor` hoặc `Room`) đang trỏ tới khu vực — `count` mọi trạng thái (cộng các bảng ra N của «Không thể xóa vì đã có N bản ghi khác sử dụng»),
 * `activeCount` chỉ phần đang Sử dụng (> 0 ⇒ Ngừng sử dụng bị máy chủ chặn CHILD_ACTIVE, R-02-02-11). BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (DC-12).
 */
export interface ZoneReferenceCountDTO {
  tableName: string;
  count: number;
  activeCount: number;
}

/**
 * Một dòng kết quả CountReferencesBatch (M6): số tầng + phòng đang trỏ tới MỘT khu vực đang Sử dụng. BE chỉ trả dòng có `count` > 0; `activeCount` > 0 ⇒ dòng đó sẽ bị BatchDeactivate chặn CHILD_ACTIVE dù đã xác nhận —
 * M6 vẫn tính dòng đó vào tổng và ghi «sẽ bị chặn» ở chính dòng (thống nhất với RoomType / ServiceType, điều phối chốt 2026-11-22; PRD 5.8 bước 4 [AI-PROPOSED] đã được đổi).
 */
export interface ZoneBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  activeCount: number;
}
