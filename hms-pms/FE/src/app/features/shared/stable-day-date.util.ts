// shared/stable-day-date.util.ts — Date ỔN ĐỊNH cho binding `[ngModel]` của ô ngày (ct-date) khi model của màn giữ ngày dạng chuỗi `yyyy-MM-dd`.
//
// VÌ SAO: `[ngModel]="asDate(day)"` mà mỗi lần gọi trả về `new Date(...)` MỚI ⇒ mỗi lượt kiểm thay đổi NgModel thấy giá trị «đổi» (so `Object.is`)
// ⇒ hẹn `setValue` trong microtask + `markForCheck` ⇒ zone.js chạy lượt kiểm mới ⇒ lại một Date mới … ⇒ VÒNG LẶP VÔ HẠN, tab treo ngay khi ô ngày có giá trị
// (lỗi 2026-12-03 ở `/declaration/guest-list`; cùng mẫu ở báo cáo vận hành và kiểm toán đêm). Hàm này trả CÙNG MỘT đối tượng cho cùng một ngày.
// KHÔNG sửa đối tượng trả về (dùng chung) — ct-date chỉ gán, không đột biến.

const DAY_RE = /^(\d{4})-(\d{2})-(\d{2})/;
const cache = new Map<string, Date>();

/**
 * Hàm làm gì: `yyyy-MM-dd` (hoặc chuỗi ISO bắt đầu bằng ngày) ⇒ Date lúc 00:00 giờ máy, LUÔN cùng một đối tượng cho cùng một ngày.
 * Tham số: `day` chuỗi ngày (trống / sai dạng ⇒ null). Trả về: Date dùng chung hoặc null. Tác dụng phụ: nhớ đệm theo ngày (tối đa một Date mỗi ngày đã gặp).
 */
export function stableDayDate(day: string | null | undefined): Date | null {
  const m = day ? DAY_RE.exec(day.trim()) : null;
  if (!m) return null;
  const key = `${m[1]}-${m[2]}-${m[3]}`;
  let date = cache.get(key);
  if (!date) {
    date = new Date(+m[1], +m[2] - 1, +m[3]);
    cache.set(key, date);
  }
  return date;
}
