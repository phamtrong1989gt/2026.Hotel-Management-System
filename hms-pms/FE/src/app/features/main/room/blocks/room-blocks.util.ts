// room-blocks.util.ts — HÀM THUẦN của hai khối con trong hộp Sửa phòng (Phòng thông nhau · Ghi chú nâng cao): đọc / làm sạch phản hồi GetByRoom, dựng thân lệnh Thêm, nhãn «Mã – Tên» của ghi chú,
// và phần DÙNG CHUNG của mọi ô chọn theo khách sạn (A-97) — bộ nạp theo SỐ LƯỢT `createTurnLoader` + phản ứng đổi ngữ cảnh `applyPickContext` / `pickContextEffect`; dùng ở hộp chọn phòng thông nhau,
// hộp chọn ghi chú và hộp Gán ghi chú hàng loạt (`bulk/room-bulk.component.ts`).
// KHÔNG import Angular / @core / @ui (nạp được vào `node --test`): scripts/tests/room-note-options.test.mjs · room-connection-pick.test.mjs · room-block.util.test.mjs.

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

// ── Ô CHỌN THEO KHÁCH SẠN (A-97), DÙNG CHUNG: hộp chọn phòng thông nhau · hộp Gắn một ghi chú · hộp Gán ghi chú hàng loạt ──

/** Đổi ngữ cảnh nào buộc nạp lại danh sách của ô chọn (phòng / ghi chú — không nằm trong categoryData nên lõi không tự thay): `account` (làm mới tài khoản / quyền) hoặc `catalog` do người dùng bấm «Tải lại tất cả» (`manual`). Tham số: `change`. Trả về: có phải nạp lại. */
export function reloadsPickList(change: { kind: string; manual?: boolean }): boolean {
  return change.kind === 'account' || (change.kind === 'catalog' && change.manual === true);
}

/** Bộ nạp danh sách của ô chọn: `load` chỉ gọi mạng khi chưa nạp / lần trước lỗi; `reset` bỏ danh sách và vô hiệu lượt đang bay. */
export interface TurnLoader { load(): void; reset(): void; }

/**
 * Dựng bộ nạp CHỈ NHẬN kết quả của lượt mới nhất (số thứ tự lượt): phản hồi muộn (vd của khách sạn trước khi làm mới tài khoản) bị bỏ.
 * Tham số: `fetch` gọi API rồi gọi `done` (null = không tải được); `apply` nhận danh sách để hiện (`failed` = lượt mới nhất lỗi ⇒ lượt `load` sau nạp lại). Trả về: bộ nạp. Tác dụng phụ: chỉ qua `fetch` / `apply`.
 */
