// measure-unit.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/MeasureUnit (api.yaml · model.yaml · screens.yaml). Tên module = MeasureUnit, entity gốc = Unit (D-02) ⇒ kiểu theo ENTITY (UnitDTO / UnitCommand), tệp theo MODULE.
// 3 vai trò TÁCH BẠCH: UnitDTO (đọc, khớp UnitDTO của BE) · UnitCommand (ghi — Create/Edit dùng chung một khung form; chỉ lệnh SỬA mang `confirmUnitRename`) · UnitReferenceCountDTO (kết quả CountReferences, M3 / M4 / M5).
// Không enum: Status là bit thật (model.yaml enums: []).

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-01-03-18, BR-M01-040; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (UnitService.NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const MEASURE_UNIT_PAGE_SIZE = 50;

/** Tập ký tự của Mã: chữ không dấu, chữ số, `_`, `-` (model.yaml Code.pattern; R-01-03-1, BR-M01-048). Kiểm trên giá trị ĐÃ cắt khoảng trắng đầu / cuối (BR-M01-047). */
export const MEASURE_UNIT_CODE_PATTERN = /^[A-Za-z0-9_-]+$/;

// Lỗi TRÙNG Mã / Tên (R-01-03-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «Mã đơn vị tính 'X' đã tồn tại» / «Tên đơn vị tính 'X' đã tồn tại» (DuplicateValidator) ⇒ `g-dialog-footer` đặt lỗi dưới ĐÚNG ô,
// KHÔNG tách tiền tố câu. Câu «Mã hoặc Tên đơn vị tính đã tồn tại» (hai request đua nhau, chỉ mục duy nhất của CSDL chặn) KHÔNG mang `field` ⇒ hiện bằng thông báo chung.
// Câu «Đơn vị tính đang được sử dụng, cần xác nhận đổi tên» (BE từ chối đổi tên thiếu `confirmUnitRename`, R-01-03-12) cũng KHÔNG mang `field` ⇒ hiện bằng thông báo chung (FE chỉ gặp khi hai người cùng sửa / gọi thẳng API).

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class UnitDTO {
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

// ─── Command (ghi — trường của form Thêm / Sửa; CreateUnitCommand + EditUnitCommand cùng tập, Edit thêm `id` + `confirmUnitRename`) ──
export class UnitCommand {
  id?: number;
  code?: string;
  name?: string;
  status: boolean;

  /**
   * ĐẦU VÀO của lệnh SỬA — KHÔNG lưu ở Unit, không là ô trên form (model.yaml `commandOnly`; R-01-03-12, BR-M01-056). Màn đặt true SAU khi người dùng xác nhận hộp M5; Thêm mới KHÔNG gửi trường này (CreateUnitCommand không có).
   * Mặc định không đặt (BE coi là false) ⇒ BE từ chối đổi tên đơn vị còn tham chiếu.
   */
  confirmUnitRename?: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: UnitDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (`Service` | `Product`) đang trỏ tới đơn vị tính. BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (decisions #7, DC-12). */
export interface UnitReferenceCountDTO {
  tableName: string;
  count: number;
}

/**
 * Cho biết Tên mới có phải là «đổi tên» so với Tên đang lưu hay không — khớp `UnitService.IsRenamed` của BE: so từng ký tự theo thứ tự (hoa-thường và dấu đều tính, R-01-03-11, BR-M01-056) sau khi cắt khoảng trắng
 * đầu / cuối của Tên mới (BR-M01-047) và chuẩn hoá Unicode NFC cả hai vế [AI-PROPOSED: decisions #16 / #17 — để chữ gõ dạng tổ hợp / dựng sẵn không bị tính nhầm là đổi]. Tham số: `stored` Tên đang lưu (có thể rỗng); `next` Tên đang nhập.
 * Trả về: true khi hai tên khác nhau.
 */
export function isUnitRenamed(stored: string | null | undefined, next: string | null | undefined): boolean {
  return (stored ?? '').normalize('NFC') !== (next ?? '').trim().normalize('NFC');
}
