// room.util.ts — HÀM THUẦN (không Angular / DOM; chỉ import TƯƠNG ĐỐI hằng + kiểu của room.model.ts) của màn Phòng:
//   (1) dựng thân lệnh Thêm / Sửa từ giá trị form — Sửa gửi ĐỦ trường kể cả `confirmWarnings` (lessons #13); Khu vực · Tầng · Loại phòng ĐỔI ĐƯỢC khi sửa (R-02-05-9, KHÁC Floor.ZoneId bất biến);
//   (2) ĐIỀN SẴN Thứ tự THEO TẦNG (GetNextOrder, R-02-05-8): đọc phản hồi + quyết định có điền được không (chỉ khi người dùng CHƯA gõ / xoá ô Thứ tự, và tầng đang chọn vẫn là tầng đã hỏi);
//   (3) đổi Khu vực ⇒ XOÁ lựa chọn Tầng (decisions #11 / #18); URL ô lọc Tầng của lưới kèm khu vực đang lọc (SearchFloors rỗng nếu thiếu ZoneId);
//   (4) cổng GATE-08 (CheckGate): loại thay đổi của một lần Sửa, gom kết quả nhiều lần kiểm, đếm Hợp lệ / Cảnh báo / Chặn, câu tóm tắt cảnh báo cho hộp xác nhận «Vẫn lưu» / hàng loạt;
//   (5) Tạo theo dải: thân lệnh, kiểm miền, «mã đầu · mã cuối» tính tức thì, lọc + phân trang 100 dòng cho bảng Xem trước / Kết quả;
//   (6) thân lệnh hàng loạt «nhập MỘT giá trị» (Đổi loại phòng / Gán ghi chú) và khoá quyền của hai controller con (RoomConnection / RoomAdvancedNote).
//   (7) `roomContextEffect`: việc hộp hàng loạt / Tạo theo dải làm khi ngữ cảnh đổi (đổi khách sạn ⇒ chặn lệnh ghi, bỏ lựa chọn, nạp lại danh sách tra cứu).
// Test: scripts/tests/room.util.test.mjs (nạp bằng typescript.transpileModule; loader đi theo import tương đối — tệp này KHÔNG được import Angular / @core / @ui; hàm thuần dùng chung `features/shared/catalog-edit-stamp.util.ts` cũng là tệp thuần).

import {
  ROOM_ALL_STATES_PARAM, ROOM_BATCH_MAX, ROOM_FLOOR_FILTER_API, ROOM_GATE_KIND, ROOM_GATE_VERDICT, ROOM_ORDER_MAX, ROOM_ORDER_MIN, ROOM_RANGE_LIMITS, ROOM_RANGE_PAGE_SIZE,
  type RoomCreatePayload, type RoomEditPayload, type RoomGateItemDTO, type RoomGateKind, type RoomRangeItemDTO, type RoomRangePayload, type RoomRangeResultDTO, type RoomReferenceCountDTO,
} from './room.model';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';

/** Các đầu vào quyết định có điền Thứ tự vừa tính được vào ô hay không (xem `canApplyNextOrder`). */
export interface NextOrderApplyInput {
  /** Tầng mà lần gọi GetNextOrder này đã hỏi. */
  requestedFloorId: number | null;
  /** Giá trị HIỆN TẠI của ô Tầng trong form (số, chuỗi số, hoặc rỗng). */
  currentFloorId: unknown;
  /** Người dùng đã gõ / xoá ô Thứ tự — CHỈ `dirty` của ô (KHÔNG `touched`). Giá trị do MÁY điền (`setValue`) không làm ô dirty nên không tính. */
  orderTouchedByUser: boolean;
}

/** Số hữu hạn từ giá trị thô của ô số (`number` hoặc chuỗi số); mọi thứ khác (rỗng, NaN, chuỗi chữ) ⇒ null. Tham số: `v` giá trị bất kỳ. Trả về: số hoặc null. */
export function toNumberOrNull(v: unknown): number | null {
  if (typeof v === 'number') return Number.isFinite(v) ? v : null;
  if (typeof v === 'string' && v.trim() !== '') {
    const n = Number(v);
    return Number.isFinite(n) ? n : null;
  }
  return null;
}

/** Cắt khoảng trắng đầu / cuối của chuỗi (BE cũng cắt, R-02-05-2); giá trị không phải chuỗi ⇒ ''. Tham số: `v` giá trị bất kỳ. Trả về: chuỗi đã cắt. */
export function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Số NGUYÊN DƯƠNG (Id) từ giá trị thô: `number` hoặc chuỗi số nguyên > 0 ⇒ số đó; rỗng / 0 / âm / số lẻ / chữ / giá trị lạ ⇒ null. Tham số: `v` giá trị bất kỳ. Trả về: Id hoặc null. */
export function positiveIntOrNull(v: unknown): number | null {
  const n = toNumberOrNull(v);
  return n !== null && Number.isInteger(n) && n > 0 ? n : null;
}

/** Cờ bool THẬT từ giá trị thô: chỉ `true` / `false` mới là giá trị, còn lại ⇒ null (KHÔNG mặc định `false` — lệnh BE dùng `bool?` + `[Required]`, lessons #13). Tham số: `v`. Trả về: boolean hoặc null. */
export function boolOrNull(v: unknown): boolean | null {
  return v === true || v === false ? v : null;
}

