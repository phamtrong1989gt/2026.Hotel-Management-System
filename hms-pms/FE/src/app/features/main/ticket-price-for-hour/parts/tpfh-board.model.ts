// parts/tpfh-board.model.ts — kiểu dùng chung của các khối màn «Giá theo giờ». HẰNG + KIỂU thuần, không phụ thuộc Angular.
import type { TicketPriceForHourItemDTO } from '../ticket-price-for-hour.model';

/** Bảy cột giá theo thứ tự GÕ: Thứ hai … Chủ nhật (ui-design UI-H-1: gõ Thứ hai là cả tuần có giá, rồi sửa cuối tuần). */
export const HOUR_BOARD_DAYS = ['priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday', 'priceSunday'] as const;

export type HourBoardDay = typeof HOUR_BOARD_DAYS[number];

/** Hai cột cuối tuần (tô nền xám nhạt). */
export const HOUR_BOARD_WEEKEND: ReadonlySet<HourBoardDay> = new Set<HourBoardDay>(['priceSaturday', 'priceSunday']);

/** Trạng thái giá của một loại phòng với nhóm đang chọn: đang áp dụng · đang áp dụng mà thiếu giá giờ đầu / chưa có mốc · có bảng nhưng tắt · chưa có bảng. */
export type TpfhRoomStatus = 'ok' | 'gap' | 'noTier' | 'off' | 'none';

export interface TpfhRoomView {
  id: number;
  name: string;
  /** Loại phòng đã ngừng sử dụng (chỉ hiện khi còn bảng giá). */
  stopped: boolean;
  status: TpfhRoomStatus;
  /** Số mốc giờ của bảng đang xét. */
  tiers: number;
}

/** Một mốc giờ đang sửa trên lưới (ô được phép trống trước khi lưu; `id = 0` = mốc mới). */
export type TpfhTierDraft = Pick<TicketPriceForHourItemDTO, 'id'> & { hour: number | null } & Record<HourBoardDay, number | null>;

/** Một bảng giá trên màn (`id = 0` = bảng mới chưa lưu). Bản đọc của máy chủ (`TicketPriceForHourTableDTO`) khớp kiểu này. */
export interface TpfhTable {
  id: number;
  roomTypeId: number;
  partnerGroupId: number;
  name: string;
  isActive: boolean;
  createdDate?: string | null;
  updatedDate?: string | null;
  items: TpfhTierDraft[];
}

/** Thứ lưới phát ra khi bấm «Lưu»: tên, «Đang áp dụng» và TOÀN BỘ mốc (mốc vắng = bị xoá). */
export interface TpfhBoardSave {
  name: string;
  isActive: boolean;
  items: TpfhTierDraft[];
}
