// floor.util.ts — HÀM THUẦN (không Angular / DOM; chỉ import TƯƠNG ĐỐI hằng + kiểu của floor.model.ts) của màn Tầng:
//   (1) dựng thân lệnh Thêm / Sửa từ giá trị form — Sửa KHÔNG mang `zoneId` (khu vực BẤT BIẾN sau khi tạo, decisions #1 / R-02-03-2);
//   (2) ĐIỀN SẴN Thứ tự THEO KHU VỰC (GetNextOrder, R-02-03-9): đọc phản hồi + quyết định có điền được không (chỉ khi người dùng CHƯA gõ / xoá ô Thứ tự, và khu vực đang chọn vẫn là khu vực đã hỏi);
//   (3) ĐIỀN SẴN Khu vực từ bộ lọc của lưới (chỉ khi lưới đang lọc đúng MỘT khu vực, và khu vực đó nằm trong danh sách khu vực ĐANG Sử dụng của ô chọn — decisions #21);
//   (4) số phòng ĐANG Sử dụng của một dòng CountReferencesBatch (`activeRoomCount` — nuôi `blockedBy` của hộp M6, decisions #8).
// Phần «đếm trước rồi xác nhận» của hộp Sửa (M4) dùng thẳng `activeCountOf` của helper lõi (`@ui/dialogs/count-confirm/count-confirm`) nên KHÔNG có hàm che / gom riêng ở đây (khác Zone / RoomType viết trước ngày lõi có `blockedBy`).
// Test: scripts/tests/floor.util.test.mjs (nạp bằng typescript.transpileModule; loader đi theo import tương đối — tệp này KHÔNG được import Angular / @core / @ui).

import { FLOOR_ORDER_MAX, FLOOR_ORDER_MIN, type FloorZoneOptionDTO } from './floor.model';   // miền Thứ tự 0–9999 (R-02-03-8; model.yaml Order.range) — MỘT nguồn, không chép

/**
 * Thân lệnh Thêm (có `zoneId`, không `id`) / Sửa (có `id`, KHÔNG `zoneId`) gửi lên máy chủ — khớp CreateFloorCommand / EditFloorCommand (HotelId KHÔNG có ở cả hai: máy chủ suy từ vai trò, A-83;
 * `ZoneId` chỉ ở lệnh Thêm: giá trị lạ gửi kèm lệnh Sửa bị máy chủ bỏ qua, nên giao diện cũng không gửi).
 */
export interface FloorSavePayload {
  id?: number;
  zoneId?: number | null;
  code: string;
  name: string;
  order: number | null;
  status: boolean;
}

/** Các đầu vào quyết định có điền Thứ tự vừa tính được vào ô hay không (xem `canApplyNextOrder`). */
export interface NextOrderApplyInput {
  /** Khu vực mà lần gọi GetNextOrder này đã hỏi. */
  requestedZoneId: number | null;
  /** Giá trị HIỆN TẠI của ô Khu vực trong form (số, chuỗi số, hoặc rỗng). */
  currentZoneId: unknown;
  /** Người dùng đã gõ / xoá ô Thứ tự — CHỈ `dirty` của ô (KHÔNG `touched`: `markAllAsTouched()` của luồng nhảy-lỗi chạm mọi ô dù chưa gõ gì). Giá trị do MÁY điền (`setValue`) không làm ô dirty nên không tính. */
  orderTouchedByUser: boolean;
}

/** Số hữu hạn từ giá trị thô của ô số (`number` hoặc chuỗi số); mọi thứ khác (rỗng, NaN, chuỗi chữ) ⇒ null. Tham số: `v` giá trị bất kỳ. Trả về: số hoặc null. */
function toNumberOrNull(v: unknown): number | null {
  if (typeof v === 'number') return Number.isFinite(v) ? v : null;
  if (typeof v === 'string' && v.trim() !== '') {
    const n = Number(v);
    return Number.isFinite(n) ? n : null;
  }
  return null;
}

/** Cắt khoảng trắng đầu / cuối của chuỗi (BE cũng cắt, BR-M02-151); giá trị không phải chuỗi ⇒ ''. Tham số: `v` giá trị bất kỳ. Trả về: chuỗi đã cắt. */
function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/**
 * Số NGUYÊN DƯƠNG (Id) từ giá trị thô: `number` hoặc chuỗi số nguyên > 0 ⇒ số đó; rỗng / 0 / âm / số lẻ / chữ / giá trị lạ ⇒ null (không đoán). Tham số: `v` giá trị bất kỳ. Trả về: Id hoặc null.
 */
