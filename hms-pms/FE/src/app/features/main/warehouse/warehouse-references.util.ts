// warehouse-references.util.ts — HÀM THUẦN (không Angular / DOM / import) của màn Danh mục kho: nhận biết Kho chính, dựng chữ «kho xuất của dịch vụ …» (≤ 10 mã), tham số dòng của hộp xác nhận (M4 / M6) và thân gửi đi của Thêm / Sửa.
// Vì sao tách: khung giao diện KHÔNG có khoá cho hành vi theo DỮ LIỆU DÒNG (khoá ô + pill theo Kho chính — decisions.md #18, GAP G3) nên FE tự làm; gom quy tắc vào hàm thuần để có test node (scripts/tests/warehouse-references.util.test.mjs).
//   • Kho chính = kho có Mã `KHO_CHINH` (không phân biệt hoa thường — R-02-16-5, decisions.md #5); DTO KHÔNG có cờ riêng (WarehouseDTO không có IsMain) nên nhận biết bằng Mã; dòng đếm hàng loạt (CountReferencesBatch) có cờ `isMain` của máy chủ.
//   • Dòng bị chặn khi Ngừng sử dụng hàng loạt (M6, decisions.md #10): Kho chính (MAIN_WAREHOUSE_NO_DEACTIVATE) hoặc kho xuất của dịch vụ đang Sử dụng (USED_BY_ACTIVE_SERVICE) — vẫn tính vào tổng, ghi «sẽ bị chặn (…)» ở chính dòng; máy chủ vẫn chặn ở bảng kết quả.
//   • Chặn Ngừng sử dụng ở hộp Sửa (R-02-16-11b, UI-02-16-3): nêu ≤ 10 mã dịch vụ dạng chữ kèm «và N dịch vụ khác», KHÔNG liên kết điều hướng — cùng chữ với câu của máy chủ (WarehouseService.Helpers `UsedByActiveServiceMessage`).
//   • Thân Thêm / Sửa: KHÔNG có `hotelId` (khách sạn do máy chủ suy từ vai trò — A-83); `isActive` luôn là bool THẬT khi gửi Sửa (lệnh Sửa là `bool?` + [Required], thiếu ⇒ máy chủ từ chối thay vì bật lại kho đang ngừng).
// Mọi thứ lạ (không phải mảng / đối tượng / chuỗi) được xử lý an toàn, không ném lỗi. Test: nạp bằng typescript.transpileModule (scripts/tests/_ts-loader.mjs) — tệp này KHÔNG được import gì.

/** Mã dành riêng của Kho chính (R-02-16-5; trùng hằng `Warehouse.MainWarehouseCode` của BE). */
export const MAIN_WAREHOUSE_CODE = 'KHO_CHINH';

/** Số mã dịch vụ tối đa máy chủ trả / giao diện nêu trong câu chặn «kho xuất của dịch vụ» (R-02-16-11b, UI-02-16-3). */
export const MAX_SERVICE_CODES = 10;

/**
 * Mã này có phải Mã của Kho chính không: chuỗi `KHO_CHINH` KHÔNG phân biệt hoa thường (sau khi cắt khoảng trắng đầu / cuối — máy chủ cắt trước khi lưu). Tham số: `code` giá trị bất kỳ (null / không phải chuỗi ⇒ false).
 * Trả về: true khi là Mã Kho chính.
 */
export function isMainWarehouseCode(code: unknown): boolean {
  return typeof code === 'string' && code.trim().toUpperCase() === MAIN_WAREHOUSE_CODE;
}

/**
 * Dòng này có phải Kho chính không: dòng đếm hàng loạt có cờ `isMain === true` (máy chủ báo); dòng lưới / DTO nhận biết bằng `code`. Tham số: `row` phần tử bất kỳ (null / không phải đối tượng ⇒ false).
 * Trả về: true khi là Kho chính.
 */
export function isMainRow(row: unknown): boolean {
  if (row === null || typeof row !== 'object') return false;
  const r = row as { isMain?: unknown; code?: unknown };
  return r.isMain === true || isMainWarehouseCode(r.code);
}

