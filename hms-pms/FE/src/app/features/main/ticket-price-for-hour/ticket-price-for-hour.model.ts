// ticket-price-for-hour.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/TicketPriceForHour (api.yaml · model.yaml · screens.yaml). Controller = entity gốc = TicketPriceForHour, con 1-N TicketPriceForHourItem, tham số một dòng mỗi khách sạn TicketPriceHourSetting.
// Vai trò TÁCH BẠCH: *DTO (đọc, khớp DTO của BE — KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò, A-83) · *Command (ghi — trường của form; thân gửi thật do hàm thuần ở ticket-price-for-hour.util.ts dựng).
// Lệnh Thêm tiêu đề KHÔNG mang `isActive` (R-04-02-9: máy chủ luôn ghi tắt); lệnh Sửa mang đủ `isActive` + loại phòng / nhóm ĐÃ LƯU (máy chủ từ chối giá trị khác — R-04-02-8).
// Kiểu lô (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách tiêu đề = 50 (R-04-02-24; model.yaml listStandard.pageSize.default). BE tự ép 50 khi không gửi, cắt ở 100. */
export const HOUR_PAGE_SIZE = 50;

/** Cỡ trang của lưới mốc = 50, lớn hơn tối đa 25 mốc nên luôn một trang (R-04-02-26, UI-04-02-5). */
export const HOUR_ITEM_PAGE_SIZE = 50;

/** Cỡ trang khi lấy MỌI mốc của tiêu đề để so giá bất thường (≤ 25 mốc — một lần gọi là đủ). */
export const HOUR_ITEM_COMPARE_SIZE = 100;

/** Miền số giờ của mốc (R-04-02-14). */
export const HOUR_MIN = 0;
export const HOUR_MAX = 24;

/** Độ dài tối đa của Tên (R-04-02-5). */
export const HOUR_NAME_MAX_LENGTH = 200;

/** Miền «Chuyển giá ngày sau N giờ» (R-04-02-30; trống = không chuyển). */
export const HOUR_TO_DAY_MIN = 1;
export const HOUR_TO_DAY_MAX = 24;

/** EHourTierMode.SmallestNotBelow — mốc nhỏ nhất không nhỏ hơn số giờ tính (mặc định). */
export const HOUR_MODE_SMALLEST = 0;
/** EHourTierMode.LargestNotAbove — mốc lớn nhất không vượt quá số giờ tính. */
export const HOUR_MODE_LARGEST = 1;

/** Địa chỉ TƯƠNG ĐỐI của hai ô LỌC ở tiêu đề cột (g-cell-find ghép `serverAPI`): mọi trạng thái, của khách sạn đang mở. */
export const HOUR_ROOM_TYPE_FILTER_API = 'api/main/TicketPriceForHour/SearchRoomTypes';
export const HOUR_PARTNER_GROUP_FILTER_API = 'api/main/TicketPriceForHour/SearchPartnerGroups';

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── Tiêu đề ────────────────────────────────────────────────────────────────

/** Tiêu đề giá giờ. Các trường «chỉ chi tiết» (cách chọn mốc, số mốc, giờ thiếu) chỉ có ở GetById / Create / Edit (danh sách để trống). */
export class TicketPriceForHourDTO {
  id: number;
  roomTypeId: number;
  roomTypeName?: string | null;
  partnerGroupId: number;
  partnerGroupName?: string | null;
  name: string;
  isActive: boolean;
  hourTierMode?: number | null;
  itemCount?: number | null;
  missingToHour?: number | null;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Lệnh ghi của form tiêu đề (CreateTicketPriceForHourCommand / EditTicketPriceForHourCommand). */
export class TicketPriceForHourCommand {
  id?: number;
  name?: string;
  roomTypeId?: number | null;
  roomTypeName?: string | null;
  partnerGroupId?: number | null;
  partnerGroupName?: string | null;
  isActive: boolean;

  /** Dựng lệnh từ bản ghi đọc: có `dto` ⇒ chép mọi trường (hộp Sửa nạp sẵn); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: TicketPriceForHourDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một mục ô chọn / ô lọc loại phòng, nhóm nguồn khách (`displayName` đã gồm nhãn «(chưa có giá giờ)» do máy chủ dựng — R-04-02-29). */
export interface TicketPriceForHourOptionDTO {
  id: number;
  name: string;
  displayName: string;
}

// ─── Mốc giờ ────────────────────────────────────────────────────────────────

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

/** Lệnh ghi mốc (Create / Edit; Edit thêm `id`). Tiêu đề cha do màn truyền, người dùng không chọn (R-04-02-20). */
export class TicketPriceForHourItemCommand {
  id?: number;
  ticketPriceForHourId?: number | null;
  hour?: number | null;
  priceMonday?: number | null;
  priceTuesday?: number | null;
  priceWednesday?: number | null;
  priceThursday?: number | null;
  priceFriday?: number | null;
  priceSaturday?: number | null;
  priceSunday?: number | null;

  /** Dựng lệnh từ mốc đọc được; không truyền ⇒ lệnh trống. */
  constructor(dto?: TicketPriceForHourItemDTO) {
    if (dto) { Object.assign(this, dto); }
  }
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
