// advanced-note-filter.util.ts — HÀM THUẦN (không Angular / DOM; chỉ import TƯƠNG ĐỐI hằng của advanced-note.model.ts) dựng ô lọc cột Loại có thêm lựa chọn «Chưa phân loại» của màn Ghi chú nâng cao.
// Vì sao tách: khung chưa biểu diễn «ô lọc enum cho phép giá trị trống» (GAP G6, decisions #7 (c)) ⇒ FE tự dựng ô chọn nhiều ở tiêu đề cột Loại (`[headerFind]` của g-table-template) với MỘT mục giả «Chưa phân loại» (id −1);
// trước khi gọi máy chủ mục giả đó được ĐỔI thành cờ `typeUnclassified=true` (BE AdvancedNoteSearchPagedCommand.TypeUnclassified: `Type IN (…) OR Type IS NULL` — R-01-05-12) và phần còn lại của lựa chọn thành `type=0,1`.
// Dùng CHUNG cho SearchPaged lẫn Count (hàng chip): màn ghi đè `convertArrayParamsToString` của lớp nền — đường duy nhất cấp tham số cho cả hai.
// Test: scripts/tests/advanced-note-filter.util.test.mjs (nạp bằng typescript.transpileModule; loader đi theo import tương đối — tệp này KHÔNG được import Angular / @core / @ui).

import { ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID } from './advanced-note.model';

/** Một mục của ô lọc cột Loại: giá trị enum thật (0 · 1) hoặc mục giả «Chưa phân loại» (id = ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID). */
export interface TypeFilterOption {
  id: number;
  name: string;
}

/** Kết quả tách giá trị của ô lọc Loại: các giá trị enum thật đã chọn + có chọn «Chưa phân loại» hay không. */
export interface TypeFilterSelection {
  types: number[];
  unclassified: boolean;
}

/** Số nguyên từ giá trị thô của ô lọc (`number` hoặc chuỗi số nguyên đã cắt khoảng trắng); mọi thứ khác (rỗng, NaN, số lẻ, chuỗi chữ) ⇒ null. Tham số: `v` giá trị bất kỳ. Trả về: số nguyên hoặc null. */
function toIntegerOrNull(v: unknown): number | null {
  if (typeof v === 'number') return Number.isInteger(v) ? v : null;
  if (typeof v === 'string' && /^-?\d+$/.test(v.trim())) return Number(v.trim());
  return null;
}

/**
 * Dựng danh mục của ô lọc cột Loại: mục giả «Chưa phân loại» ĐỨNG ĐẦU (cùng thứ tự với ô chọn ở hộp Sửa: Chưa phân loại · Khách thấy được · Chỉ nhân viên thấy) rồi các giá trị enum thật của categoryData `advancedNoteTypes`.
 * Phần tử không phải đối tượng, thiếu `id` số nguyên, thiếu `name` chuỗi, hoặc trùng id giả ⇒ bị bỏ (không bịa mục). Tham số: `types` danh mục enum (mảng `{ id, name }`); `unclassifiedLabel` nhãn đã dịch của mục giả.
 * Trả về: mảng mới (không đổi `types`).
 */
export function buildTypeFilterOptions(types: unknown, unclassifiedLabel: string): TypeFilterOption[] {
  const real: TypeFilterOption[] = [];
  if (Array.isArray(types)) {
    for (const item of types) {
      if (item === null || typeof item !== 'object') continue;
      const id = toIntegerOrNull((item as { id?: unknown }).id);
      const name = (item as { name?: unknown }).name;
      if (id === null || id === ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID || typeof name !== 'string') continue;
      real.push({ id, name });
    }
  }
  return [{ id: ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID, name: unclassifiedLabel }, ...real];
}

/**
 * Tách giá trị thô của ô lọc Loại thành (a) các giá trị enum thật và (b) cờ «Chưa phân loại». Nhận mảng (`[-1, 0]`), chuỗi nối dấu phẩy (`"-1,0"` — sau `convertArrayParamsToString` / từ URL) hoặc một số đơn.
 * Phần tử không phải số nguyên bị bỏ; số âm khác id giả bị bỏ (enum là byte ≥ 0); trùng lặp được gộp, giữ thứ tự gặp đầu tiên. Tham số: `raw` giá trị thô. Trả về: `{ types, unclassified }`.
 */
export function splitTypeFilter(raw: unknown): TypeFilterSelection {
  const items: unknown[] = Array.isArray(raw) ? raw : typeof raw === 'string' ? raw.split(',') : raw === null || raw === undefined ? [] : [raw];
  const types: number[] = [];
  let unclassified = false;
  for (const item of items) {
    const n = toIntegerOrNull(item);
    if (n === null) continue;
    if (n === ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID) unclassified = true;
    else if (n >= 0 && !types.includes(n)) types.push(n);
  }
  return { types, unclassified };
}

/**
 * Đổi tham số tìm kiếm của màn thành tham số GỬI máy chủ: `type` chỉ còn các giá trị enum thật (chuỗi `"0,1"`; không còn giá trị nào ⇒ BỎ khoá), mục giả «Chưa phân loại» thành `typeUnclassified: true`;
 * không chọn «Chưa phân loại» ⇒ BỎ khoá `typeUnclassified` (kể cả khi `params` mang sẵn khoá này — cờ chỉ do mục giả của ô lọc sinh ra, không để giá trị cũ / lạ lọt qua). KHÔNG sửa `params` gốc (ô lọc vẫn đọc `params.type` có mục giả để hiện đúng lựa chọn).
 * Tham số: `params` tham số của màn (đã hoặc chưa nối mảng thành chuỗi). Trả về: bản sao mới để gửi `SearchPaged` / `Count`.
 */
export function applyTypeFilter(params: Record<string, unknown> | null | undefined): Record<string, unknown> {
  const out: Record<string, unknown> = { ...(params ?? {}) };
  const { types, unclassified } = splitTypeFilter(out['type']);
  delete out['typeUnclassified'];
  if (types.length > 0) out['type'] = types.join(',');
  else delete out['type'];
  if (unclassified) out['typeUnclassified'] = true;
  return out;
}