export function createTurnLoader<T>(
  fetch: (done: (options: T[] | null) => void) => unknown,
  apply: (options: T[], failed: boolean) => void,
): TurnLoader {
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
 * Phản ứng của ô chọn khi ngữ cảnh đổi — dùng ở hộp Gán ghi chú hàng loạt (khoá «đổi khách sạn» của hộp đó do `roomContextEffect` lo). `account` ⇒ BỎ mục đang chọn (có thể là mục của khách sạn cũ). Đổi ngữ cảnh cần nạp lại ⇒ `reset` bộ nạp («Tải lại tất cả» giữ lựa chọn — máy chủ kiểm lại khi ghi).
 * Tham số: `change`; `clearSelection` xoá giá trị ô chọn; `loader` bộ nạp của hộp. Trả về: true khi bên gọi phải nạp lại.
 */
export function applyPickContext(change: { kind: string; manual?: boolean }, clearSelection: () => void, loader: Pick<TurnLoader, 'reset'>): boolean {
  if (!reloadsPickList(change)) return false;
  if (change.kind === 'account') clearSelection();
  loader.reset();
  return true;
}

/**
 * Phản ứng của HỘP CHỌN gắn với MỘT phòng (hộp chọn phòng thông nhau · hộp Gắn một ghi chú) khi ngữ cảnh đổi lúc hộp đang mở (lessons #25; review lại đợt 2 Lô 5):
 * `account` + khách sạn KHÁC lúc mở ⇒ `lock` (khoá hộp + báo `room.blocks.hotelChanged`; phòng đang mở thuộc khách sạn cũ, không nạp lại); `account` CÙNG khách sạn ⇒ `none` (GIỮ lựa chọn);
 * «Tải lại tất cả» (`catalog` + `manual`) ⇒ `reload` (giữ lựa chọn, nạp lại danh sách — máy chủ kiểm lại khi ghi); còn lại ⇒ `none`.
 * Tham số: `change`; `sameHotel` kết quả `sameHotel(đơn vị lúc mở, đơn vị hiện tại)` của bên gọi. Trả về: việc bên gọi phải làm.
 */
export function pickContextEffect(change: { kind: string; manual?: boolean }, sameHotel: boolean): 'lock' | 'reload' | 'none' {
  if (change.kind === 'account') return sameHotel ? 'none' : 'lock';
  return reloadsPickList(change) ? 'reload' : 'none';
}

/**
 * Khoá i18n của câu hiện trong khối con (Phòng thông nhau / Ghi chú nâng cao) khi khối bị KHOÁ: đã đổi khách sạn ⇒ `room.blocks.hotelChanged` (đóng hộp, mở lại từ danh sách);
 * còn lại (đang THÊM phòng, chưa có Id) ⇒ `room.blocks.saveFirst`. Đổi khách sạn được ưu tiên vì khi đó Lưu cũng bị chặn — câu «Lưu phòng trước…» sẽ dẫn sai.
 * Tham số: `hotelChanged` hộp Sửa đã thấy đổi khách sạn. Trả về: khoá i18n.
 */
export function blockLockKey(hotelChanged: boolean): 'room.blocks.hotelChanged' | 'room.blocks.saveFirst' {
  return hotelChanged ? 'room.blocks.hotelChanged' : 'room.blocks.saveFirst';
}

// ── TRẠNG THÁI MỞ / KHOÁ CỦA HAI KHỐI CON — dùng chung khối Phòng thông nhau · Ghi chú nâng cao (A-145: kiểm lại SAU MỖI await, không tải lại khi khối đã khoá) ──

/** Trạng thái khối con mà các bước gửi / tải lại cần đọc LẠI ở thời điểm gọi (signal hiện hành, không chụp trước `await`). */
export interface BlockState { canView: boolean; disabled: boolean; roomId: number | null; }

/**
 * Hàm làm gì: khối con còn được GỌI MẠNG không — có quyền xem, KHÔNG bị khoá (đang Thêm phòng / hộp Sửa đã thấy đổi khách sạn) và có Id phòng. Dùng ở effect nạp lưới, `reload()` và sau mỗi `await`.
 * Tham số: `state` trạng thái hiện hành. Trả về: true khi được gọi. Không tác dụng phụ.
 */
export function blockActive(state: BlockState): boolean {
  return state.canView && !state.disabled && state.roomId !== null;
}

/** Việc có tác dụng phụ của lượt «Gỡ một dòng» trong khối con (màn cấp: hộp xác nhận, gọi API, toast, cờ bận, tải lại lưới). */
export interface BlockRemoveDeps<R> {
  /** Mở hộp xác nhận; true = người dùng Xác nhận. */
  confirm: () => Promise<boolean>;
  /** Trạng thái HIỆN HÀNH của khối (đọc lại sau mỗi `await`). */
  state: () => BlockState;
  /** Gọi API gỡ. */
  send: () => Promise<R>;
  /** Báo kết quả máy chủ (toast). */
  report: (response: R) => void;
  /** Khối đã khoá trong lúc hộp xác nhận mở ⇒ báo câu khoá, KHÔNG gửi. */
  locked: () => void;
  /** Bật / tắt cờ bận. */
  setBusy: (busy: boolean) => void;
  /** Tải lại lưới. */
  reload: () => void;
}

/**
 * Hàm làm gì: lượt «Gỡ một dòng» của khối con có kiểm lại sau MỖI `await` (lessons #25, A-145): người dùng Từ chối ⇒ `cancelled`; khối đã KHOÁ (đổi khách sạn) trong lúc hộp xác nhận mở ⇒ `locked`, không gửi;
 * còn lại gửi, báo kết quả (lỗi mạng ⇒ `failed`, interceptor chung đã báo) rồi CHỈ tải lại lưới khi khối vẫn mở. Tham số: `deps`. Trả về: kết quả lượt. Tác dụng phụ: qua `deps`.
 */
export async function removeFromBlock<R>(deps: BlockRemoveDeps<R>): Promise<'cancelled' | 'locked' | 'sent' | 'failed'> {
  if (!(await deps.confirm())) return 'cancelled';
  if (!blockActive(deps.state())) { deps.locked(); return 'locked'; }
  deps.setBusy(true);
  let outcome: 'sent' | 'failed' = 'sent';
  try {
    const response = await deps.send();
    deps.report(response);
  } catch {
    outcome = 'failed';
  } finally {
    deps.setBusy(false);
    if (blockActive(deps.state())) deps.reload();
  }
  return outcome;
}

/** Nhãn hiển thị «Mã – Tên» của một ghi chú (hoặc chỉ Mã khi Tên trống) dùng trong câu xác nhận gỡ. Tham số: `row` ghi chú. Trả về: chữ. */
export function noteLabelOf(row: { code?: unknown; name?: unknown }): string {
  const code = textOf(row.code);
  const name = textOf(row.name);
  return code && name ? `${code} – ${name}` : code || name;
}