/**
 * Thân lệnh THÊM từ `form.getRawValue()`: chỉ lấy đúng các khoá của CreateRoomCommand (không HotelId — A-83; không cột buồng phòng — R-02-05-7). Ba khoá ngoại và Thứ tự là số hoặc null khi trống
 * (máy chủ từ chối dưới đúng ô, KHÔNG âm thầm 0); Mã đã cắt khoảng trắng. Tham số: `raw` giá trị thô của form. Trả về: thân lệnh.
 */
export function buildCreatePayload(raw: Record<string, unknown>): RoomCreatePayload {
  return {
    zoneId: positiveIntOrNull(raw['zoneId']),
    floorId: positiveIntOrNull(raw['floorId']),
    roomTypeId: positiveIntOrNull(raw['roomTypeId']),
    code: trimmed(raw['code']),
    order: toNumberOrNull(raw['order']),
  };   // KHÔNG gửi status: phòng mới LUÔN Sử dụng (R-02-05-7, decisions #29) — phòng Ngừng chỉ có qua Sửa / hàng loạt
}

/**
 * Thân lệnh SỬA từ `form.getRawValue()`: ĐỦ mọi trường của EditRoomCommand — `id`, ba khoá ngoại (đổi được), `code`, `order`, `status` (bool THẬT hoặc null, không mặc định) và `confirmWarnings`
 * (`true` CHỈ sau khi người dùng bấm «Vẫn lưu» ở hộp cảnh báo, còn lại `false` TƯỜNG MINH — lessons #13: client bỏ trường ⇒ lặng lẽ đổi giá trị). Tham số: `raw` giá trị thô của form (`id` trong form);
 * `confirmWarnings` người dùng đã xác nhận cảnh báo mềm chưa. Trả về: thân lệnh.
 */
export function buildEditPayload(raw: Record<string, unknown>, confirmWarnings: boolean): RoomEditPayload {
  return {
    id: positiveIntOrNull(raw['id']),
    zoneId: positiveIntOrNull(raw['zoneId']),
    floorId: positiveIntOrNull(raw['floorId']),
    roomTypeId: positiveIntOrNull(raw['roomTypeId']),
    code: trimmed(raw['code']),
    order: toNumberOrNull(raw['order']),
    status: boolOrNull(raw['status']),
    confirmWarnings: confirmWarnings === true,
  };
}

/**
 * Đọc Thứ tự điền sẵn từ phần `data` của GetNextOrder (`{ order }`): chỉ nhận số NGUYÊN trong miền 0–9999; phản hồi lạ (không phải đối tượng, thiếu `order`, ngoài miền, số lẻ) ⇒ null
 * (ô Thứ tự để trống cho người dùng nhập — KHÔNG đoán). Tham số: `payload` phần `data` của phản hồi. Trả về: số hoặc null.
 */
export function nextOrderOf(payload: unknown): number | null {
  if (payload === null || typeof payload !== 'object' || Array.isArray(payload)) return null;
  const n = toNumberOrNull((payload as { order?: unknown }).order);
  return n !== null && Number.isInteger(n) && n >= ROOM_ORDER_MIN && n <= ROOM_ORDER_MAX ? n : null;
}

/**
 * Có được ĐIỀN Thứ tự vừa tính vào ô không (R-02-05-8): CHỈ khi (1) người dùng CHƯA gõ / xoá ô Thứ tự (xoá trắng ⇒ Lưu khoá và KHÔNG điền lại; giá trị do máy điền không làm ô dirty nên đổi tầng vẫn tính lại được);
 * (2) có tầng đã hỏi; (3) tầng đang chọn vẫn là tầng đã hỏi (đổi tầng nhanh: phản hồi của tầng cũ về muộn bị bỏ). Tham số: xem `NextOrderApplyInput`. Trả về: true khi được điền.
 */
export function canApplyNextOrder(input: NextOrderApplyInput): boolean {
  if (input.orderTouchedByUser) return false;
  if (input.requestedFloorId === null) return false;
  return positiveIntOrNull(input.currentFloorId) === input.requestedFloorId;
}

/**
 * Tầng sau khi người dùng ĐỔI Khu vực (decisions #11 / #18): khu vực đổi sang giá trị KHÁC ⇒ xoá lựa chọn Tầng (null — tầng cũ thuộc khu vực cũ, máy chủ sẽ báo «Tầng không thuộc khu vực đã chọn»);
 * khu vực không đổi ⇒ giữ nguyên tầng. Tham số: `prevZoneId` khu vực trước đó; `nextZoneId` khu vực vừa chọn; `floorId` tầng hiện có. Trả về: Id tầng giữ lại hoặc null.
 */
export function floorAfterZoneChange(prevZoneId: unknown, nextZoneId: unknown, floorId: unknown): number | null {
  const prev = positiveIntOrNull(prevZoneId);
  const next = positiveIntOrNull(nextZoneId);
  if (prev === next) return positiveIntOrNull(floorId);
  return null;
}

