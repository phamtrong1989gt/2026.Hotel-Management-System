// room/reservation-room-price.util.ts — giá ƯỚC TÍNH của khối «Thay đổi khi lưu» (M2 Sửa phòng-đơn) theo đúng luật máy chủ sau decisions #97 (dev chốt 2026-12-04,
// «Giá LUÔN theo giá trong cấu hình biểu đồ giá, sửa tay thì tự đi mà sửa bằng tay»): đêm CŨ giữ giá ĐANG LƯU (lưới giá — GetPriceGrid), đêm MỚI LUÔN theo bảng giá
// (GetPriceQuote, nhóm đối tác của đơn) cho MỌI phòng-đơn, kể cả phòng-đơn giá tay — KHÔNG dùng `room.price`. Tổng = Σ. Hàm THUẦN (test node: scripts/tests/reservation-room-price.test.mjs).

/** Giá một đêm: `date` dạng `yyyy-MM-dd…` (chỉ 10 ký tự đầu được dùng); `price` null / vắng = không có giá. */
export interface RoomNightPrice { date: string; price?: number | null }

/** Kết quả ước tính cho khoảng ngày đang nhập. */
export interface RoomStayEstimate {
  /** Σ giá đang lưu của các đêm GIỮ; null = chưa đọc được giá lưu của ít nhất một đêm giữ (lưới chưa nạp / lỗi). */
  keptTotal: number | null;
  /** Σ giá bảng giá của các đêm THÊM; null = báo giá chưa phủ đủ đêm thêm (đang tải / lỗi) hoặc có đêm thiếu giá. Không có đêm thêm ⇒ 0. */
  addedTotal: number | null;
  /** Tổng ước tính cả kỳ ở = keptTotal + addedTotal; null nếu một trong hai null. */
  total: number | null;
  /** Đêm THÊM mà báo giá trả RÕ «không có giá» (price null) ⇒ máy chủ sẽ chặn THIEU_GIA — báo lỗi trên ô ngày. Đêm báo giá chưa phủ KHÔNG tính là thiếu. */
  missing: string[];
}

const dayKey = (value: unknown): string => String(value ?? '').slice(0, 10);
const isPrice = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value);

/**
 * Hàm làm gì: ước tính giá kỳ ở MỚI của phòng-đơn khi đổi ngày (R-06-04-13 ĐỔI 2026-12-04).
 * Tham số: `nights` — mọi đêm của khoảng MỚI; `added` — các đêm THÊM (không có ở khoảng cũ); `stored` — giá đang lưu theo đêm của phòng-đơn (null = chưa đọc được);
 * `quoted` — báo giá bảng giá cho các đêm thêm (null = chưa có / lỗi). Trả về: {@link RoomStayEstimate}. Tác dụng phụ: không.
 */
export function roomStayEstimate(
  nights: readonly string[],
  added: readonly string[],
  stored: readonly RoomNightPrice[] | null | undefined,
  quoted: readonly RoomNightPrice[] | null | undefined,
): RoomStayEstimate {
  const addedSet = new Set(added.map(dayKey));
  const storedMap = new Map((stored ?? []).map((n) => [dayKey(n.date), n.price] as const));
  let keptTotal: number | null = 0;
  for (const day of nights.map(dayKey).filter((d) => !addedSet.has(d))) {
    const price = storedMap.get(day);
    if (!stored || !isPrice(price)) { keptTotal = null; break; }
    keptTotal += price;
  }

  const quotedMap = new Map((quoted ?? []).map((n) => [dayKey(n.date), n.price] as const));
  const missing: string[] = [];
  let unknown = false;
  let addedSum = 0;
  for (const day of [...addedSet]) {
    if (!quotedMap.has(day)) { unknown = true; continue; }
    const price = quotedMap.get(day);
    if (isPrice(price)) addedSum += price;
    else missing.push(day);
  }

  const addedTotal = unknown || missing.length > 0 ? null : addedSum;
  return { keptTotal, addedTotal, total: keptTotal !== null && addedTotal !== null ? keptTotal + addedTotal : null, missing };
}

/**
 * Hàm làm gì: ô nhận lỗi «Chưa có giá …» — CÙNG luật máy chủ (EditRoom THIEU_GIA, decisions #97): đêm thiếu đầu tiên TRƯỚC ngày nhận cũ ⇒ `stayFrom` (kéo ngày nhận sớm), còn lại ⇒ `stayTo`.
 * Tham số: các đêm thiếu, ngày nhận CŨ của phòng-đơn. Trả về: tên ô, hoặc null khi không thiếu. Tác dụng phụ: không.
 */
export function missingPriceControl(missing: readonly string[], oldCheckIn: string | null | undefined): 'stayFrom' | 'stayTo' | null {
  if (missing.length === 0) return null;
  const first = [...missing].map(dayKey).sort()[0];
  const oldDay = dayKey(oldCheckIn);
  return oldDay && first < oldDay ? 'stayFrom' : 'stayTo';
}
