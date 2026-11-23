// zone-references.util.ts — HÀM THUẦN (không Angular / DOM / import) xử lý kết quả đếm tham chiếu của khu vực: tách phần «ĐANG Sử dụng» (CHILD_ACTIVE, R-02-02-11) khỏi phần «còn tham chiếu đã ngừng» (cảnh báo M4 / M6, R-02-02-13).
// Hai nơi dùng khác nhau (điều phối chốt 2026-11-22 — thống nhất với RoomType / ServiceType):
//   • M4 (hộp Sửa, MỘT khu vực): còn tầng / phòng ĐANG Sử dụng ⇒ KHÔNG hỏi (máy chủ chặn CHILD_ACTIVE dù người dùng xác nhận) ⇒ `maskWhenActive` che dữ liệu khỏi hộp xác nhận lõi, `activeBlockOf` nuôi `g-note`;
//   • M6 (hàng loạt): KHÔNG lọc dòng nào — hộp xác nhận lõi nêu TỔNG số bản ghi + số của TỪNG dòng, dòng còn con đang Sử dụng được GHI CHÚ «sẽ bị chặn» (`bulkLineParams`); máy chủ vẫn chặn CHILD_ACTIVE ở bảng kết quả.
// Mọi thứ lạ (không phải mảng, phần tử không phải đối tượng) được TRẢ NGUYÊN để helper lõi vẫn fail-closed.
// Test: scripts/tests/zone-references.util.test.mjs (nạp bằng typescript.transpileModule — tệp này KHÔNG được import gì).

/** Số tầng / phòng ĐANG Sử dụng còn trỏ tới một khu vực (nuôi `g-note` CHILD_ACTIVE của hộp Sửa). */
export interface ZoneActiveBlock {
  floors: number;
  rooms: number;
}

/**
 * Đọc `activeCount` của một phần tử kết quả đếm: số hữu hạn > 0 ⇒ giá trị đó; vắng / không phải số / âm ⇒ 0 (coi như không có con đang Sử dụng). Tham số: `row` phần tử bất kỳ. Trả về: số ≥ 0.
 */
export function activeCountOf(row: unknown): number {
  if (row === null || typeof row !== 'object') return 0;
  const n = (row as { activeCount?: unknown }).activeCount;
  return typeof n === 'number' && Number.isFinite(n) && n > 0 ? n : 0;
}

/**
 * M4 (CountReferences một khu vực): còn tầng / phòng ĐANG Sử dụng ⇒ trả mảng RỖNG (không có gì để hỏi xác nhận — máy chủ chặn CHILD_ACTIVE, giao diện hiện `g-note`); ngược lại trả NGUYÊN `payload`.
 * Tham số: `payload` phần `data` của phản hồi. Trả về: `[]` khi có con đang Sử dụng; còn lại chính `payload` (kể cả giá trị lạ ⇒ lõi fail-closed).
 */
export function maskWhenActive(payload: unknown): unknown {
  if (!Array.isArray(payload)) return payload;
  return payload.some((row) => activeCountOf(row) > 0) ? [] : payload;
}

/**
 * Số tầng + số phòng ĐANG Sử dụng của một khu vực, cộng theo `tableName` (`Floor` / `Room`). Tham số: `payload` phần `data` của CountReferences. Trả về: `{ floors, rooms }` khi tổng > 0; `null` khi không có
 * (payload không phải mảng, hoặc mọi `activeCount` bằng 0).
 */
export function activeBlockOf(payload: unknown): ZoneActiveBlock | null {
  if (!Array.isArray(payload)) return null;
  let floors = 0;
  let rooms = 0;
  for (const row of payload) {
    const n = activeCountOf(row);
    if (n === 0) continue;
    const table = (row as { tableName?: unknown }).tableName;
    if (table === 'Floor') floors += n;
    else if (table === 'Room') rooms += n;
  }
  return floors + rooms > 0 ? { floors, rooms } : null;
}

/**
 * M6 (CountReferencesBatch): tham số nội suy của MỘT dòng trong hộp xác nhận chung (khoá `zone.confirm.deactivateBulk.line` = «• {{code}} – {{name}}: {{n}}{{note}}»): `code` · `name` · `n` (tổng tầng + phòng đang tham chiếu)
 * và `note` — câu «sẽ bị chặn (còn N tầng / phòng đang Sử dụng)» khi dòng còn con ĐANG Sử dụng (`activeCount` > 0, máy chủ chặn CHILD_ACTIVE dù xác nhận), rỗng khi chỉ còn con đã ngừng.
 * Tham số: `row` dòng kết quả (phần tử bất kỳ); `blockedNote` hàm dựng câu chặn từ số đang Sử dụng (nơi gọi truyền hàm dịch i18n). Trả về: tham số nội suy.
 */
export function bulkLineParams(row: unknown, blockedNote: (active: number) => string): Record<string, unknown> {
  const r = (row ?? {}) as { code?: unknown; name?: unknown; count?: unknown };
  const active = activeCountOf(row);
  return { code: r.code, name: r.name, n: r.count, note: active > 0 ? blockedNote(active) : '' };
}
