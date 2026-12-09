// measure-unit.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/MeasureUnit (api.yaml · model.yaml · screens.yaml). Tên module = MeasureUnit, entity gốc = Unit (D-02) ⇒ kiểu theo ENTITY (UnitDTO / UnitCommand), tệp theo MODULE.
// 3 vai trò TÁCH BẠCH: UnitDTO (đọc, khớp UnitDTO của BE) · UnitCommand (ghi — Create/Edit dùng chung một khung form) · UnitReferenceCountDTO (kết quả CountReferences, M3 / M4 và khoá ô Tên khi đã dùng).
// Không enum: Status là bit thật (model.yaml enums: []).

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-01-03-18, BR-M01-040; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100 (UnitService.NormalizePageSize); màn đọc hằng này ở accessor `defaultPageSize`. */
export const MEASURE_UNIT_PAGE_SIZE = 50;

/** Tập ký tự của Mã: chữ không dấu, chữ số, `_`, `-` (model.yaml Code.pattern; R-01-03-1, BR-M01-048). Kiểm trên giá trị ĐÃ cắt khoảng trắng đầu / cuối (BR-M01-047). */
export const MEASURE_UNIT_CODE_PATTERN = /^[A-Za-z0-9_-]+$/;

// Lỗi TRÙNG Mã / Tên (R-01-03-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «Mã đơn vị tính 'X' đã tồn tại» / «Tên đơn vị tính 'X' đã tồn tại» (DuplicateValidator) ⇒ `g-dialog-footer` đặt lỗi dưới ĐÚNG ô,
// KHÔNG tách tiền tố câu. Câu «Mã hoặc Tên đơn vị tính đã tồn tại» (hai request đua nhau, chỉ mục duy nhất của CSDL chặn) KHÔNG mang `field` ⇒ hiện bằng thông báo chung.
// Câu «Đơn vị tính đã được dùng nên không đổi được Tên» (UNIT_NAME_LOCKED, R-01-03-11) và «Mã không đổi được sau khi tạo» (CODE_IMMUTABLE, R-01-03-6) mang `field` ("Name" / "Code") ⇒ hiện dưới đúng ô; hộp Sửa đã khoá sẵn hai ô này nên FE chỉ gặp khi gọi thẳng API / hai người cùng sửa.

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

// ─── Command (ghi — trường của form Thêm / Sửa; CreateUnitCommand + EditUnitCommand cùng tập, Edit thêm `id`; đã bỏ `confirmUnitRename` ngày 2026-12-09) ──
export class UnitCommand {
  id?: number;
  code?: string;
  name?: string;
  status: boolean;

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