/** Id khu vực mà bộ lọc của lưới đang lọc ĐÚNG MỘT: số / chuỗi số nguyên dương ⇒ Id đó; mảng đúng một phần tử ⇒ phần tử đó; rỗng / nhiều hơn một / giá trị lạ ⇒ null. Tham số: `value` giá trị tham số `zoneId`. Trả về: Id hoặc null. */
export function zoneIdFromFilter(value: unknown): number | null {
  if (Array.isArray(value)) return value.length === 1 ? positiveIntOrNull(value[0]) : null;
  return positiveIntOrNull(value);
}

/**
 * Địa chỉ ô LỌC Tầng ở tiêu đề cột: SearchFloors chỉ trả tầng của MỘT khu vực (thiếu ZoneId ⇒ rỗng, api.yaml) nên khi lưới đang lọc đúng một khu vực thì ghép `?zoneId=` vào địa chỉ (HttpClient nối thêm `&key=`);
 * chưa lọc khu vực ⇒ địa chỉ trần. Tham số: `zoneFilter` giá trị tham số `zoneId` của lưới. Trả về: địa chỉ tương đối.
 */
export function floorFilterApi(zoneFilter: unknown): string {
  const zoneId = zoneIdFromFilter(zoneFilter);
  return zoneId === null ? ROOM_FLOOR_FILTER_API : `${ROOM_FLOOR_FILTER_API}?zoneId=${zoneId}&${ROOM_ALL_STATES_PARAM}`;   // ô lọc: cả tầng đã Ngừng sử dụng
}

/** Đọc danh sách mục rút gọn (khu vực / tầng / loại phòng / ghi chú) từ phần `data` của API tìm: chỉ giữ phần tử là đối tượng có `id` nguyên dương; `displayName` thiếu ⇒ «Mã - Tên». Không phải mảng ⇒ rỗng. Tham số: `payload`. Trả về: danh sách đã làm sạch. */
export function optionsOf<T extends { id: number; code: string; name: string; displayName: string }>(payload: unknown): T[] {
  if (!Array.isArray(payload)) return [];
  const out: T[] = [];
  for (const item of payload) {
    if (item === null || typeof item !== 'object') continue;
    const row = item as { id?: unknown; code?: unknown; name?: unknown; displayName?: unknown };
    const id = positiveIntOrNull(row.id);
    if (id === null) continue;
    const code = typeof row.code === 'string' ? row.code : '';
    const name = typeof row.name === 'string' ? row.name : '';
    const displayName = typeof row.displayName === 'string' && row.displayName.trim() !== '' ? row.displayName : `${code} - ${name}`;
    out.push({ ...(item as object), id, code, name, displayName } as T);
  }
  return out;
}

/** Ba ô chọn của hộp Phòng mà «Lưu và thêm mới» nhớ lại (Khu vực · Tầng · Loại phòng). */
export type PickedField = 'zoneId' | 'floorId' | 'roomTypeId';

/**
 * Nhãn «Mã - Tên» của mục có Id `value` trong `items` — danh sách ĐANG HIỆN của ô chọn lúc người dùng chọn (kết quả tìm gần nhất, đã gồm mục vừa chọn). Cùng luật chọn chữ với ô chọn của lõi (`displayName` → `fullName` → `name`).
 * Dùng để nhớ nhãn mục chọn bằng tìm kiếm (có thể nằm ngoài 20 mục đầu của danh sách ban đầu) rồi đưa vào `[selectedLabel]` khi hộp chọn lại nó sau «Lưu và thêm mới». Tham số: `items` danh sách đang hiện; `value` Id đã chọn.
 * Trả về: nhãn, hoặc null khi không thấy mục / mục không có chữ.
 */
export function pickedLabelOf(items: unknown, value: unknown): string | null {
  const id = positiveIntOrNull(value);
  if (id === null || !Array.isArray(items)) return null;
  const hit = items.find((x) => x !== null && typeof x === 'object' && positiveIntOrNull((x as { id?: unknown }).id) === id) as { displayName?: unknown; fullName?: unknown; name?: unknown } | undefined;
  if (!hit) return null;
  const label = [hit.displayName, hit.fullName, hit.name].find((t): t is string => typeof t === 'string' && t.trim() !== '');
  return label ?? null;
}

/** Lần Lưu này có phải ĐANG tắt Trạng thái không (bật → tắt): giá trị đã LƯU là bật (đúng `true`) VÀ giá trị mới là tắt (đúng `false`); giá trị lạ ⇒ false. Tham số: `saved` Trạng thái đã lưu; `next` Trạng thái trong form. */
export function isDeactivating(saved: unknown, next: unknown): boolean {
  return saved === true && next === false;
}

/** Lần Lưu này có ĐỔI Loại phòng không: cả hai là Id hợp lệ và khác nhau (giá trị lạ / trống ⇒ false: máy chủ vẫn là nơi kiểm thật). Tham số: `saved` Loại phòng đã lưu; `next` Loại phòng trong form. */
export function isRoomTypeChanged(saved: unknown, next: unknown): boolean {
  const a = positiveIntOrNull(saved);
  const b = positiveIntOrNull(next);
  return a !== null && b !== null && a !== b;
}

