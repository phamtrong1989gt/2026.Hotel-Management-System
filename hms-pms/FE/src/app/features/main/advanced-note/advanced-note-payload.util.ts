// advanced-note-payload.util.ts — HÀM THUẦN (không Angular / DOM / import) dựng thân lệnh Thêm / Sửa của màn Ghi chú nâng cao từ `form.getRawValue()`.
// Vì sao tách: (1) Lệnh Sửa là GHI ĐÈ ĐẦY ĐỦ (EditAdvancedNoteCommand) — `Type` trống nghĩa là đặt lại «Chưa phân loại», nên thân Sửa LUÔN mang khoá `type` (null khi trống), không bỏ khoá; ô chọn Loại bỏ chọn được trả chuỗi rỗng `''`
// (mục «Chưa phân loại» của ct-select-for-storage có value `''`) ⇒ phải đổi về null, KHÔNG gửi chuỗi rỗng cho kiểu enum; (2) Mã / Tên cắt khoảng trắng đầu / cuối (BR-M01-047; BE cũng cắt); (3) `status` luôn là bool tường minh
// (lệnh Sửa có `Status` là `bool?` + [Required] — thiếu là 400; mặc định bật CHỈ đúng ở hộp Thêm — R-01-05-7).
// Test: scripts/tests/advanced-note-payload.util.test.mjs (nạp bằng typescript.transpileModule — tệp này KHÔNG được import Angular / @core / @ui).

/** Thân lệnh Thêm (không `id`) / Sửa (có `id`) gửi lên máy chủ — khớp CreateAdvancedNoteCommand / EditAdvancedNoteCommand (KHÔNG HotelId: danh mục theo khách sạn, máy chủ suy khách sạn từ vai trò — A-83, R-01-05-17). `type` null = «Chưa phân loại». */
export interface AdvancedNoteSavePayload {
  id?: number;
  code: string;
  name: string;
  type: number | null;
  status: boolean;
}

/** Cắt khoảng trắng đầu / cuối của chuỗi; giá trị không phải chuỗi ⇒ ''. Tham số: `v` giá trị bất kỳ. Trả về: chuỗi đã cắt. */
function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Số hữu hạn từ giá trị thô của ô (`number` hoặc chuỗi số); mọi thứ khác (rỗng, NaN, chuỗi chữ, null) ⇒ null. Tham số: `v` giá trị bất kỳ. Trả về: số hoặc null. */
function toNumberOrNull(v: unknown): number | null {
  if (typeof v === 'number') return Number.isFinite(v) ? v : null;
  if (typeof v === 'string' && v.trim() !== '') {
    const n = Number(v);
    return Number.isFinite(n) ? n : null;
  }
  return null;
}

/**
 * Dựng thân lệnh Thêm / Sửa từ `form.getRawValue()`: chỉ lấy đúng các khoá của lệnh (`getRawValue` còn mang ô khác, vd `id: 0` ở chế độ Thêm), Mã / Tên đã cắt khoảng trắng, `type` là số (hoặc null khi trống),
 * `status` là bool tường minh. Thêm ⇒ KHÔNG có `id`; Sửa ⇒ có `id` (số hữu hạn) và LUÔN có `type` (null khi trống — máy chủ đặt lại «Chưa phân loại»).
 * Miền của `type` (0 · 1) và mọi luật khác do MÁY CHỦ kiểm (TYPE_INVALID «Loại không hợp lệ») — hàm này không bịa luật. Tham số: `raw` giá trị thô của form; `isEdit` true khi đang Sửa bản ghi đã có. Trả về: thân lệnh.
 */
export function buildSavePayload(raw: Record<string, unknown>, isEdit: boolean): AdvancedNoteSavePayload {
  const payload: AdvancedNoteSavePayload = {
    code: trimmed(raw['code']),
    name: trimmed(raw['name']),
    type: toNumberOrNull(raw['type']),
    status: raw['status'] === true,
  };
  if (!isEdit) return payload;
  const id = toNumberOrNull(raw['id']);
  return id === null ? payload : { id, ...payload };
}
