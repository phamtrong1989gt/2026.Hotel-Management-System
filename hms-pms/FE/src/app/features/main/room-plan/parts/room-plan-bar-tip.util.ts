// room-plan-bar-tip.util.ts — BỘ TOOLTIP RIÊNG của thanh đơn Lịch phòng (ui-review R-13, lượt 5): đúng TÁM mục của F-05-01 R-05-01-30 theo thứ tự spec — Mã đặt phòng · Phòng · Mã Online · Tên đoàn ·
// Người đặt (kèm điện thoại) · Nguồn khách hàng (tên đối tác) · Ngày đến · Ngày đi; giá trị trống hiện «---» (KHÔNG bỏ mục). Thay `barTooltipItems` cũ của room-plan.util.ts (đã gỡ ở lần chuyển sang màn thật 2026-12-06).
// Không Angular / DOM: chỉ `import type` (bộ nạp test node).

import type { RoomPlanBarDTO } from '../room-plan.model';

/** Giá trị hiển thị khi mục trống (spec R-05-01-30). */
export const BAR_TIP_EMPTY = '---';

/** Mã tám mục (thứ tự spec); nhãn ở i18n `room-plan.barTip.<mã>`. */
export type BarTipKey = 'bookingReference' | 'roomCode' | 'onlineCode' | 'bookingName' | 'orderer' | 'partnerName' | 'arrive' | 'leave';

/** Một mục tooltip. */
export interface BarTipItem { key: BarTipKey; value: string; }

/**
 * Hàm làm gì: tám mục tooltip của thanh đơn theo spec, mục trống = «---».
 * @param bar thanh đơn; @param roomCode mã phòng của dòng chứa thanh (thanh không mang mã phòng); @param fmt hàm ghi ngày giờ dd/MM/yyyy HH:mm.
 * @returns đúng 8 mục theo thứ tự. Tác dụng phụ: không.
 */
export function barTipItems(bar: RoomPlanBarDTO, roomCode: string | null | undefined, fmt: (iso: string) => string): BarTipItem[] {
  const text = (v: string | null | undefined) => (v ?? '').trim() || BAR_TIP_EMPTY;
  const who = [(bar.ordererFullName ?? '').trim(), (bar.ordererPhone ?? '').trim()].filter((x) => !!x).join(' · ');
  return [
    { key: 'bookingReference', value: text(bar.bookingReference) },
    { key: 'roomCode', value: text(roomCode) },
    { key: 'onlineCode', value: text(bar.onlineCode) },
    { key: 'bookingName', value: text(bar.bookingName) },
    { key: 'orderer', value: text(who) },
    { key: 'partnerName', value: text(bar.partnerName) },
    { key: 'arrive', value: text(bar.checkInTime ? fmt(bar.checkInTime) : '') },
    { key: 'leave', value: text(bar.checkOutTime ? fmt(bar.checkOutTime) : '') },
  ];
}