/**
 * Các loại thay đổi mà cổng GATE-08 phải kiểm cho MỘT lần Sửa (R-02-05-10/11): đổi loại phòng ⇒ ChangeRoomType; tắt Trạng thái ⇒ Deactivate; cả hai ⇒ cả hai (theo thứ tự đó); không đổi gì ⇒ rỗng (bật lại KHÔNG qua cổng — R-02-05-12).
 * Tham số: `saved` bản ghi đã lưu (`roomTypeId`, `status`); `next` giá trị trong form. Trả về: danh sách loại cần kiểm.
 */
export function gateKindsOf(saved: { roomTypeId?: unknown; status?: unknown } | null | undefined, next: { roomTypeId?: unknown; status?: unknown }): RoomGateKind[] {
  const kinds: RoomGateKind[] = [];
  if (isRoomTypeChanged(saved?.roomTypeId, next.roomTypeId)) kinds.push(ROOM_GATE_KIND.ChangeRoomType);
  if (isDeactivating(saved?.status, next.status)) kinds.push(ROOM_GATE_KIND.Deactivate);
  return kinds;
}

/** Đọc danh sách kết quả cổng từ phần `data` của CheckGate: chỉ giữ phần tử có `roomId` nguyên dương và `verdict` 0 / 1 / 2; `message` / `code` thiếu ⇒ ''. Không phải mảng ⇒ rỗng. Tham số: `payload`. Trả về: danh sách đã làm sạch. */
export function gateItemsOf(payload: unknown): RoomGateItemDTO[] {
  if (!Array.isArray(payload)) return [];
  const out: RoomGateItemDTO[] = [];
  for (const item of payload) {
    if (item === null || typeof item !== 'object') continue;
    const row = item as { roomId?: unknown; code?: unknown; verdict?: unknown; message?: unknown };
    const roomId = positiveIntOrNull(row.roomId);
    const verdict = toNumberOrNull(row.verdict);
    if (roomId === null || verdict === null || ![0, 1, 2].includes(verdict)) continue;
    out.push({ roomId, code: typeof row.code === 'string' ? row.code : '', verdict, message: typeof row.message === 'string' ? row.message : '' });
  }
  return out;
}

/**
 * Gộp kết quả của NHIỀU lần kiểm cổng (một Sửa vừa đổi loại vừa tắt ⇒ hai lần) theo phòng: kết luận = MỨC NẶNG NHẤT (Chặn > Cảnh báo > Hợp lệ); thông điệp khác nhau nối bằng « · ». Giữ thứ tự xuất hiện đầu tiên.
 * Tham số: `lists` các danh sách kết quả. Trả về: một dòng cho mỗi phòng.
 */
export function mergeGateItems(lists: ReadonlyArray<ReadonlyArray<RoomGateItemDTO>>): RoomGateItemDTO[] {
  const byRoom = new Map<number, { item: RoomGateItemDTO; messages: string[] }>();
  for (const list of lists) {
    for (const item of list) {
      const cur = byRoom.get(item.roomId);
      const text = item.message.trim();
      if (!cur) { byRoom.set(item.roomId, { item: { ...item }, messages: text !== '' ? [item.message] : [] }); continue; }
      cur.item.verdict = Math.max(cur.item.verdict, item.verdict);
      if (text !== '' && !cur.messages.includes(item.message)) cur.messages.push(item.message);
    }
  }
  return [...byRoom.values()].map(({ item, messages }) => ({ ...item, message: messages.join(' · ') }));
}

/** Đếm kết quả cổng: Hợp lệ / Cảnh báo / Chặn + hai danh sách dòng Cảnh báo / Chặn (giữ thứ tự). Tham số: `items` kết quả đã làm sạch. Trả về: bộ đếm. */
export function summarizeGate(items: ReadonlyArray<RoomGateItemDTO>): { valid: number; warning: number; blocked: number; warningItems: RoomGateItemDTO[]; blockedItems: RoomGateItemDTO[] } {
  const warningItems = items.filter((x) => x.verdict === ROOM_GATE_VERDICT.Warning);
  const blockedItems = items.filter((x) => x.verdict === ROOM_GATE_VERDICT.Blocked);
  return { valid: items.length - warningItems.length - blockedItems.length, warning: warningItems.length, blocked: blockedItems.length, warningItems, blockedItems };
}

/**
 * Các dòng của phòng Cảnh báo / Chặn để nêu trong hộp: câu của máy chủ đã mở đầu bằng «Phòng ‹mã›» ⇒ in nguyên câu cho khỏi lặp mã, câu chưa nêu phòng ⇒ «Mã: thông điệp» (tối đa `limit` dòng, phần còn lại gom «… và N phòng khác»); `moreLabel` là hàm dựng câu «và N phòng khác» (i18n do nơi gọi cấp).
 * Tham số: `items` dòng cần nêu; `limit` số dòng tối đa (≥ 1); `moreLabel` hàm dựng câu phần còn lại. Trả về: các dòng chữ.
 */
