// advanced-note.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/AdvancedNote (api.yaml · model.yaml · screens.yaml). Tên module = entity = AdvancedNote ⇒ kiểu theo tên entity.
// Vai trò TÁCH BẠCH: AdvancedNoteDTO (đọc, khớp AdvancedNoteDTO của BE) · AdvancedNoteCommand (ghi — Create / Edit dùng chung một khung form; KHÔNG có trường chỉ-ở-lệnh, F-01-05 không có luật xác nhận đổi tên)
// · AdvancedNoteReferenceCountDTO (kết quả CountReferences, M3 / M4) · AdvancedNoteBatchReferenceCountDTO (kết quả CountReferencesBatch, M6).
// Enum `EAdvancedNoteType` (byte; 0 Khách thấy được · 1 Chỉ nhân viên thấy) vào FE qua categoryData khoá `advancedNoteTypes` ([CategoryEnum]); giá trị TRỐNG (NULL) = «Chưa phân loại» KHÔNG thuộc enum (decisions #6 / #7, GAP G6).
// Tệp THUẦN (không import Angular / @core / @ui): `advanced-note-*.util.ts` import tương đối các hằng ở đây và được nạp vào `node --test` (scripts/tests/advanced-note-*.test.mjs).
// Kiểu lô (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-01-05-18, BR-M01-040; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100; màn đọc hằng này ở accessor `defaultPageSize`. */
export const ADVANCED_NOTE_PAGE_SIZE = 50;

/** Icon của nhãn Loại trong lưới (UL25: mọi trạng thái hiện ICON + CHỮ); khoá = giá trị `EAdvancedNoteType` (0 Khách thấy được · 1 Chỉ nhân viên thấy). */
export const ADVANCED_NOTE_TYPE_ICONS: { [value: string]: string } = { 0: 'visibility', 1: 'lock' };

/** Tập ký tự của Mã: chữ không dấu, chữ số, `_`, `-` (model.yaml Code.pattern; R-01-05-1, BR-M01-048). Kiểm trên giá trị ĐÃ cắt khoảng trắng đầu / cuối (BR-M01-047). */
export const ADVANCED_NOTE_CODE_PATTERN = /^[A-Za-z0-9_-]+$/;

/**
 * Id GIẢ của lựa chọn «Chưa phân loại» trong ô lọc cột Loại (decisions #7 (c), GAP G6: khung không có ô lọc enum cho phép giá trị trống). KHÔNG bao giờ gửi lên máy chủ: `applyTypeFilter` đổi nó thành cờ `typeUnclassified=true`.
 * Chọn số ÂM để không bao giờ trùng một giá trị thật của enum (byte ≥ 0).
 */
export const ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID = -1;

// Lỗi TRÙNG Mã / Tên (R-01-05-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «Mã ghi chú nâng cao 'X' đã tồn tại» ⇒ `g-dialog-footer` đặt lỗi dưới ĐÚNG ô, KHÔNG tách tiền tố câu.
// Câu «Mã hoặc Tên ghi chú nâng cao đã tồn tại» (hai request đua nhau, chỉ mục duy nhất của CSDL chặn) KHÔNG mang `field` ⇒ hiện bằng thông báo chung.

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`). `type` null = «Chưa phân loại».
export class AdvancedNoteDTO {
  id: number;
  code: string;
  name: string;
  type?: number | null;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command (ghi — trường của form Thêm / Sửa; CreateAdvancedNoteCommand + EditAdvancedNoteCommand cùng tập, Edit thêm `id`) ──
export class AdvancedNoteCommand {
  id?: number;
  code?: string;
  name?: string;
  type?: number | null;
  status: boolean;
  /** Mốc khoá lạc quan của lệnh Sửa (A-140 C2): KHÔNG nằm trên form — `withEditStamp` (features/shared/catalog-edit-stamp.util) gắn lúc gửi từ `data.dto` (updatedDate ?? createdDate, nguyên chuỗi máy chủ). */
  expectedUpdatedDate?: string | null;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: AdvancedNoteDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một dòng kết quả CountReferences: số bản ghi của MỘT bảng (hiện chỉ `RoomAdvancedNote`) đang trỏ tới ghi chú nâng cao. BE chỉ trả bảng có `count` > 0; danh sách rỗng = không bị cản (DC-12, R-01-05-11). */
export interface AdvancedNoteReferenceCountDTO {
  tableName: string;
  count: number;
}

/** Một dòng kết quả CountReferencesBatch (M6): số ghi chú gắn phòng đang trỏ tới MỘT ghi chú đang Sử dụng. BE chỉ trả dòng có `count` > 0 (api.yaml dtoVariants AdvancedNoteBatchReferenceCountDTO: Id, Code, Name, Count). */
export interface AdvancedNoteBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
}
