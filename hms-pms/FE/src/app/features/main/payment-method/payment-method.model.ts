// payment-method.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/PaymentMethod (api.yaml · model.yaml · screens.yaml). Tên module = PaymentMethod, entity gốc = Payment (D-02) ⇒ kiểu theo ENTITY (PaymentDTO / PaymentCommand), hằng theo MODULE.
// Vai trò TÁCH BẠCH: PaymentDTO (đọc, khớp PaymentDTO của BE) · PaymentCommand (ghi — Create / Edit dùng chung một khung form; KHÔNG có trường chỉ-ở-lệnh, F-01-07 không có luật xác nhận đổi tên)
// · PaymentReferenceCountDTO (kết quả CountReferences, M3 / M4) · PaymentBatchReferenceCountDTO (kết quả CountReferencesBatch, M6).
// Không enum: Status là bit thật (model.yaml enums: []). Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-01-07-17, BR-M01-040; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const PAYMENT_METHOD_PAGE_SIZE = 50;

/** Tập ký tự của Mã: chữ không dấu, chữ số, `_`, `-` (model.yaml Code.pattern; R-01-07-1, BR-M01-048). Kiểm trên giá trị ĐÃ cắt khoảng trắng đầu / cuối (BR-M01-047). */
export const PAYMENT_METHOD_CODE_PATTERN = /^[A-Za-z0-9_-]+$/;

// Lỗi TRÙNG Mã / Tên (R-01-07-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` đặt lỗi dưới ĐÚNG ô, KHÔNG tách tiền tố câu.
// Câu «Mã hoặc Tên … đã tồn tại» (hai request đua nhau, chỉ mục duy nhất của CSDL chặn) KHÔNG mang `field` ⇒ hiện bằng thông báo chung.

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class PaymentDTO {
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

// ─── Command (ghi — trường của form Thêm / Sửa; CreatePaymentCommand + EditPaymentCommand cùng tập, Edit thêm `id`) ──
export class PaymentCommand {
  id?: number;
  code?: string;
  name?: string;
  status: boolean;
  /** Mốc khoá lạc quan của lệnh Sửa (A-140 C2): KHÔNG nằm trên form — `withEditStamp` (features/shared/catalog-edit-stamp.util) gắn lúc gửi từ `data.dto` (updatedDate ?? createdDate, nguyên chuỗi máy chủ). */
  expectedUpdatedDate?: string | null;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: PaymentDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (hiện chỉ `Reservation`) đang trỏ tới hình thức thanh toán. BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (DC-12, R-01-07-11). */
export interface PaymentReferenceCountDTO {
  tableName: string;
  count: number;
  /** Phần của `count` thuộc việc đang mở (A-241). */
  openCount: number;
}

/** Một dòng kết quả CountReferencesBatch (M6): số đơn đặt phòng đang trỏ tới MỘT hình thức thanh toán đang Sử dụng. BE chỉ trả dòng có `count` > 0 (api.yaml CountReferencesBatch, hình dạng [AI-PROPOSED]). */
export interface PaymentBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
  /** Phần của `count` thuộc việc đang mở (A-241). */
  openCount: number;
}