export function gateLines(items: ReadonlyArray<RoomGateItemDTO>, limit: number, moreLabel: (n: number) => string): string[] {
  const max = Math.max(1, Math.floor(limit));
  const line = (x: RoomGateItemDTO): string => {
    const text = x.message.trim();
    if (text === '') return x.code;
    return text.startsWith(`Phòng ${x.code} `) ? text : `${x.code}: ${text}`;
  };
  const lines = items.slice(0, max).map(line);
  if (items.length > max) lines.push(moreLabel(items.length - max));
  return lines;
}

/** Đọc danh sách đếm tham chiếu từ phần `data` của CountReferences: chỉ giữ phần tử có `tableName` chữ và `count` số nguyên > 0. Không phải mảng ⇒ rỗng. Tham số: `payload`. Trả về: danh sách đã làm sạch. */
export function referenceRowsOf(payload: unknown): RoomReferenceCountDTO[] {
  if (!Array.isArray(payload)) return [];
  const out: RoomReferenceCountDTO[] = [];
  for (const item of payload) {
    if (item === null || typeof item !== 'object') continue;
    const row = item as { tableName?: unknown; count?: unknown };
    const count = toNumberOrNull(row.count);
    if (typeof row.tableName === 'string' && row.tableName !== '' && count !== null && Number.isInteger(count) && count > 0) out.push({ tableName: row.tableName, count });
  }
  return out;
}

/** Tổng số bản ghi tham chiếu của các dòng đếm (dòng vắng / âm tính 0). Tham số: `rows`. Trả về: tổng ≥ 0. */
export function referenceTotal(rows: ReadonlyArray<{ count?: unknown } | null | undefined>): number {
  return rows.reduce((sum, r) => {
    const n = toNumberOrNull(r?.count);
    return sum + (n !== null && n > 0 ? n : 0);
  }, 0);
}

/**
 * Hộp «Vẫn lưu» (M5) cần hiện không (R-02-05-11 / 15): có phòng Chặn ⇒ hộp CHỈ-ĐÓNG (không ghi); có Cảnh báo, hoặc ngừng sử dụng mà còn tham chiếu DC-12 ⇒ hộp «Vẫn lưu / Huỷ»; ngược lại ⇒ ghi thẳng.
 * Tham số: `gate` kết quả cổng đã gộp; `deactivating` lần Lưu này tắt Trạng thái; `refTotal` tổng tham chiếu DC-12 (0 khi không đếm). Trả về: 'block' · 'confirm' · 'proceed'.
 */
export function saveConfirmMode(gate: ReadonlyArray<RoomGateItemDTO>, deactivating: boolean, refTotal: number): 'block' | 'confirm' | 'proceed' {
  const s = summarizeGate(gate);
  if (s.blocked > 0) return 'block';
  if (s.warning > 0 || (deactivating && refTotal > 0)) return 'confirm';
  return 'proceed';
}

/** Tạo theo dải: thân lệnh từ giá trị thô của form (Xem trước và Tạo dùng CHUNG một thân). Tiền tố cắt khoảng trắng; các số là số hoặc null khi trống. Tham số: `raw` giá trị thô. Trả về: thân lệnh. */
export function buildRangePayload(raw: Record<string, unknown>): RoomRangePayload {
  return {
    zoneId: positiveIntOrNull(raw['zoneId']),
    floorId: positiveIntOrNull(raw['floorId']),
    roomTypeId: positiveIntOrNull(raw['roomTypeId']),
    prefix: trimmed(raw['prefix']),
    startNumber: toNumberOrNull(raw['startNumber']),
    count: toNumberOrNull(raw['count']),
    step: toNumberOrNull(raw['step']),
    digits: toNumberOrNull(raw['digits']),
  };
}

/** Một số nguyên nằm trong [min, max]? Tham số: `v` giá trị; `min`, `max` cận. Trả về: true khi hợp lệ. */
function intInRange(v: number | null, min: number, max: number): boolean {
  return v !== null && Number.isInteger(v) && v >= min && v <= max;
}

/** Thân lệnh Tạo theo dải có HỢP LỆ không (điều kiện cho «Xem trước» đi tiếp — nút KHÔNG khoá theo lỗi, chuẩn lõi; R-02-05-21/22):ba khoá ngoại có, tiền tố ≤ 40, Số bắt đầu ≥ 0, Số lượng 1–1000, Bước nhảy ≥ 1, Số chữ số 1–20. Máy chủ kiểm lại. Tham số: `p`. Trả về: true khi hợp lệ. */
export function isRangePayloadValid(p: RoomRangePayload): boolean {
  const L = ROOM_RANGE_LIMITS;
  return p.zoneId !== null && p.floorId !== null && p.roomTypeId !== null
    && p.prefix.length <= L.prefixMax
    && intInRange(p.startNumber, L.startMin, L.startMax) && intInRange(p.count, L.countMin, L.countMax)
    && intInRange(p.step, L.stepMin, L.stepMax) && intInRange(p.digits, L.digitsMin, L.digitsMax);
}

/** Mã của phòng thứ `k` trong dải: tiền tố + (số bắt đầu + k × bước) đệm số 0 tới `digits` chữ số (R-02-05-21). Tham số: các thành phần đã hợp lệ; `k` thứ tự từ 0. Trả về: mã. */
export function rangeCodeAt(prefix: string, start: number, step: number, digits: number, k: number): string {
  return prefix + String(start + k * step).padStart(digits, '0');
}