/**
 * Gắn nhãn «Kho mặc định» cho dòng Kho chính của lưới để cột Mã vẽ pill ở sau chữ (`cellName(undefined, { suffixText: { field: 'mainLabel' } })` của lõi — đọc trường chuỗi `mainLabel` TRÊN DÒNG):
 * dòng Kho chính nhận `label`, dòng khác nhận chuỗi rỗng (không vẽ gì). Sửa TẠI CHỖ rồi trả về chính mảng đó. Tham số: `rows` các dòng lưới (không phải mảng ⇒ trả nguyên); `label` chữ đã dịch.
 * Trả về: mảng đã gắn nhãn.
 */
export function withMainLabel<T>(rows: T, label: string): T {
  if (!Array.isArray(rows)) return rows;
  for (const row of rows) {
    if (row !== null && typeof row === 'object') (row as { mainLabel?: string }).mainLabel = isMainRow(row) ? label : '';
  }
  return rows;
}

/**
 * BẢN SAO CÓ CHỦ Ý của `activeCountOf` lõi (`@ui/dialogs/count-confirm/count-confirm`, count-confirm.ts:146) vì tệp thuần này KHÔNG được import gì; test `warehouse-references.util.test.mjs` so khớp hành vi hai bản trên một bảng đầu vào.
 * Đọc `activeCount` của một dòng kết quả đếm: số hữu hạn > 0 ⇒ giá trị đó; vắng / không phải số / âm / null ⇒ 0 (coi như không có dịch vụ đang dùng). Tham số: `row` phần tử bất kỳ. Trả về: số ≥ 0.
 */
export function activeCountOf(row: unknown): number {
  if (row === null || typeof row !== 'object') return 0;
  const n = (row as { activeCount?: unknown }).activeCount;
  return typeof n === 'number' && Number.isFinite(n) && n > 0 ? n : 0;
}

/**
 * M6 — số dịch vụ ĐANG Sử dụng làm cho dòng bị chặn (truyền làm `blockedBy` của helper lõi: > 0 ⇒ helper nối khoá `blockedNote` vào dòng, tổng KHÔNG đổi, hộp vẫn hỏi). Dòng Kho chính trả 0: lý do «Kho chính» đã được
 * nêu riêng bằng `bulkLineParams.mainNote` nên KHÔNG nối thêm câu thứ hai (một dòng một lý do). Tham số: `row` dòng CountReferencesBatch. Trả về: số ≥ 0.
 */
export function bulkBlockedActive(row: unknown): number {
  return isMainRow(row) ? 0 : activeCountOf(row);
}

/**
 * M6 — tham số nội suy của MỘT dòng trong hộp xác nhận chung (khoá `warehouse.confirm.deactivateBulk.line` = «• {{code}} – {{name}}: {{n}}{{mainNote}}»): `code` · `name` · `n` (tổng bản ghi đang tham chiếu; BE có thể trả dòng Kho chính với 0 nhưng
 * helper lõi `readCountResponse` lọc dòng `count = 0` — count-confirm.ts:183, decisions #27 — nên dòng đó không vào hộp) và `mainNote` — câu «sẽ bị chặn (Kho chính …)» khi là Kho chính, rỗng ở dòng khác. Tham số: `row` dòng CountReferencesBatch (phần tử bất kỳ); `mainNote` câu đã dịch. Trả về: tham số nội suy.
 */
export function bulkLineParams(row: unknown, mainNote: string): Record<string, unknown> {
  const r = (row ?? {}) as { code?: unknown; name?: unknown; count?: unknown };
  return { code: r.code, name: r.name, n: r.count, mainNote: isMainRow(row) ? mainNote : '' };
}

/**
 * M4 — tham số của MỘT dòng trong hộp cảnh báo Ngừng sử dụng một kho (khoá `warehouse.confirm.deactivate.line` = «• {{table}}: {{n}}»): `table` nhãn của bảng tham chiếu (qua hàm dịch `labelOf`; bảng chưa có nhãn ⇒ nguyên tên bảng)
 * và `n` số bản ghi. Tham số: `row` dòng CountReferences; `labelOf` hàm tên bảng → nhãn. Trả về: tham số nội suy.
 */
export function referenceLineParams(row: unknown, labelOf: (tableName: string) => string): Record<string, unknown> {
  const r = (row ?? {}) as { tableName?: unknown; count?: unknown };
  const table = typeof r.tableName === 'string' ? r.tableName : '';
  return { table: labelOf(table) || table, n: r.count };
}

