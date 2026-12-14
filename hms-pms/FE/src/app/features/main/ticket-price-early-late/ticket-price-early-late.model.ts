// ticket-price-early-late.model.ts — kiểu của màn «Phụ phí đến sớm và về muộn» (F-04-03; _contracts/modules/TicketPriceEarlyLate/api.yaml).
// Màn MỘT TRANG: đọc cả nhóm đối tác (GetBoard), lưu cả bảng một lần (SaveTable), xoá bảng (DeleteTable).
// KHÔNG có HotelId: khách sạn do máy chủ suy từ vai trò (A-83).

/** ETicketPriceEALCheckInItemType.CheckInSom — phần «Đến sớm» (R-04-03-14). */
export const EAL_TYPE_CHECK_IN = 0;
/** ETicketPriceEALCheckInItemType.CheckOutMuon — phần «Về muộn» (R-04-03-14). */
export const EAL_TYPE_CHECK_OUT = 1;

/** Một mốc giờ kèm bảy giá theo thứ. */
export class TicketPriceEALItemDTO {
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

/** Một bảng phụ phí (loại phòng × nhóm đối tác) kèm mọi mốc của hai phần. `updatedDate ?? createdDate` là phiên bản của CẢ bảng (R-04-03-48). */
export class TicketPriceEALTableDTO {
  id: number;
  roomTypeId: number;
  partnerGroupId: number;
  name: string;
  isActive: boolean;
  createdDate: string;
  updatedDate?: string | null;
  items: TicketPriceEALItemDTO[];
}

/** Một nhóm đối tác của ô chọn. */
export interface TicketPriceEALGroupDTO {
  id: number;
  name: string;
  /** Đang Sử dụng. */
  status: boolean;
  /** Có ít nhất một bảng đang áp dụng (R-04-03-30). */
  hasActivePrice: boolean;
}

/** Một loại phòng ở cột trái. */
export interface TicketPriceEALRoomDTO {
  id: number;
  code: string;
  name: string;
  /** Đang Sử dụng (loại đã ngừng chỉ có mặt khi còn bảng). */
  status: boolean;
}

/** Toàn bộ dữ liệu của màn cho một nhóm đối tác (GET GetBoard). */
export interface TicketPriceEALBoardDTO {
  /** Nhóm của `tables`; null khi khách sạn chưa có nhóm đối tác. */
  partnerGroupId: number | null;
  partnerGroups: TicketPriceEALGroupDTO[];
  roomTypes: TicketPriceEALRoomDTO[];
  tables: TicketPriceEALTableDTO[];
  /** Cách chọn mốc của khách sạn (khai ở màn «Giá theo giờ»). */
  hourTierMode: number;
  graceMinutes: number;
  /** Giờ chuẩn nhận / trả phòng của khách sạn («HH:mm»). */
  checkInTime: string;
  checkOutTime: string;
}

/** Một mốc trong lệnh lưu bảng: `id` trống = mốc mới; giá để trống giữ null (máy chủ báo thiếu, không ghi 0). */
export interface TicketPriceEALTierCommand {
  id: number | null;
  type: number;
  hour: number | null;
  priceMonday: number | null;
  priceTuesday: number | null;
  priceWednesday: number | null;
  priceThursday: number | null;
  priceFriday: number | null;
  priceSaturday: number | null;
  priceSunday: number | null;
}

/** Lệnh lưu CẢ MỘT bảng (POST SaveTable): `items` là toàn bộ mốc hai phần sau khi lưu — mốc đang có mà vắng = bị xoá. */
export interface SaveTicketPriceEALTableCommand {
  id: number | null;
  roomTypeId: number;
  partnerGroupId: number;
  /** Để trống khi thêm mới ⇒ máy chủ đặt «{loại phòng} · {nhóm}». */
  name: string;
  isActive: boolean;
  items: TicketPriceEALTierCommand[];
  expectedUpdatedDate: string | null;
}

/** Lệnh xoá một bảng cùng mọi mốc (POST DeleteTable). */
export interface DeleteTicketPriceEALTableCommand {
  id: number;
  expectedUpdatedDate: string | null;
}