/**
 * Dòng tính tức thì «mã đầu · mã cuối · số phòng» của form Tạo theo dải: null khi các số chưa hợp lệ (không đoán). Mã cuối = mã của phòng thứ `count − 1`. Tham số: `p` thân lệnh. Trả về: `{ first, last, count }` hoặc null.
 */
export function rangeSpan(p: RoomRangePayload): { first: string; last: string; count: number } | null {
  const L = ROOM_RANGE_LIMITS;
  if (!intInRange(p.startNumber, L.startMin, L.startMax) || !intInRange(p.count, L.countMin, L.countMax) || !intInRange(p.step, L.stepMin, L.stepMax) || !intInRange(p.digits, L.digitsMin, L.digitsMax)) return null;
  const prefix = p.prefix.slice(0, L.prefixMax);
  return { first: rangeCodeAt(prefix, p.startNumber!, p.step!, p.digits!, 0), last: rangeCodeAt(prefix, p.startNumber!, p.step!, p.digits!, p.count! - 1), count: p.count! };
}

/** Đọc kết quả Xem trước / Tạo từ phần `data`: thiếu / sai hình ⇒ null (không đoán); dòng sai hình bị bỏ; `canCreate` phải là đúng `true`. Tham số: `payload`. Trả về: kết quả hoặc null. */
export function rangeResultOf(payload: unknown): RoomRangeResultDTO | null {
  if (payload === null || typeof payload !== 'object' || Array.isArray(payload)) return null;
  const r = payload as { items?: unknown; validCount?: unknown; skippedCount?: unknown; blockedCount?: unknown; canCreate?: unknown };
  if (!Array.isArray(r.items)) return null;
  const items: RoomRangeItemDTO[] = [];
  for (const raw of r.items) {
    if (raw === null || typeof raw !== 'object') continue;
    const row = raw as { index?: unknown; code?: unknown; order?: unknown; result?: unknown; reason?: unknown };
    if (typeof row.result !== 'string' || typeof row.code !== 'string') continue;
    items.push({ index: toNumberOrNull(row.index) ?? items.length + 1, code: row.code, order: toNumberOrNull(row.order) ?? 0, result: row.result, reason: typeof row.reason === 'string' ? row.reason : '' });
  }
  const num = (v: unknown): number => { const n = toNumberOrNull(v); return n !== null && n >= 0 ? n : 0; };
  return { items, validCount: num(r.validCount), skippedCount: num(r.skippedCount), blockedCount: num(r.blockedCount), canCreate: r.canCreate === true };
}

/** Lọc các dòng bảng Tạo theo dải theo kết quả (chip lọc): `null` / '' ⇒ tất cả. Tham số: `items`; `result` mã kết quả cần giữ. Trả về: danh sách đã lọc (không đổi đầu vào). */
export function filterRangeItems(items: ReadonlyArray<RoomRangeItemDTO>, result: string | null): RoomRangeItemDTO[] {
  return result ? items.filter((x) => x.result === result) : [...items];
}

/** Đếm số dòng theo kết quả (VALID · SKIPPED · BLOCKED · CREATED · FAILED…) cho dải tóm tắt «Hợp lệ N · Bỏ qua N · Chặn N» / «Đã tạo N · Bỏ qua N · Lỗi N». Tham số: `items`. Trả về: bảng đếm theo mã kết quả (mã vắng ⇒ 0 khi đọc bằng `?? 0`). */
export function rangeCounts(items: ReadonlyArray<RoomRangeItemDTO>): Record<string, number> {
  const out: Record<string, number> = {};
  for (const it of items) out[it.result] = (out[it.result] ?? 0) + 1;
  return out;
}

/** Số trang của bảng (≥ 1) với `size` dòng mỗi trang. Tham số: `total` tổng dòng; `size` cỡ trang (mặc định 100). Trả về: số trang. */
export function rangePageCount(total: number, size: number = ROOM_RANGE_PAGE_SIZE): number {
  return Math.max(1, Math.ceil(Math.max(0, total) / Math.max(1, size)));
}

/** Cắt MỘT trang của bảng (trang tính từ 1, kẹp trong [1, số trang]). Tham số: `items`; `page` trang muốn xem; `size` cỡ trang. Trả về: các dòng của trang. */
export function rangePageOf<T>(items: ReadonlyArray<T>, page: number, size: number = ROOM_RANGE_PAGE_SIZE): T[] {
  const p = Math.min(Math.max(1, Math.floor(page) || 1), rangePageCount(items.length, size));
  return items.slice((p - 1) * size, p * size);
}

/** Id các phòng của danh sách dòng đã chọn (chỉ Id nguyên dương, giữ thứ tự, bỏ trùng). Tham số: `rows` dòng lưới. Trả về: mảng Id. */
export function roomIdsOf(rows: ReadonlyArray<{ id?: unknown } | null | undefined>): number[] {
  const ids: number[] = [];
  for (const r of rows) {
    const id = positiveIntOrNull(r?.id);
    if (id !== null && !ids.includes(id)) ids.push(id);
  }
  return ids;
}

