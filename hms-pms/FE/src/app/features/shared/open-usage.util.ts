// open-usage.util.ts — số bản ghi thuộc việc ĐANG MỞ (đơn Booked / In-house, khiếu nại chưa xong…) trong kết quả đếm tham chiếu của danh mục, cho hộp cảnh báo «Ngừng sử dụng» (A-241).
// Hàm THUẦN, không Angular: công cụ «đếm rồi xác nhận» là của lõi (`createCountConfirm` / `createGuardedBulkConfirm`), tệp này chỉ đọc thêm trường `openCount` máy chủ trả.

/** Phần của một dòng đếm mà tệp này đọc: `openCount` nằm TRONG `count`. */
export interface OpenUsageRow {
  count?: number | null;
  openCount?: number | null;
}

/** Số bản ghi đang mở của một dòng đếm. Tham số: `row`. Trả về: số nguyên > 0, hoặc 0 khi vắng / sai kiểu. */
export function openCountOf(row: unknown): number {
  const n = (row as OpenUsageRow | null | undefined)?.openCount;
  return typeof n === 'number' && Number.isFinite(n) && n > 0 ? n : 0;
}

/**
 * Phần chữ nối sau số tổng của một dòng: «, trong đó 3 đơn đang mở»; không có việc đang mở ⇒ '' (dòng giữ như cũ).
 * Tham số: `t` hàm dịch; `key` khoá i18n nhận `{{n}}`; `row` dòng đếm.
 */
export function openNote(t: (key: string, params?: object) => string, key: string, row: unknown): string {
  const n = openCountOf(row);
  return n > 0 ? t(key, { n }) : '';
}

/**
 * Đổi phản hồi đếm sang CHỈ tính việc đang mở (`count` = `openCount`) để công cụ của lõi chỉ hỏi khi còn việc đang mở — dùng cho Đối tác, Nhóm đối tác.
 * Dòng thiếu `openCount` ⇒ `count` vắng ⇒ lõi coi là KHÔNG đếm được và không ghi (fail-closed); phong bì lỗi giữ nguyên. Không sửa đầu vào.
 */
export function onlyOpenUsage<R extends { data?: unknown }>(res: R): R {
  if (!Array.isArray(res?.data)) return res;
  return { ...res, data: res.data.map((row: OpenUsageRow) => ({ ...row, count: row?.openCount })) };
}
