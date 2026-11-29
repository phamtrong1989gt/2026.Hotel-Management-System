// room-blocks.util.ts — HÀM THUẦN của hai khối con trong hộp Sửa phòng (Phòng thông nhau · Ghi chú nâng cao): đọc / làm sạch phản hồi GetByRoom, dựng thân lệnh Thêm, nhãn «Mã – Tên» của ghi chú, bộ nạp ô chọn ghi chú theo khách sạn (A-97).
// KHÔNG import Angular / @core / @ui (nạp được vào `node --test`): scripts/tests/room.util.test.mjs.

import type { CreateRoomAdvancedNotePayload, CreateRoomConnectionPayload, RoomAdvancedNoteDTO, RoomConnectionDTO } from './room-blocks.model';

/** Số NGUYÊN DƯƠNG (Id) từ giá trị thô (số hoặc chuỗi số); rỗng / 0 / âm / lẻ / chữ ⇒ null. Tham số: `v`. Trả về: Id hoặc null. */
export function idOrNull(v: unknown): number | null {
  const n = typeof v === 'number' ? v : typeof v === 'string' && v.trim() !== '' ? Number(v) : NaN;
  return Number.isInteger(n) && n > 0 ? n : null;
}

/** Chữ của trường phản hồi: chuỗi ⇒ chính nó, còn lại ⇒ ''. Tham số: `v`. Trả về: chuỗi. */
function textOf(v: unknown): string {
  return typeof v === 'string' ? v : '';
}

/** Đọc danh sách phòng thông nhau từ phần `data` của GetByRoom: chỉ giữ phần tử có `roomId` và `otherRoomId` nguyên dương; chữ thiếu ⇒ ''; `otherStatus` phải là đúng `true` mới là «đang Sử dụng». Không phải mảng ⇒ rỗng. Tham số: `payload`. Trả về: danh sách đã làm sạch. */
export function connectionRowsOf(payload: unknown): RoomConnectionDTO[] {
  if (!Array.isArray(payload)) return [];
  const out: RoomConnectionDTO[] = [];
  for (const item of payload) {
    if (item === null || typeof item !== 'object') continue;
    const r = item as Record<string, unknown>;
    const roomId = idOrNull(r['roomId']);
    const otherRoomId = idOrNull(r['otherRoomId']);
    if (roomId === null || otherRoomId === null) continue;
    out.push({ roomId, otherRoomId, code: textOf(r['code']), zoneName: textOf(r['zoneName']), floorName: textOf(r['floorName']), roomTypeName: textOf(r['roomTypeName']), otherStatus: r['otherStatus'] === true });
  }
  return out;
}

/** Đọc danh sách ghi chú đã gắn từ phần `data` của GetByRoom: chỉ giữ phần tử có `roomId` và `advancedNoteId` nguyên dương; `type` số hoặc null (trống = Chưa phân loại); `status` đúng `true` mới là Sử dụng. Không phải mảng ⇒ rỗng. Tham số: `payload`. Trả về: danh sách đã làm sạch. */
export function noteRowsOf(payload: unknown): RoomAdvancedNoteDTO[] {
  if (!Array.isArray(payload)) return [];
  const out: RoomAdvancedNoteDTO[] = [];
  for (const item of payload) {
    if (item === null || typeof item !== 'object') continue;
    const r = item as Record<string, unknown>;
    const roomId = idOrNull(r['roomId']);
    const advancedNoteId = idOrNull(r['advancedNoteId']);
    if (roomId === null || advancedNoteId === null) continue;
    const type = typeof r['type'] === 'number' && Number.isFinite(r['type']) ? (r['type'] as number) : null;
    out.push({ roomId, advancedNoteId, code: textOf(r['code']), name: textOf(r['name']), type, status: r['status'] === true });
  }
  return out;
}

/** Thân lệnh Thêm phòng thông nhau: phòng đang mở + phòng được chọn (số hoặc null — BE từ chối, không âm thầm 0). Tham số: `roomId`; `connectedRoomId`. Trả về: thân lệnh. */
export function buildConnectionPayload(roomId: unknown, connectedRoomId: unknown): CreateRoomConnectionPayload {
  return { roomId: idOrNull(roomId), connectedRoomId: idOrNull(connectedRoomId) };
}