/** Số phòng đã chọn có nằm trong giới hạn MỘT lần hàng loạt / CheckGate (1–100, R53.G)? Tham số: `ids`. Trả về: true khi hợp lệ. */
export function isBatchSizeOk(ids: ReadonlyArray<unknown>): boolean {
  return ids.length >= 1 && ids.length <= ROOM_BATCH_MAX;
}

/** Thân lệnh hàng loạt Đổi loại phòng — «nhập MỘT giá trị»: Id phòng đã chọn + loại phòng mới (BE ghép giá trị vào khoá idempotency, lessons #12; FE không tự sinh khoá). Tham số: `ids`; `roomTypeId` loại mới (null ⇒ BE từ chối). Trả về: thân lệnh. */
export function buildChangeTypeBody(ids: number[], roomTypeId: unknown): { selectedIds: number[]; roomTypeId: number | null } {
  return { selectedIds: ids, roomTypeId: positiveIntOrNull(roomTypeId) };
}

/** Thân lệnh hàng loạt Gán ghi chú — «nhập MỘT giá trị»: Id phòng đã chọn + ghi chú cần gắn. Tham số: `ids`; `advancedNoteId` ghi chú (null ⇒ BE từ chối). Trả về: thân lệnh. */
export function buildAssignNoteBody(ids: number[], advancedNoteId: unknown): { selectedIds: number[]; advancedNoteId: number | null } {
  return { selectedIds: ids, advancedNoteId: positiveIntOrNull(advancedNoteId) };
}

/** Thân lệnh CheckGate: Id phòng + loại thay đổi (số của ERoomChangeKind). Tham số: `roomIds`; `kind` loại. Trả về: thân lệnh. */
export function buildGateBody(roomIds: number[], kind: RoomGateKind): { roomIds: number[]; kind: RoomGateKind } {
  return { roomIds, kind };
}

/** Bộ khoá quyền của MỘT controller con (RoomConnection / RoomAdvancedNote): tên hành động → mã băm quyền. */
export interface ChildRoleKeys { Index: string; Edit: string; Delete: string; }

/**
 * Khoá quyền của một controller con theo `categoryData.roleControllers`. FAIL-CLOSED: controller chưa khai hoặc thiếu hành động ⇒ khoá giả `__no-role-<Action>__` (không ai giữ) để khối con ẩn nút / ẩn khối
 * thay vì mở cho mọi người (RD-75: `hasRole(undefined)` của lõi trả TRUE). Quyền của khối con theo controller CỦA NÓ, không theo quyền Room (screens.yaml RoomForm). Tham số: `roleControllers`; `controllerId` tên controller.
 * Trả về: ba khoá quyền.
 */
export function childRoleKeys(roleControllers: unknown, controllerId: string): ChildRoleKeys {
  const keys: ChildRoleKeys = { Index: '__no-role-Index__', Edit: '__no-role-Edit__', Delete: '__no-role-Delete__' };
  if (!Array.isArray(roleControllers)) return keys;
  const ctrl = roleControllers.find((m: unknown) => (m as { id?: unknown } | null)?.id === controllerId) as { roleActions?: unknown } | undefined;
  if (!ctrl || !Array.isArray(ctrl.roleActions)) return keys;
  for (const a of ctrl.roleActions as Array<{ actionName?: unknown; hashRole?: unknown }>) {
    const name = a?.actionName;
    if ((name === 'Index' || name === 'Edit' || name === 'Delete') && typeof a.hashRole === 'string' && a.hashRole !== '') keys[name] = a.hashRole;
  }
  return keys;
}

// ── ĐỔI KHÁCH SẠN / NGỮ CẢNH KHI HỘP ĐANG MỞ (review Room 2026-12-02, lessons #25 / A-140 C7) ──

/** Việc hộp (hàng loạt · Tạo theo dải) phải làm khi lõi báo ngữ cảnh đổi. */
export interface RoomContextEffect {
  /** Đơn vị của vai trò khác lúc mở hộp ⇒ khách sạn khác ⇒ KHÔNG gửi lệnh ghi nào nữa (Id phòng đã chọn thuộc khách sạn cũ). */
  hotelChanged: boolean;
  /** Phải nạp lại các danh sách tra cứu theo khách sạn (loại phòng · khu vực · ghi chú — không nằm trong categoryData nên lõi không tự thay): làm mới tài khoản hoặc «Tải lại tất cả» do người dùng bấm. */
  reloadLookups: boolean;
  /** Phải bỏ ghi chú đang chọn (làm mới tài khoản: có thể là ghi chú của khách sạn cũ — hành vi cũ của hộp Gán ghi chú). */
  clearNote: boolean;
  /** Phải bỏ lựa chọn khu vực / tầng / loại phòng đang chọn (CHỈ khi khách sạn đổi — cùng khách sạn thì giữ). */
  clearCatalogSelection: boolean;
}

