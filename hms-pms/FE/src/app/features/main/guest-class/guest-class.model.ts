// guest-class.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/GuestClass (api.yaml · model.yaml · screens.yaml).
// 3 vai trò TÁCH BẠCH: GuestClassDTO (đọc, khớp GuestClassDTO của BE) · GuestClassCommand (ghi — Create/Edit dùng chung một khung form) · GuestClassReferenceCountDTO (kết quả CountReferences, M3 / M4).
// Không enum: Status / IsHighlighted là bit thật (model.yaml enums: []).

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-01-02-18, BR-M01-040; PRD §5.1). BE tự ép 50 khi không gửi và cắt ở 100 (GuestClassService.NormalizePageSize); khung FE mặc định 20 nên màn đặt lại ở `initParams` / `setDefaultFind`. */
export const GUEST_CLASS_PAGE_SIZE = 50;

/** Tập ký tự của Mã: chữ không dấu, chữ số, `_`, `-` (model.yaml Code.pattern; R-01-02-1, BR-M01-048). Kiểm trên giá trị ĐÃ cắt khoảng trắng đầu / cuối (BR-M01-047). */
export const GUEST_CLASS_CODE_PATTERN = /^[A-Za-z0-9_-]+$/;

// Lỗi TRÙNG Mã / Tên (R-01-02-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «Mã hạng khách 'X' đã tồn tại» / «Tên hạng khách 'X' đã tồn tại» (DuplicateValidator) ⇒ `g-dialog-footer` đặt lỗi dưới ĐÚNG ô,
// KHÔNG còn tách tiền tố câu (hai hằng *_DUPLICATE_*_PREFIX đã gỡ). Câu «Mã hoặc Tên hạng khách đã tồn tại» (hai request đua nhau, chỉ mục duy nhất của CSDL chặn) KHÔNG mang `field` ⇒ hiện bằng thông báo chung.

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class GuestClassDTO {
  id: number;
  code: string;
  name: string;
  note?: string | null;
  isHighlighted: boolean;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (ghi — trường của form Thêm / Sửa; CreateGuestClassCommand + EditGuestClassCommand cùng tập, Edit thêm `id`) ──
export class GuestClassCommand {
  id?: number;
  code?: string;
  name?: string;
  note?: string | null;
  isHighlighted: boolean;
  status: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: GuestClassDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một dòng kết quả CountReferences: số bản ghi của MỘT bảng đang trỏ tới hạng khách. BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (PRD 5.7, decisions #18). */
export interface GuestClassReferenceCountDTO {
  tableName: string;
  count: number;
}
