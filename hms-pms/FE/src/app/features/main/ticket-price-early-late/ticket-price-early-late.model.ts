// ticket-price-early-late.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/TicketPriceEarlyLate (api.yaml · model.yaml · screens.yaml). Controller = TicketPriceEarlyLate, entity gốc TicketPriceEALCheckIn, con 1-N TicketPriceEALCheckInItem.
// Vai trò TÁCH BẠCH: *DTO (đọc, khớp DTO của BE — KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò, A-83) · *Command (ghi — trường của form; thân gửi thật do hàm thuần ở ticket-price-early-late.util.ts dựng).
// Lệnh Thêm tiêu đề KHÔNG mang `isActive` (R-04-03-9: máy chủ luôn ghi tắt); lệnh Sửa mang đủ `isActive` + loại phòng / nhóm ĐÃ LƯU (máy chủ từ chối giá trị khác — R-04-03-8).
// Kiểu lô (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách tiêu đề = 50 (R-04-03-25; model.yaml listStandard.pageSize.default). BE tự ép 50 khi không gửi, cắt ở 100. */
export const EAL_PAGE_SIZE = 50;

/** Cỡ trang của lưới mốc = 50, lớn hơn tối đa 25 mốc mỗi loại nên luôn một trang (R-04-03-27, UI-04-03-5). */
export const EAL_ITEM_PAGE_SIZE = 50;

/** Cỡ trang khi lấy MỌI mốc cùng loại để so giá bất thường (≤ 25 mốc mỗi loại — một lần gọi là đủ). */
export const EAL_ITEM_COMPARE_SIZE = 100;

/** ETicketPriceEALCheckInItemType.CheckInSom — đến sớm (R-04-03-14). */
export const EAL_TYPE_CHECK_IN = 0;
/** ETicketPriceEALCheckInItemType.CheckOutMuon — về muộn (R-04-03-14). */
export const EAL_TYPE_CHECK_OUT = 1;

/** Miền số giờ của mốc (R-04-03-15). */
export const EAL_HOUR_MIN = 0;
export const EAL_HOUR_MAX = 24;

/** Độ dài tối đa của Tên (R-04-03-5). */
export const EAL_NAME_MAX_LENGTH = 200;

/** Địa chỉ TƯƠNG ĐỐI của hai ô LỌC ở tiêu đề cột (g-cell-find ghép `serverAPI`): mọi trạng thái, của khách sạn đang mở. */
export const EAL_ROOM_TYPE_FILTER_API = 'api/main/TicketPriceEarlyLate/SearchRoomTypes';
export const EAL_PARTNER_GROUP_FILTER_API = 'api/main/TicketPriceEarlyLate/SearchPartnerGroups';

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── Tiêu đề ────────────────────────────────────────────────────────────────

/** Tiêu đề phụ phí. Các trường «chỉ chi tiết» (cách chọn mốc, số mốc, giờ thiếu) chỉ có ở GetById / Create / Edit (danh sách để trống). */
export class TicketPriceEALCheckInDTO {
  id: number;
  roomTypeId: number;
  roomTypeName?: string | null;
  partnerGroupId: number;
  partnerGroupName?: string | null;
  name: string;
  isActive: boolean;
  hourTierMode?: number | null;
  checkInSomItemCount?: number | null;
  checkOutMuonItemCount?: number | null;
  checkInSomMissingToHour?: number | null;
  checkOutMuonMissingToHour?: number | null;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Lệnh ghi của form tiêu đề (CreateTicketPriceEALCheckInCommand / EditTicketPriceEALCheckInCommand). */
export class TicketPriceEALCheckInCommand {
  id?: number;
  name?: string;
  roomTypeId?: number | null;
  roomTypeName?: string | null;
  partnerGroupId?: number | null;
  partnerGroupName?: string | null;
  isActive: boolean;

  /** Dựng lệnh từ bản ghi đọc: có `dto` ⇒ chép mọi trường (hộp Sửa nạp sẵn); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: TicketPriceEALCheckInDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một mục ô chọn / ô lọc loại phòng, nhóm nguồn khách (`displayName` đã gồm nhãn «(chưa có phụ phí)» do máy chủ dựng — R-04-03-30). */
export interface TicketPriceEALOptionDTO {
  id: number;
  name: string;
  displayName: string;
}

// ─── Mốc giờ lệch ───────────────────────────────────────────────────────────

/** Một mốc giờ lệch kèm bảy giá theo thứ. */
export class TicketPriceEALCheckInItemDTO {
  id: number;
  ticketPriceEALCheckInId: number;
  type: number;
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

/** Lệnh ghi mốc (Create / Edit; Edit thêm `id`). Tiêu đề cha và loại mốc do màn truyền, người dùng không chọn (R-04-03-14). */
export class TicketPriceEALCheckInItemCommand {
  id?: number;
  ticketPriceEALCheckInId?: number | null;
  type?: number | null;
  hour?: number | null;
  priceMonday?: number | null;
  priceTuesday?: number | null;
  priceWednesday?: number | null;
  priceThursday?: number | null;
  priceFriday?: number | null;
  priceSaturday?: number | null;
  priceSunday?: number | null;

  /** Dựng lệnh từ mốc đọc được; không truyền ⇒ lệnh trống. */
  constructor(dto?: TicketPriceEALCheckInItemDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}
