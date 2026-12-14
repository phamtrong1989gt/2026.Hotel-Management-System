// room-type.util.ts — HÀM THUẦN (không Angular / DOM; chỉ import TƯƠNG ĐỐI hằng của room-type.model.ts) của màn Loại phòng: (1) dựng thân lệnh Thêm / Sửa từ giá trị form; (2) quy tắc ĐIỀN SẴN Thứ tự (GetNextOrder, R-02-04-9); (3) tách phần «phòng ĐANG Sử dụng»
// (CHILD_ACTIVE, R-02-04-11) khỏi phần «còn tham chiếu đã ngừng» (cảnh báo M4, R-02-04-12) trong kết quả CountReferences / CountReferencesBatch.
// Vì sao tách: helper lõi «đếm trước rồi xác nhận» (`@ui/dialogs/count-confirm`, recipe fe-patterns §B24) coi MỌI `count` > 0 là cần hỏi xác nhận; loại phòng thì còn thêm một nhánh — còn phòng ĐANG Sử dụng ⇒ KHÔNG hỏi
// (máy chủ chặn CHILD_ACTIVE dù người dùng có xác nhận). Hàm ở đây che phần đó TRƯỚC khi đưa phản hồi cho helper; mọi thứ lạ (không phải mảng, phần tử không phải đối tượng) được TRẢ NGUYÊN để helper vẫn fail-closed.
// Test: scripts/tests/room-type.util.test.mjs (nạp bằng typescript.transpileModule; loader đi theo import tương đối — tệp này KHÔNG được import Angular / @core / @ui).

import { ROOM_TYPE_ORDER_MAX, ROOM_TYPE_ORDER_MIN } from './room-type.model';   // miền Thứ tự 0–9999 (R-02-04-8; model.yaml Order.range) — MỘT nguồn, không chép

