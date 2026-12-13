// ticket-price-for-day.model.ts — DTO / Command của «Giá theo ngày» (api.yaml TicketPriceForDay). Ngày đi và về dạng chuỗi 'yyyy-MM-dd'; client KHÔNG gửi HotelId (A-83).

/** Một loại phòng đang Sử dụng (ô chọn). */
export interface DayPriceRoomTypeOptionDTO {
  id: number;
  code: string;
  name: string;
}

/** Một nhóm nguồn khách đang Sử dụng; hasPrice = false ⇒ nhãn «(chưa có giá)» (R-04-01-39a). */
export interface DayPriceGroupOptionDTO {
  id: number;
  name: string;
  hasPrice: boolean;
}

export interface DayPriceOptionsDTO {
  roomTypes: DayPriceRoomTypeOptionDTO[];
  partnerGroups: DayPriceGroupOptionDTO[];
}

/** Hàng lưới: prices xếp đúng thứ tự DayPriceGridDTO.dates; null = chưa có bản ghi (khác giá 0). */
export interface DayPriceGridRowDTO {
  roomTypeId: number;
  code: string;
  name: string;
  prices: (number | null)[];
}

export interface DayPriceGridDTO {
  fromDate: string;
  toDate: string;
  partnerGroupId: number;
  dates: string[];
  rows: DayPriceGridRowDTO[];
  hasAnyPrice: boolean;
}

/** Ngữ cảnh của lần Tìm kiếm gần nhất thành công (R-04-01-19). */
export interface DayPriceContextCommand {
  fromDate: string;
  toDate: string;
  roomTypeIds: number[];
  partnerGroupId: number;
}

export interface DayPriceCellCommand {
  roomTypeId: number;
  date: string;
  oldPrice: number | null;
  newPrice: number;
}

export interface ApplyDayPriceCommand extends DayPriceContextCommand {
  cells: DayPriceCellCommand[];
}

/** weekdays: 0 = Chủ nhật … 6 = Thứ bảy. */
export interface DeleteDayPriceCommand extends DayPriceContextCommand {
  weekdays: number[];
  /** Số ô có giá mà hộp xác nhận đã nêu; máy chủ không xoá nếu số đang có đã khác (R-04-01-27). */
  expectedCount: number;
}

export interface DayPriceWriteResultDTO {
  createdCount: number;
  updatedCount: number;
  deletedCount: number;
  skippedCount: number;
}

/** 0 không điều chỉnh · 1 phần trăm · 2 số tiền (R-04-01-32). */
export const DAY_PRICE_ADJUST = { keep: 0, percent: 1, amount: 2 } as const;
/** 0 cộng · 1 trừ. */
export const DAY_PRICE_DIRECTION = { add: 0, subtract: 1 } as const;
/** 0 bỏ qua ô đích đã có giá · 1 ghi đè (R-04-01-33). */
export const DAY_PRICE_OVERWRITE = { skip: 0, overwrite: 1 } as const;

/** Tham số sao chép — giao diện LUÔN gửi đủ trường (adjustDirection / adjustValue = null khi không điều chỉnh). */
export interface CopyDayPriceCommand {
  sourcePartnerGroupId: number;
  sourceFromDate: string;
  sourceToDate: string;
  targetPartnerGroupId: number;
  targetFromDate: string;
  roomTypeIds: number[];
  adjustMode: number;
  adjustDirection: number | null;
  adjustValue: number | null;
  overwriteMode: number;
}

export interface CopyDayPricePreviewCommand extends CopyDayPriceCommand {
  pageIndex: number;
  pageSize: number;
}

export interface ApplyCopyDayPriceCommand extends CopyDayPriceCommand {
  previewDigest: string;
}

export type DayPriceCopyStatus =
  | 'TAO_MOI' | 'CAP_NHAT' | 'BO_QUA_NGUON_TRONG' | 'BO_QUA_DICH_CO_GIA' | 'BO_QUA_KHONG_DOI' | 'LOI_GIA_AM' | 'LOI_VUOT_TRAN';

export interface DayPriceCopyCellDTO {
  no: number;
  roomTypeId: number;
  roomTypeCode: string;
  roomTypeName: string;
  sourceDate: string;
  targetDate: string;
  sourcePrice: number | null;
  targetPrice: number | null;
  newPrice: number | null;
  status: DayPriceCopyStatus;
}

export interface DayPriceCopyPreviewDTO {
  items: DayPriceCopyCellDTO[];
  totalRows: number;
  pageIndex: number;
  pageSize: number;
  targetFromDate: string;
  targetToDate: string;
  createCount: number;
  updateCount: number;
  skipSourceEmptyCount: number;
  skipTargetHasPriceCount: number;
  skipUnchangedCount: number;
  negativeCount: number;
  overMaxCount: number;
  previewDigest: string;
}

/** Cỡ trang bảng xem trước: mặc định 50, tối đa 100 (R-04-01-35). */
export const DAY_PRICE_PREVIEW_PAGE_SIZE = 50;
export const DAY_PRICE_PREVIEW_PAGE_SIZES = [20, 50, 100];