export function positiveIntOrNull(v: unknown): number | null {
  const n = toNumberOrNull(v);
  return n !== null && Number.isInteger(n) && n > 0 ? n : null;
}

/**
 * Dựng thân lệnh Thêm / Sửa từ `form.getRawValue()`: chỉ lấy đúng các khoá của lệnh (`getRawValue` còn mang ô khác — `id: 0` của chế độ Thêm, `zoneName` chỉ đọc), Mã / Tên đã cắt khoảng trắng, Khu vực / Thứ tự là số
 * (hoặc null khi trống — máy chủ từ chối dưới đúng ô, KHÔNG âm thầm 0; decisions #17). Thêm ⇒ có `zoneId`, KHÔNG có `id`; Sửa ⇒ có `id` (số hữu hạn), KHÔNG có `zoneId`.
 * Tham số: `raw` giá trị thô của form; `isEdit` true khi đang Sửa bản ghi đã có. Trả về: thân lệnh.
 */
export function buildSavePayload(raw: Record<string, unknown>, isEdit: boolean): FloorSavePayload {
  const rest = {
    code: trimmed(raw['code']),
    name: trimmed(raw['name']),
    order: toNumberOrNull(raw['order']),
    status: raw['status'] === true,
  };
  if (!isEdit) return { zoneId: positiveIntOrNull(raw['zoneId']), ...rest };
  const id = toNumberOrNull(raw['id']);
  return id === null ? rest : { id, ...rest };
}

/**
 * Đọc Thứ tự điền sẵn từ phần `data` của GetNextOrder (`{ order }`, api.yaml FloorNextOrderDTO): chỉ nhận số NGUYÊN trong miền 0–9999; phản hồi lạ (không phải đối tượng, thiếu `order`, ngoài miền, số lẻ) ⇒ null
 * (ô Thứ tự để trống cho người dùng nhập — KHÔNG đoán). Tham số: `payload` phần `data` của phản hồi. Trả về: số hoặc null.
 */
export function nextOrderOf(payload: unknown): number | null {
  if (payload === null || typeof payload !== 'object' || Array.isArray(payload)) return null;
  const n = toNumberOrNull((payload as { order?: unknown }).order);
  return n !== null && Number.isInteger(n) && n >= FLOOR_ORDER_MIN && n <= FLOOR_ORDER_MAX ? n : null;
}

/**
 * Có được ĐIỀN Thứ tự vừa tính vào ô không (R-02-03-9; PRD 9.13): CHỈ khi (1) người dùng CHƯA gõ / xoá ô Thứ tự — gõ hay xoá trắng đều làm ô dirty (xoá trắng thì Lưu khoá và KHÔNG điền lại); rời ô mà không đổi gì, hoặc ô bị `markAllAsTouched()` chạm khi bấm Lưu form trống, KHÔNG tính; giá trị do máy điền lần trước
 * KHÔNG làm ô dirty nên đổi khu vực vẫn tính lại được; (2) có khu vực đã hỏi; (3) khu vực đang chọn vẫn là khu vực đã hỏi (đổi khu vực nhanh: phản hồi của khu vực cũ về muộn bị bỏ).
 * Tham số: xem `NextOrderApplyInput`. Trả về: true khi được điền.
 */
export function canApplyNextOrder(input: NextOrderApplyInput): boolean {
  if (input.orderTouchedByUser) return false;
  if (input.requestedZoneId === null) return false;
  return positiveIntOrNull(input.currentZoneId) === input.requestedZoneId;
}

/**
 * Id khu vực mà bộ lọc của lưới đang lọc ĐÚNG MỘT: số / chuỗi số nguyên dương ⇒ Id đó; mảng đúng một phần tử ⇒ phần tử đó; rỗng / nhiều hơn một / giá trị lạ ⇒ null (không điền sẵn Khu vực ở hộp Thêm).
 * Tham số: `value` giá trị của tham số `zoneId` trong `params` của lưới (ô lọc chọn một trả số, URL trả chuỗi). Trả về: Id hoặc null.
 */
export function zoneIdFromFilter(value: unknown): number | null {
  if (Array.isArray(value)) return value.length === 1 ? positiveIntOrNull(value[0]) : null;
  return positiveIntOrNull(value);
}