/**
 * Hàm làm gì: quyết định hộp làm gì khi ngữ cảnh đổi. Tham số: `change` sự kiện ngữ cảnh của lõi (`kind`, `manual`); `openedDepartment` đơn vị lúc mở hộp; `currentDepartment` đơn vị hiện tại.
 * Trả về: các cờ việc cần làm. Chỉ `account` có thể đổi khách sạn (máy chủ suy khách sạn từ đơn vị — A-83). Không tác dụng phụ.
 */
export function roomContextEffect(
  change: { kind: string; manual?: boolean },
  openedDepartment: number | null | undefined,
  currentDepartment: number | null | undefined,
): RoomContextEffect {
  const account = change.kind === 'account';
  const hotelChanged = account && !sameHotel(openedDepartment, currentDepartment);
  return {
    hotelChanged,
    reloadLookups: account || (change.kind === 'catalog' && change.manual === true),
    clearNote: account,
    clearCatalogSelection: hotelChanged,
  };
}

// ── Ô LỌC KHU VỰC / TẦNG / LOẠI PHÒNG NẠP SẴN (dev 2026-12-24 chốt review UX S7) ─────────────────────────

/** Một mục của ô lọc chọn sẵn danh sách: Id + nhãn hiện (chỉ tên; tầng trùng tên thì «Khu · Tầng»). */
export interface FilterOption { id: number; name: string; }

/** Trần số mục mỗi lần tra của máy chủ (BE RoomService.MaxOptions = 20): danh sách ĐẦY cỡ trần có thể đã bị cắt. */
export const ROOM_FILTER_LOOKUP_CAP = 20;

/** Danh sách tra cứu có thể đã bị máy chủ cắt không? Đầy cỡ trần (`count >= cap`) ⇒ không chắc đã đủ ⇒ ô lọc giữ lối tìm theo chữ (select-api). Trả về: true khi có thể bị cắt. */
export function lookupMayBeTruncated(count: number, cap: number): boolean {
  return count >= cap;
}

/** Kiểu của ba ô lọc Khu vực / Tầng / Loại phòng: true = select-api (gõ để tìm), false = chọn sẵn danh sách đã nạp. */
export interface FilterModes { zoneApi: boolean; floorApi: boolean; roomTypeApi: boolean; }

/**
 * Chọn kiểu cho ba ô lọc từ số mục máy chủ trả (review R12-H, 2026-12-24). Mỗi danh sách ĐẦY cỡ trần ⇒ có thể bị cắt ⇒ ô đó về select-api để không giấu mục nào.
 * Riêng ô Tầng: tầng được nạp THEO TỪNG khu vực của danh sách khu vực, nên danh sách khu vực bị cắt thì tầng của các khu vực bị cắt cũng thiếu ⇒ ô Tầng về select-api theo cả Khu vực lẫn từng danh sách tầng.
 * Tham số: `zoneCount` số khu vực; `floorCounts` số tầng của MỖI khu vực; `roomTypeCount` số loại phòng; `cap` trần của máy chủ (mặc định `ROOM_FILTER_LOOKUP_CAP`). Trả về: kiểu của ba ô.
 */
export function filterModesOf(zoneCount: number, floorCounts: readonly number[], roomTypeCount: number, cap: number = ROOM_FILTER_LOOKUP_CAP): FilterModes {
  const zoneApi = lookupMayBeTruncated(zoneCount, cap);
  return {
    zoneApi,
    floorApi: zoneApi || floorCounts.some((count) => lookupMayBeTruncated(count, cap)),
    roomTypeApi: lookupMayBeTruncated(roomTypeCount, cap),
  };
}

/** Mục `{ id, name }` của ô lọc từ danh sách rút gọn (khu vực / loại phòng): nhãn chỉ TÊN (không kèm mã). Phần tử lạ bị bỏ (xem `optionsOf`). */
export function filterOptionsOf<T extends { id: number; code: string; name: string; displayName: string }>(payload: unknown): FilterOption[] {
  return optionsOf<T>(payload).map((x) => ({ id: x.id, name: x.name || x.code }));
}

/**
 * Mục của ô lọc Tầng từ tầng của MỌI khu vực: nhãn là TÊN tầng; hai tầng TRÙNG TÊN (không phân biệt hoa thường) ở các khu vực khác nhau ⇒ cả hai hiện «<Khu> · <Tầng>» để phân biệt.
 * Thứ tự: theo khu vực (như danh sách khu vực) rồi theo thứ tự máy chủ trả. Tham số: `zones` khu vực (đã sắp); `floorsByZone` mảng tầng cùng chỉ số với `zones`. Trả về: mục `{ id, name }`.
 */
export function floorFilterOptionsOf(zones: readonly FilterOption[], floorsByZone: readonly (readonly { id: number; name: string }[])[]): FilterOption[] {
  const norm = (x: string): string => x.trim().toLowerCase();
  const count = new Map<string, number>();
  for (const floors of floorsByZone) for (const f of floors) count.set(norm(f.name), (count.get(norm(f.name)) ?? 0) + 1);
  const out: FilterOption[] = [];
  floorsByZone.forEach((floors, i) => {
    for (const f of floors) out.push({ id: f.id, name: (count.get(norm(f.name)) ?? 0) > 1 && zones[i] ? `${zones[i].name} · ${f.name}` : f.name });
  });
  return out;
}