/** Thân lệnh Thêm (không `id`) / Sửa (có `id`) gửi lên máy chủ — khớp CreateRoomTypeCommand / EditRoomTypeCommand (HotelId KHÔNG có: máy chủ suy từ vai trò, A-83). */
export interface RoomTypeSavePayload {
  id?: number;
  code: string;
  name: string;
  guestNumber: number | null;
  order: number | null;
  status: boolean;
  isNonLodging: boolean;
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
 * Dựng thân lệnh Thêm / Sửa từ `form.getRawValue()`: chỉ lấy đúng các khoá của lệnh (`getRawValue` còn mang ô khác, vd `id: 0` ở chế độ Thêm), Mã / Tên đã cắt khoảng trắng, Sức chứa / Thứ tự là số (hoặc null khi trống —
 * máy chủ từ chối, R-02-04-7/8). Thêm ⇒ KHÔNG có `id`; Sửa ⇒ có `id` (số hữu hạn). Tham số: `raw` giá trị thô của form; `isEdit` true khi đang Sửa bản ghi đã có. Trả về: thân lệnh.
 */
export function buildSavePayload(raw: Record<string, unknown>, isEdit: boolean): RoomTypeSavePayload {
  const payload: RoomTypeSavePayload = {
    code: trimmed(raw['code']),
    name: trimmed(raw['name']),
    guestNumber: toNumberOrNull(raw['guestNumber']),
    order: toNumberOrNull(raw['order']),
    status: raw['status'] === true,
    isNonLodging: raw['isNonLodging'] === true,
  };
  if (!isEdit) return payload;
  const id = toNumberOrNull(raw['id']);
  return id === null ? payload : { id, ...payload };
}

/**
 * Đọc Thứ tự điền sẵn từ phần `data` của GetNextOrder (`{ order }`, api.yaml RoomTypeNextOrderDTO): chỉ nhận số NGUYÊN trong miền 0–9999; phản hồi lạ (không phải đối tượng, thiếu `order`, ngoài miền, số lẻ) ⇒ null
 * (ô Thứ tự để trống cho người dùng nhập — KHÔNG đoán). Tham số: `payload` phần `data` của phản hồi. Trả về: số hoặc null.
 */
export function nextOrderOf(payload: unknown): number | null {
  if (payload === null || typeof payload !== 'object' || Array.isArray(payload)) return null;
  const n = toNumberOrNull((payload as { order?: unknown }).order);
  return n !== null && Number.isInteger(n) && n >= ROOM_TYPE_ORDER_MIN && n <= ROOM_TYPE_ORDER_MAX ? n : null;
}

/**
 * Có được ĐIỀN SẴN Thứ tự lúc GetNextOrder về không (R-02-04-9): CHỈ khi ô còn trống VÀ người dùng chưa đụng vào (chưa gõ / chưa xoá). Người dùng đã nhập, hoặc đã XOÁ TRẮNG ô ⇒ KHÔNG điền lại (xoá trắng thì Lưu khoá).
 * Tham số: `current` giá trị hiện tại của ô; `touchedByUser` true khi ô dirty / touched. Trả về: true khi được điền.
 */
export function canPrefillOrder(current: unknown, touchedByUser: boolean): boolean {
  return !touchedByUser && (current === null || current === undefined || current === '');
}

/** Đọc `activeCount` của một phần tử kết quả đếm: số hữu hạn > 0 ⇒ giá trị đó; vắng / không phải số / âm ⇒ 0 (nghiêng về CẢNH BÁO nhiều hơn là bỏ sót). Tham số: `row` phần tử bất kỳ. Trả về: số ≥ 0. */
function activeCountOf(row: unknown): number {
  if (row === null || typeof row !== 'object') return 0;
  const n = (row as { activeCount?: unknown }).activeCount;
  return typeof n === 'number' && Number.isFinite(n) && n > 0 ? n : 0;
}

/**
 * Số phòng ĐANG Sử dụng còn trỏ tới loại phòng (nuôi `g-note` CHILD_ACTIVE ở hộp Sửa): cộng `activeCount` của các phần tử CountReferences (chỉ phần tử `Room` mang số > 0). Tham số: `payload` phần `data` của CountReferences.
 * Trả về: tổng khi > 0; `null` khi không có (payload không phải mảng, hoặc mọi `activeCount` bằng 0).
 */
export function activeRoomsOf(payload: unknown): number | null {
  if (!Array.isArray(payload)) return null;
  let total = 0;
  for (const row of payload) total += activeCountOf(row);
  return total > 0 ? total : null;
}

/**
 * M4 (CountReferences một loại phòng): còn phòng ĐANG Sử dụng ⇒ trả mảng RỖNG (không có gì để hỏi xác nhận — máy chủ chặn CHILD_ACTIVE, giao diện hiện `g-note`); ngược lại trả NGUYÊN `payload`.
 * Tham số: `payload` phần `data` của phản hồi. Trả về: `[]` khi có phòng đang Sử dụng; còn lại chính `payload` (kể cả giá trị lạ ⇒ lõi fail-closed).
 */
export function maskWhenActive(payload: unknown): unknown {
  if (!Array.isArray(payload)) return payload;
  return payload.some((row) => activeCountOf(row) > 0) ? [] : payload;
}

/**
 * M6 (một dòng của CountReferencesBatch): số phòng ĐANG Sử dụng của dòng (`activeRoomCount`) — > 0 ⇒ dòng đó vẫn bị BatchDeactivate chặn CHILD_ACTIVE; hộp M6 ghi chú thêm ở dòng này (decisions #4: tổng VẪN tính dòng đó).
 * Tham số: `row` phần tử bất kỳ. Trả về: số ≥ 0 (vắng / không phải số / âm ⇒ 0).
 */
export function activeRoomCountOf(row: unknown): number {
  if (row === null || typeof row !== 'object') return 0;
  const n = (row as { activeRoomCount?: unknown }).activeRoomCount;
  return typeof n === 'number' && Number.isFinite(n) && n > 0 ? n : 0;
}
