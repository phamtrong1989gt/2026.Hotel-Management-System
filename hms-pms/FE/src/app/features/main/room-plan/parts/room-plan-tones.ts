// parts/room-plan-tones.ts — BẢNG MÀU của «Sơ đồ phòng» (lượt 2 bản mẫu, dev góp ý #7 «nhìn MÀU khác nhau để kiểm tra trạng thái»): tên tông ⇒ lớp `.rp-tone--{tên}`
// (`_room-plan-tones.scss` — CHỈ token lõi: cặp `--g-color-{x}` / `--g-color-{x}-bg` của bảng màu mở rộng v1.1). Chín trạng thái hiển thị (0..8) mỗi trạng thái MỘT sắc riêng;
// thanh đơn của Lịch tô theo chế độ màu (Theo đoàn ⇒ sắc theo mã màu đoàn, Theo trạng thái ⇒ sắc trạng thái phòng-đơn). Luôn kèm icon + chữ / aria — không chỉ màu.
// Hàm THUẦN (không Angular / DOM).

import type { RoomPlanBarDTO } from '../room-plan.model';

/** Tên tông của bản mẫu (mỗi tên một lớp `.rp-tone--{tên}` ở `_room-plan-tones.scss`). */
export type RpTone = 'red' | 'orange' | 'green' | 'blue' | 'amber' | 'grey' | 'teal' | 'indigo' | 'purple' | 'rose' | 'cyan';

/**
 * Sắc của CHÍN trạng thái hiển thị (ERoomPlanDisplay 0..8) — chín sắc phân biệt được:
 * Hỏng đỏ · Sắp trả cam · Đang ở xanh lá (cùng sắc thanh khách đang ở của Lịch) · Đã đặt xanh dương (cùng sắc thanh đã đặt) · Bẩn vàng · Đang dọn xám ·
 * Trống sạch xanh ngọc · Đã kiểm chàm · Không làm phiền tím.
 */
export const DISPLAY_TONES: Readonly<Record<number, RpTone>> = { 0: 'red', 1: 'orange', 2: 'green', 3: 'blue', 4: 'amber', 5: 'grey', 6: 'teal', 7: 'indigo', 8: 'purple' };

/** Sắc xoay vòng cho thanh đơn chế độ «Theo đoàn» — tránh đỏ (đỏ = khoá phòng) và xám (xám = đã trả). */
export const GROUP_TONES: readonly RpTone[] = ['teal', 'purple', 'amber', 'rose', 'cyan', 'indigo', 'orange', 'green'];

/**
 * Hàm làm gì: sắc của một trạng thái hiển thị (lạ ⇒ xám).
 * @param display trạng thái hiển thị 0..8.
 * @returns tên tông. Tác dụng phụ: không.
 */
export function displayPalette(display: number): RpTone {
  return DISPLAY_TONES[display] ?? 'grey';
}

/**
 * Hàm làm gì: sắc CỐ ĐỊNH của một mã màu đoàn (`colorVisitors`) — cùng mã ⇒ cùng sắc ở mọi phòng / mọi lần vẽ (băm chuỗi, xoay vòng {@link GROUP_TONES}).
 * Mã màu của máy chủ là mã tự do (bảng 8 màu R-05-04-18) — bản mẫu KHÔNG đổ thẳng mã đó làm màu CSS (luật «chỉ token lõi»), mà ánh xạ sang sắc lõi.
 * @param key mã màu đoàn.
 * @returns tên tông. Tác dụng phụ: không.
 */
export function groupTone(key: string): RpTone {
  let h = 0;
  for (const ch of key.trim().toLowerCase()) h = (h * 31 + ch.charCodeAt(0)) >>> 0;
  return GROUP_TONES[h % GROUP_TONES.length];
}

/**
 * Hàm làm gì: sắc của MỘT thanh đơn theo chế độ màu — «Theo trạng thái»: Đang ở xanh lá · Đã trả xám · còn lại (Đã đặt) xanh dương;
 * «Theo đoàn»: có mã màu đoàn ⇒ sắc của mã đó, không có (khách lẻ) ⇒ sắc trạng thái như trên.
 * @param bar thanh đơn; @param colorMode chế độ màu của Lịch.
 * @returns tên tông. Tác dụng phụ: không.
 */
export function barTone(bar: RoomPlanBarDTO, colorMode: 'group' | 'status'): RpTone {
  const key = (bar.colorVisitors ?? '').trim();
  if (colorMode === 'group' && key) return groupTone(key);
  return bar.status === 3 ? 'green' : bar.status === 4 ? 'grey' : 'blue';
}