/** Thân lệnh Gắn ghi chú: phòng đang mở + nhãn được chọn (số hoặc null). Tham số: `roomId`; `advancedNoteId`. Trả về: thân lệnh. */
export function buildNotePayload(roomId: unknown, advancedNoteId: unknown): CreateRoomAdvancedNotePayload {
  return { roomId: idOrNull(roomId), advancedNoteId: idOrNull(advancedNoteId) };
}

// ── Ô CHỌN GHI CHÚ THEO KHÁCH SẠN (A-97): hộp Gắn một ghi chú + hộp Gán hàng loạt ──

/** Đổi ngữ cảnh nào buộc nạp lại ghi chú của ô chọn (không nằm trong categoryData nên lõi không tự thay): `account` (làm mới tài khoản / quyền) hoặc `catalog` do người dùng bấm «Tải lại tất cả» (`manual`). Tham số: `change`. Trả về: có phải nạp lại. */
export function reloadsRoomNotes(change: { kind: string; manual?: boolean }): boolean {
  return change.kind === 'account' || (change.kind === 'catalog' && change.manual === true);
}

/** Bộ nạp ghi chú của ô chọn: `load` chỉ gọi mạng khi chưa nạp / lần trước lỗi; `reset` bỏ danh sách và vô hiệu lượt đang bay. */
export interface RoomNoteLoader { load(): void; reset(): void; }

/**
 * Dựng bộ nạp CHỈ NHẬN kết quả của lượt mới nhất (số thứ tự lượt): phản hồi muộn (vd của khách sạn trước khi làm mới tài khoản) bị bỏ.
 * Tham số: `fetch` gọi API rồi gọi `done` (null = không tải được); `apply` nhận danh sách để hiện (`failed` = lượt mới nhất lỗi ⇒ lượt `load` sau nạp lại). Trả về: bộ nạp. Tác dụng phụ: chỉ qua `fetch` / `apply`.
 */
export function createRoomNoteLoader<T>(
  fetch: (done: (options: T[] | null) => void) => unknown,
  apply: (options: T[], failed: boolean) => void,
): RoomNoteLoader {
  let turn = 0;
  let loaded = false;
  return {
    load() {
      if (loaded) return;
      loaded = true;
      const mine = ++turn;
      apply([], false);
      fetch((options) => {
        if (mine !== turn) return;   // phản hồi muộn
        if (options === null) loaded = false;
        apply(options ?? [], options === null);
      });
    },
    reset() {
      turn++;
      loaded = false;
      apply([], false);
    },
  };
}

/**
 * Phản ứng của hộp chọn ghi chú khi ngữ cảnh đổi. `account` ⇒ BỎ ghi chú đang chọn (có thể là ghi chú của khách sạn cũ). Đổi ngữ cảnh cần nạp lại ⇒ `reset` bộ nạp («Tải lại tất cả» giữ lựa chọn — máy chủ kiểm lại khi ghi).
 * Tham số: `change`; `clearSelection` xoá giá trị ô chọn; `loader` bộ nạp của hộp. Trả về: true khi bên gọi phải nạp lại.
 */
export function applyRoomNoteContext(change: { kind: string; manual?: boolean }, clearSelection: () => void, loader: Pick<RoomNoteLoader, 'reset'>): boolean {
  if (!reloadsRoomNotes(change)) return false;
  if (change.kind === 'account') clearSelection();
  loader.reset();
  return true;
}

/** Nhãn hiển thị «Mã – Tên» của một ghi chú (hoặc chỉ Mã khi Tên trống) dùng trong câu xác nhận gỡ. Tham số: `row` ghi chú. Trả về: chữ. */
export function noteLabelOf(row: { code?: unknown; name?: unknown }): string {
  const code = textOf(row.code);
  const name = textOf(row.name);
  return code && name ? `${code} – ${name}` : code || name;
}
