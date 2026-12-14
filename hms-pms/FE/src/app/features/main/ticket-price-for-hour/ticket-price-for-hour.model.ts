// ticket-price-for-hour.model.ts — kiểu và hằng của màn «Giá theo giờ» (F-04-02; _contracts/modules/TicketPriceForHour/api.yaml).
// Màn MỘT TRANG: đọc cả nhóm đối tác (GetBoard), lưu cả bảng một lần (SaveTable), xoá bảng (DeleteTable), tham số (GetSetting / SaveSetting).
// KHÔNG có HotelId ở dữ liệu bảng giá: khách sạn do máy chủ suy từ vai trò (A-83).

/** Miền số giờ của mốc (R-04-02-14). */
export const HOUR_MIN = 0;
export const HOUR_MAX = 24;

/** Số mốc tối đa của một bảng (giờ 0..24 không trùng — R-04-02-26). */
export const HOUR_MAX_TIERS = 25;

/** Độ dài tối đa của Tên (R-04-02-5). */
export const HOUR_NAME_MAX_LENGTH = 200;

/** Miền «Chuyển giá ngày sau N giờ» (R-04-02-30; trống = không chuyển). */
export const HOUR_TO_DAY_MIN = 1;
export const HOUR_TO_DAY_MAX = 24;

/** EHourTierMode.SmallestNotBelow — mốc nhỏ nhất không nhỏ hơn số giờ tính (mặc định, «mốc cao hơn»). */
export const HOUR_MODE_SMALLEST = 0;
/** EHourTierMode.LargestNotAbove — mốc lớn nhất không vượt quá số giờ tính («mốc thấp hơn»). */
export const HOUR_MODE_LARGEST = 1;

/** Một mốc giờ kèm bảy giá theo thứ. */
export class TicketPriceForHourItemDTO {
  id: number;
  ticketPriceForHourId: number;
  hour: number;
  priceMonday: number;
  priceTuesday: number;
  priceWednesday: number;
  priceThursday: number;
  priceFriday: number;
  priceSaturday: number;
  priceSunday: number;
  isNET?: boolean | null;
}

/** Một bảng giá (loại phòng × nhóm đối tác) kèm mọi mốc. `updatedDate ?? createdDate` là phiên bản của CẢ bảng (R-04-02-48). */
export class TicketPriceForHourTableDTO {
  id: number;
  roomTypeId: number;
  partnerGroupId: number;
  name: string;
  isActive: boolean;
  createdDate: string;
  updatedDate?: string | null;
  items: TicketPriceForHourItemDTO[];
}

/** Một nhóm đối tác của ô chọn. */
export interface TicketPriceForHourGroupDTO {
  id: number;
  name: string;
  /** Đang Sử dụng. */
  status: boolean;
  /** Có ít nhất một bảng đang áp dụng (R-04-02-29). */
  hasActivePrice: boolean;
}

/** Một loại phòng ở cột trái. */
export interface TicketPriceForHourRoomDTO {
  id: number;
  code: string;
  name: string;
  /** Đang Sử dụng (loại đã ngừng chỉ có mặt khi còn bảng giá). */
  status: boolean;
}

/** Toàn bộ dữ liệu của màn cho một nhóm đối tác (GET GetBoard). */
export interface TicketPriceForHourBoardDTO {
  /** Nhóm của `tables`; null khi khách sạn chưa có nhóm đối tác. */
  partnerGroupId: number | null;
  partnerGroups: TicketPriceForHourGroupDTO[];
  roomTypes: TicketPriceForHourRoomDTO[];
  tables: TicketPriceForHourTableDTO[];
  hourTierMode: number;
  hourToDayAfterHours?: number | null;
  graceMinutes: number;
}

/** Một mốc trong lệnh lưu bảng: `id` trống = mốc mới; giá để trống giữ null (máy chủ báo thiếu, không ghi 0). */
export interface TicketPriceForHourTierCommand {
  id: number | null;
  hour: number | null;
  priceMonday: number | null;
  priceTuesday: number | null;
  priceWednesday: number | null;
  priceThursday: number | null;
  priceFriday: number | null;
  priceSaturday: number | null;
  priceSunday: number | null;
}

/** Lệnh lưu CẢ MỘT bảng (POST SaveTable): `items` là toàn bộ mốc sau khi lưu — mốc đang có mà vắng = bị xoá. */
export interface SaveTicketPriceForHourTableCommand {
  id: number | null;
  roomTypeId: number;
  partnerGroupId: number;
  /** Để trống khi thêm mới ⇒ máy chủ đặt «{loại phòng} · {nhóm}». */
  name: string;
  isActive: boolean;
  items: TicketPriceForHourTierCommand[];
  expectedUpdatedDate: string | null;
}

/** Lệnh xoá một bảng cùng mọi mốc (POST DeleteTable). */
export interface DeleteTicketPriceForHourTableCommand {
  id: number;
  expectedUpdatedDate: string | null;
}

// ─── Tham số giá giờ (một dòng mỗi khách sạn) ───────────────────────────────

/** Một cặp (loại phòng, nhóm) trong cảnh báo thiếu giá ngày (R-04-02-33). */
export interface TicketPriceHourSettingPairDTO {
  roomTypeName: string;
  partnerGroupName: string;
}

/** Cảnh báo mềm sau khi lưu tham số (R-04-02-33) — chỉ có ở phản hồi của SaveSetting. */
export interface TicketPriceHourSettingWarningsDTO {
  hasWarnings: boolean;
  missingDayPricePairCount: number;
  missingDayPricePairs: TicketPriceHourSettingPairDTO[];
  missingDayPriceMessage?: string | null;
  hourHeaderNames: string[];
  ealHeaderNames: string[];
}

/** Tham số giá giờ đang dùng; `isDefault` = khách sạn chưa có dòng tham số (R-04-02-30). */
export class TicketPriceHourSettingDTO {
  hourTierMode: number;
  hourToDayAfterHours?: number | null;
  isDefault?: boolean;
  warnings?: TicketPriceHourSettingWarningsDTO | null;
  /** Khách sạn của tham số (khách sạn đang làm việc khi chưa có dòng) — hộp gửi lại khi lưu, máy chủ từ chối nếu khách sạn đã đổi (A-142). */
  hotelId?: number | null;
  /** Mốc khoá lạc quan của dòng tham số (trống khi chưa có dòng) — A-142. */
  createdDate?: string | null;
  updatedDate?: string | null;
}

/** Lệnh lưu tham số (SaveTicketPriceHourSettingCommand). Thân gửi LUÔN đủ hai trường: số giờ trống = không chuyển giá ngày. */
export class TicketPriceHourSettingCommand {
  hourTierMode?: number | null;
  hourToDayAfterHours?: number | null;
  /** Khách sạn của hộp LÚC MỞ (A-142). */
  hotelId?: number | null;
  /** Mốc của dòng tham số lúc mở (null khi chưa có dòng) — A-142. */
  expectedUpdatedDate?: string | null;

  /** Dựng lệnh từ tham số đọc được; không truyền ⇒ lệnh trống. */
  constructor(dto?: TicketPriceHourSettingDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}
