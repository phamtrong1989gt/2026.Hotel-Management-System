// system-date.util.ts — phần thuần của «Ngày HT» trên thanh trên cùng (dev 2026-12-11): chọn nguồn đọc theo quyền và tách ngày để hiện.

/** Nguồn đọc ngày hệ thống: API SẴN CÓ (quyền Index của chức năng `module`), `field` = tên trường ngày trong `data`. */
export interface SystemDateSource {
  module: 'NightAudit' | 'RoomBlock' | 'Reservation';
  path: string;
  field: 'businessDate' | 'date' | 'systemDate';
}

/** Theo thứ tự ưu tiên: hai API đầu chỉ trả ngày; «Đặt phòng» trả kèm dữ liệu form nên xếp cuối. */
export const SYSTEM_DATE_SOURCES: readonly SystemDateSource[] = [
  { module: 'NightAudit', path: '/api/main/NightAudit/CurrentDate', field: 'businessDate' },
  { module: 'RoomBlock', path: '/api/main/RoomBlock/GetSystemDate', field: 'date' },
  { module: 'Reservation', path: '/api/main/Reservation/GetFormContext', field: 'systemDate' },
];

/** Nguồn đầu tiên vai trò đang chọn được xem; không có ⇒ null (không hiện «Ngày HT»). */
export function pickSystemDateSource(canView: (module: SystemDateSource['module']) => boolean): SystemDateSource | null {
  return SYSTEM_DATE_SOURCES.find((source) => canView(source.module)) ?? null;
}

/** Thứ (0 = Chủ nhật) và `dd/MM/yyyy`. */
export interface SystemDayParts {
  dow: number;
  day: string;
}

/** `yyyy-MM-dd…` → thứ + ngày để hiện (ngày thuần, không đổi múi giờ); sai dạng / trống ⇒ null. */
export function systemDayParts(value: unknown): SystemDayParts | null {
  const match = typeof value === 'string' ? /^(\d{4})-(\d{2})-(\d{2})/.exec(value) : null;
  if (!match) return null;
  const [, year, month, day] = match;
  return { dow: new Date(Date.UTC(+year, +month - 1, +day)).getUTCDay(), day: `${day}/${month}/${year}` };
}