/**
 * M3 — vế «3 dịch vụ, 12 giao dịch» của câu chặn Xoá (dev 2026-12-24 chốt review UX S10 / luật 11: nói LOẠI, không nói «bản ghi»): mỗi dòng CountReferences có `count > 0` nêu số + nhãn bảng (qua `labelOf`, chữ thường kiểu Việt);
 * số đi qua hàm `formatCount` do NƠI GỌI truyền vào (hộp Sửa truyền `formatMoneyVi` của PMS, không số lẻ ⇒ «1.234»; hàm này không tự định dạng). Tham số: `rows` dữ liệu CountReferences (không phải mảng ⇒ ''); `labelOf` tên bảng → nhãn; `formatCount` số → chữ. Trả về: chuỗi nối bằng «, » ('' khi không dòng nào > 0).
 */
export function deleteBlockedList(rows: unknown, labelOf: (tableName: string) => string, formatCount: (n: number) => string): string {
  if (!Array.isArray(rows)) return '';
  const parts: string[] = [];
  for (const row of rows) {
    const r = (row ?? {}) as { tableName?: unknown; count?: unknown };
    const n = typeof r.count === 'number' ? r.count : Number(r.count);
    if (!Number.isFinite(n) || n <= 0) continue;
    const table = typeof r.tableName === 'string' ? r.tableName : '';
    parts.push(`${formatCount(n)} ${(labelOf(table) || table).toLocaleLowerCase('vi')}`.trim());
  }
  return parts.join(', ');
}

/** Các dịch vụ ĐANG Sử dụng còn dùng một kho làm kho xuất: tổng số + tối đa 10 mã đầu theo Mã (nuôi câu chặn Ngừng sử dụng). */
export interface ActiveServiceUsage {
  activeCount: number;
  codes: string[];
}

/**
 * Gom số dịch vụ đang Sử dụng + mã của chúng từ các dòng kết quả CountReferences (dòng `Service` mang `activeCount` + `activeCodes`; bảng khác `activeCount` 0 nên không đóng góp). Mã được cắt khoảng trắng, bỏ rỗng / trùng, giữ thứ tự, tối đa
 * `MAX_SERVICE_CODES`. Tham số: `rows` các dòng bị chặn (hoặc payload đếm — không phải mảng ⇒ null). Trả về: `{ activeCount, codes }` khi tổng > 0; `null` khi không có dịch vụ nào đang dùng.
 */
export function activeServiceUsageOf(rows: unknown): ActiveServiceUsage | null {
  if (!Array.isArray(rows)) return null;
  let activeCount = 0;
  const codes: string[] = [];
  for (const row of rows) {
    const n = activeCountOf(row);
    if (n === 0) continue;
    activeCount += n;
    const list = (row as { activeCodes?: unknown }).activeCodes;
    if (!Array.isArray(list)) continue;
    for (const code of list) {
      const text = typeof code === 'string' ? code.trim() : '';
      if (text && !codes.includes(text) && codes.length < MAX_SERVICE_CODES) codes.push(text);
    }
  }
  return activeCount > 0 ? { activeCount, codes } : null;
}

/**
 * Tham số của câu chặn «Kho đang là kho xuất của dịch vụ {{codes}}{{more}}; hãy đổi kho của dịch vụ trước»: `codes` = các mã nối bằng «, » (≤ 10); `more` = chữ «và N dịch vụ khác» (do `moreLabel` dịch, đứng sau một dấu cách) khi
 * số dịch vụ nhiều hơn số mã nêu, rỗng khi nêu đủ. Cùng chữ với câu của máy chủ. Tham số: `usage` kết quả `activeServiceUsageOf`; `moreLabel` hàm số dịch vụ còn lại → chữ đã dịch. Trả về: `{ codes, more }`.
 */
export function usedByActiveServiceParams(usage: ActiveServiceUsage, moreLabel: (n: number) => string): { codes: string; more: string } {
  const rest = usage.activeCount - usage.codes.length;
  return { codes: usage.codes.join(', '), more: rest > 0 ? ' ' + moreLabel(rest) : '' };
}

