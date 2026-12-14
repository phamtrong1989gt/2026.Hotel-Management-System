// parts/tpel-board.model.ts — kiểu dùng chung của các khối màn «Phụ phí đến sớm và về muộn». HẰNG + KIỂU thuần, không phụ thuộc Angular.

/** Bảy cột giá theo thứ tự GÕ như màn «Giá theo giờ»: Thứ hai … Chủ nhật. */
export const TPEL_DAYS = ['priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday', 'priceSunday'] as const;

export type TpelDay = typeof TPEL_DAYS[number];

/** Hai cột cuối tuần (tô nền xám nhạt). */
export const TPEL_WEEKEND: ReadonlySet<TpelDay> = new Set<TpelDay>(['priceSaturday', 'priceSunday']);

/** Hai phần của một bảng phụ phí: nhận phòng sớm · trả phòng muộn. */
export type TpelPhase = 'early' | 'late';

export const TPEL_PHASES: readonly TpelPhase[] = ['early', 'late'];

/** Miền số giờ của một mốc (R-04-03-15) và số mốc tối đa mỗi phần (R-04-03-27). */
export const TPEL_HOUR_MIN = 0;
export const TPEL_HOUR_MAX = 24;
export const TPEL_MAX_TIERS = 25;

/** Một mốc giờ lệch đang sửa trên lưới (ô được phép trống trước khi lưu; `id = 0` = mốc mới). */
export type TpelTier = { id: number; hour: number | null } & Record<TpelDay, number | null>;

/** Một bảng phụ phí (`id = 0` = bảng mới chưa lưu). */
export interface TpelTable {
  id: number;
  roomTypeId: number;
  partnerGroupId: number;
  name: string;
  isActive: boolean;
  early: TpelTier[];
  late: TpelTier[];
}

/** Thứ lưới phát ra khi bấm «Lưu»: tên, «Đang áp dụng» và TOÀN BỘ mốc hai phần (mốc vắng = bị xoá). */
export interface TpelBoardSave {
  name: string;
  isActive: boolean;
  early: TpelTier[];
  late: TpelTier[];
}

/** Trạng thái của một loại phòng với nhóm đang chọn: đang áp dụng · đang áp dụng mà thiếu giá giờ đầu · có bảng nhưng tắt · chưa có bảng. */
export type TpelRoomStatus = 'ok' | 'gap' | 'off' | 'none';

export interface TpelRoomView {
  id: number;
  name: string;
  stopped: boolean;
  status: TpelRoomStatus;
  /** Số mốc đến sớm / về muộn của bảng đang xét. */
  early: number;
  late: number;
}

/** Cách tính mốc của khách sạn (khai ở màn «Giá theo giờ», ở đây chỉ đọc) và giờ chuẩn nhận / trả phòng. */
export interface TpelSetting {
  /** 0 = mốc cao hơn (mốc nhỏ nhất không nhỏ hơn số giờ tính) · 1 = mốc thấp hơn (mốc lớn nhất không vượt số giờ tính). */
  hourTierMode: number;
  graceMinutes: number;
  checkInTime: string;
  checkOutTime: string;
}

/** Tên, «Đang áp dụng» và các mốc đang hiện trên lưới có ĐÚNG như bảng `table` không (không xét Id; khoảng trắng quanh tên bỏ qua). */
export function sameAsShown(
  table: Pick<TpelTable, 'name' | 'isActive' | 'early' | 'late'>,
  name: string | null,
  isActive: boolean,
  rows: Record<TpelPhase, readonly Pick<TpelTier, 'hour' | TpelDay>[]>,
): boolean {
  if ((name ?? '').trim() !== table.name.trim() || isActive !== table.isActive) return false;
  return TPEL_PHASES.every((phase) => {
    const items = [...table[phase]].sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0));
    const shown = rows[phase];
    return items.length === shown.length && items.every((item, index) => shown[index].hour === item.hour && TPEL_DAYS.every((day) => shown[index][day] === item[day]));
  });
}