/**
 * Đọc danh sách khu vực từ phần `data` của SearchActiveZones: chỉ giữ phần tử là đối tượng có `id` nguyên dương; `code` / `name` thiếu ⇒ chuỗi rỗng; `displayName` thiếu ⇒ «Mã - Tên». Không phải mảng ⇒ rỗng.
 * Tham số: `payload` phần `data` của phản hồi. Trả về: danh sách đã làm sạch (không đổi đầu vào).
 */
export function zoneOptionsOf(payload: unknown): FloorZoneOptionDTO[] {
  if (!Array.isArray(payload)) return [];
  const out: FloorZoneOptionDTO[] = [];
  for (const item of payload) {
    if (item === null || typeof item !== 'object') continue;
    const row = item as { id?: unknown; code?: unknown; name?: unknown; displayName?: unknown };
    const id = positiveIntOrNull(row.id);
    if (id === null) continue;
    const code = typeof row.code === 'string' ? row.code : '';
    const name = typeof row.name === 'string' ? row.name : '';
    const displayName = typeof row.displayName === 'string' && row.displayName.trim() !== '' ? row.displayName : `${code} - ${name}`;
    out.push({ id, code, name, displayName });
  }
  return out;
}

/**
 * Khu vực được ĐIỀN SẴN ở hộp Thêm từ bộ lọc của lưới (PRD 9.13 / decisions #21): CHỈ khi Id lọc nằm trong danh sách khu vực ĐANG Sử dụng của ô chọn — lưới lọc cả khu vực đã ngừng (SearchZones), mà ô chọn của hộp Thêm không
 * liệt kê khu vực đó (R-02-03-11); không có trong danh sách thì KHÔNG điền (không bịa nhãn, không đẩy người dùng vào lỗi PARENT_INACTIVE).
 * Tham số: `prefillZoneId` Id lấy từ bộ lọc (số / chuỗi số / null); `options` khu vực đang Sử dụng đã nạp. Trả về: Id được điền hoặc null.
 */
export function resolvePrefillZone(prefillZoneId: unknown, options: ReadonlyArray<FloorZoneOptionDTO>): number | null {
  const id = positiveIntOrNull(prefillZoneId);
  return id !== null && options.some((zone) => zone.id === id) ? id : null;
}

/**
 * Lần Lưu này có phải ĐANG tắt Trạng thái không (bật → tắt) — điều kiện để đếm tham chiếu + mở M4 (R-02-03-12 / 13): giá trị đã LƯU là bật (đúng `true`) VÀ giá trị mới là tắt (đúng `false`);
 * giá trị lạ / chưa biết ⇒ false (không hỏi; máy chủ vẫn là nơi chặn thật). Tham số: `saved` Trạng thái đã lưu (của bản ghi vừa nạp bằng GetById); `next` Trạng thái trong form. Trả về: true khi bật → tắt.
 */
export function isDeactivating(saved: unknown, next: unknown): boolean {
  return saved === true && next === false;
}

/**
 * M6 (một dòng của CountReferencesBatch): số phòng ĐANG Sử dụng của dòng (`activeRoomCount`) — > 0 ⇒ dòng đó vẫn bị BatchDeactivate chặn CHILD_ACTIVE; hộp M6 ghi chú «sẽ bị chặn» ở dòng này nhưng VẪN tính nó vào tổng (decisions #8).
 * Dùng làm `blockedBy` của helper lõi (BE trả `activeRoomCount`, helper mặc định đọc `activeCount` nên phải truyền hàm này). Tham số: `row` phần tử bất kỳ. Trả về: số ≥ 0 (vắng / không phải số / âm / NaN ⇒ 0).
 */
export function activeRoomCountOf(row: unknown): number {
  if (row === null || typeof row !== 'object') return 0;
  const n = (row as { activeRoomCount?: unknown }).activeRoomCount;
  return typeof n === 'number' && Number.isFinite(n) && n > 0 ? n : 0;
}

/** Trần số mục máy chủ trả cho ô chọn / ô lọc Khu vực (BE FloorService.MaxZoneOptions = 20). */
export const FLOOR_ZONE_LOOKUP_CAP = 20;

/**
 * Danh sách tra cứu có thể đã bị máy chủ cắt không? Đầy cỡ trần (`count >= cap`) ⇒ không chắc đã đủ ⇒ ô lọc phải giữ lối tìm theo chữ (select-api) thay vì chọn sẵn.
 * Tham số: `count` số mục nhận được; `cap` trần của máy chủ. Trả về: true khi có thể bị cắt.
 */
export function lookupMayBeTruncated(count: number, cap: number): boolean {
  return count >= cap;
}