/**
 * Chọn khoá i18n của câu chặn theo dữ liệu có: có ít nhất một mã ⇒ `note.usedByActiveService` (nêu mã); thiếu mã (máy chủ không trả — không mong đợi) ⇒ `note.usedByActiveServiceCount` (chỉ nêu SỐ dịch vụ) để không hiện câu cụt
 * «dịch vụ ; …». Tham số: `usage` kết quả `activeServiceUsageOf`. Trả về: phần khoá sau `warehouse.` (`note.usedByActiveService` | `note.usedByActiveServiceCount`).
 */
export function usedByActiveServiceKey(usage: ActiveServiceUsage): string {
  return usage.codes.length > 0 ? 'note.usedByActiveService' : 'note.usedByActiveServiceCount';
}

/**
 * Lưu lần này có phải là TẮT một kho đang Sử dụng không (M4 chỉ chạy khi true): bản ghi vừa nạp đang bật (`true`) VÀ giá trị mới là tắt (`false`) — so TƯỜNG MINH với bool thật, giá trị lạ / null ⇒ false (không đoán).
 * Tham số: `previous` Trạng thái đã lưu; `next` Trạng thái trong form. Trả về: true khi chuyển Sử dụng → Ngừng sử dụng.
 */
export function isDeactivation(previous: unknown, next: unknown): boolean {
  return previous === true && next === false;
}

/** Giá trị form Thêm / Sửa kho (ô thuộc form `warehouse-edit`; `getRawValue()` — gồm cả ô đã khoá của Kho chính). */
export interface WarehouseFormValue {
  id?: unknown;
  code?: unknown;
  name?: unknown;
  isActive?: unknown;
}

/** Thân gửi đi của Thêm (POST Create) — KHÔNG có `id` / `hotelId`. */
export interface WarehouseCreatePayload {
  code: string;
  name: string;
  isActive: boolean;
}

/** Thân gửi đi của Sửa (PUT Edit) — `id` + ba ô; `isActive` là bool thật hoặc null (máy chủ từ chối null — không bật lại ngầm). */
export interface WarehouseEditPayload {
  id: number;
  code: string;
  name: string;
  isActive: boolean | null;
}

/** Chuỗi cắt khoảng trắng đầu / cuối (máy chủ cũng cắt — R-02-16-2); null / không phải chuỗi ⇒ ''. Tham số: `v` giá trị ô. Trả về: chuỗi đã cắt. */
export function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Trạng thái ra bool THẬT hoặc null: CHỈ `true` / `false` mới là giá trị, còn lại (null, undefined, chuỗi, số) ⇒ null — KHÔNG mặc định, KHÔNG ép kiểu (bài học Newtonsoft: bool? bắt buộc). Tham số: `v` giá trị ô. Trả về: boolean hoặc null. */
export function boolOrNull(v: unknown): boolean | null {
  return v === true || v === false ? v : null;
}

/**
 * Dựng thân Thêm kho từ giá trị form: Mã / Tên cắt khoảng trắng; Trạng thái bool thật, vắng ⇒ bật (mặc định CHỈ đúng ở lệnh THÊM — R-02-16-10); KHÔNG `id`, KHÔNG `hotelId` (máy chủ gán từ vai trò — A-83).
 * Tham số: `raw` `form.getRawValue()`. Trả về: thân Create.
 */
export function buildCreatePayload(raw: WarehouseFormValue): WarehouseCreatePayload {
  return { code: trimmed(raw?.code), name: trimmed(raw?.name), isActive: boolOrNull(raw?.isActive) ?? true };
}

/**
 * Dựng thân Sửa kho từ giá trị form + Id: Mã / Tên cắt khoảng trắng; Trạng thái bool thật hoặc null TƯỜNG MINH (khoá luôn có mặt — `JSON.stringify` bỏ khoá `undefined`; lệnh Sửa không có mặc định); KHÔNG `hotelId`.
 * Ô đã khoá của Kho chính vẫn nằm trong `getRawValue()` nên Mã `KHO_CHINH` và Trạng thái bật được gửi nguyên. Tham số: `raw` `form.getRawValue()`; `id` Id kho đang sửa. Trả về: thân Edit.
 */
export function buildEditPayload(raw: WarehouseFormValue, id: number): WarehouseEditPayload {
  return { id, code: trimmed(raw?.code), name: trimmed(raw?.name), isActive: boolOrNull(raw?.isActive) };
}
