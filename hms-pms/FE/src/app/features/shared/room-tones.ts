// room-tones.ts — BẢNG MÀU trạng thái phòng / buồng của PMS (K4-6, A-237 mục 7): chuyển từ «Sơ đồ phòng» ra đây để Sơ đồ phòng · Buồng phòng · Phòng · Dashboard cùng dùng MỘT bảng.
// Tên tông ⇒ lớp `.rp-tone--{tên}` ở `_room-tones.scss` (CHỈ token lõi). Luôn kèm icon + chữ — không chỉ màu. Hàm THUẦN.

/** Tên tông (mỗi tên một lớp `.rp-tone--{tên}` ở `_room-tones.scss`). */
export type RpTone = 'red' | 'orange' | 'green' | 'blue' | 'amber' | 'grey' | 'teal' | 'indigo' | 'purple' | 'rose' | 'cyan';

/**
 * Sắc của CHÍN trạng thái hiển thị (ERoomPlanDisplay 0..8) — chín sắc phân biệt được:
 * Hỏng đỏ · Sắp trả cam · Đang ở xanh lá (cùng sắc thanh khách đang ở của Lịch) · Đã đặt xanh dương (cùng sắc thanh đã đặt) · Bẩn vàng · Đang dọn xám ·
 * Trống sạch xanh ngọc · Đã kiểm chàm · Không làm phiền tím.
 */
export const DISPLAY_TONES: Readonly<Record<number, RpTone>> = { 0: 'red', 1: 'orange', 2: 'green', 3: 'blue', 4: 'amber', 5: 'grey', 6: 'teal', 7: 'indigo', 8: 'purple' };

/** Mốc của trạng thái hiển thị buồng phòng: hiển thị = 4 + `EHousekeepingStatus` (0 Bẩn … 4 Không làm phiền). */
export const HK_TONE_BASE = 4;

/**
 * Hàm làm gì: sắc của một trạng thái hiển thị (lạ ⇒ xám).
 * @param display trạng thái hiển thị 0..8.
 * @returns tên tông. Tác dụng phụ: không.
 */
export function displayPalette(display: number): RpTone {
  return DISPLAY_TONES[display] ?? 'grey';
}

/** Sắc của một trạng thái buồng phòng (`EHousekeepingStatus` 0..4); lạ / trống ⇒ xám. */
export function housekeepingPalette(status: number | null | undefined): RpTone {
  return typeof status === 'number' && status >= 0 ? displayPalette(HK_TONE_BASE + status) : 'grey';
}
