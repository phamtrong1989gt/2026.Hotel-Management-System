// booking-status.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/BookingStatus (api.yaml · model.yaml · screens.yaml). Tên module = entity = BookingStatus ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: BookingStatusDTO (đọc, khớp BookingStatusDTO của BE) · BookingStatusCommand (ghi — Create / Edit dùng chung một khung form; KHÔNG có trường chỉ-ở-lệnh, F-01-04 không có luật xác nhận đổi tên)
// · BookingStatusReferenceCountDTO (kết quả CountReferences, M3 / M4) · BookingStatusBatchReferenceCountDTO (kết quả CountReferencesBatch, M6).
// Không enum: Status là bit thật (model.yaml enums: []). Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-01-04-16, BR-M01-040; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const BOOKING_STATUS_PAGE_SIZE = 50;

/** Tập ký tự của Mã: chữ không dấu, chữ số, `_`, `-` (model.yaml Code.pattern; R-01-04-1, BR-M01-048). Kiểm trên giá trị ĐÃ cắt khoảng trắng đầu / cuối (BR-M01-047). */
export const BOOKING_STATUS_CODE_PATTERN = /^[A-Za-z0-9_-]+$/;

// Lỗi TRÙNG Mã / Tên (R-01-04-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` đặt lỗi dưới ĐÚNG ô, KHÔNG tách tiền tố câu.
// Câu «Mã hoặc Tên … đã tồn tại» (hai request đua nhau, chỉ mục duy nhất của CSDL chặn) KHÔNG mang `field` ⇒ hiện bằng thông báo chung.

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class BookingStatusDTO {
  id: number;
  code: string;
  name: string;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (ghi — trường của form Thêm / Sửa; CreateBookingStatusCommand + EditBookingStatusCommand cùng tập, Edit thêm `id`) ──
export class BookingStatusCommand {
  id?: number;
  code?: string;
  name?: string;
  status: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: BookingStatusDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (hiện chỉ `Reservation`) đang trỏ tới nguồn đặt phòng. BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (DC-12, decisions #6). */
export interface BookingStatusReferenceCountDTO {
  tableName: string;
  count: number;
  /** Phần của `count` thuộc việc đang mở (A-241). */
  openCount: number;
}

/** Một dòng kết quả CountReferencesBatch (M6): số đơn đặt phòng đang trỏ tới MỘT nguồn đặt phòng đang Sử dụng. BE chỉ trả dòng có `count` > 0 (decisions #5, hình dạng [AI-PROPOSED]). */
export interface BookingStatusBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  /** Phần của `count` thuộc việc đang mở (A-241). */
  openCount: number;
}
