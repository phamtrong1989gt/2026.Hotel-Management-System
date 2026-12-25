// guest-report.model.ts — kiểu dữ liệu FE của module Báo cáo khách #48 (MOD-15 · F-15-14 … F-15-19 — A-133). Chép ĐÚNG tên / kiểu của DTO / Query / Command BE
// (`BE/Modules/App.Modules.PMS/Application/DTO/GuestReport*DTO.cs`, `Command/GuestReport*.cs`, `Domain/EGuestReportKind.cs`) ở dạng camelCase.
// Module CHỈ ĐỌC (R-15-14-1): không lệnh ghi; HotelId KHÔNG do client gửi (A-83). Ngày máy chủ trả chuỗi ISO; FE gửi `yyyy-MM-dd`.

/** Tham chiếu tối thiểu tới người dùng lõi (MinApplicationUserDTO của BE). */
export interface GuestReportUserDTO { id?: number; userName?: string; displayName?: string; fullName?: string; }

/** Bốn hành động của controller GuestReport (= `[AuthorizePermission]` của BE = script sso-114; DEV CHỐT 7). */
export const GUEST_REPORT_ROLE_ACTIONS = ['Index', 'Detail', 'Export', 'Print'] as const;

/** `EGuestReportKind` của BE (trường `Report` của lệnh Xuất / In) — mỗi báo cáo một trang / một route con. */
export const GUEST_REPORT_KIND = {
  GuestsByNationality: 0,
  CancelNoShow: 1,
  StayLength: 2,
  ServiceUsage: 3,
  GuestPayments: 4,
  Orders: 5,
} as const;
export type GuestReportKind = (typeof GUEST_REPORT_KIND)[keyof typeof GUEST_REPORT_KIND];

/** Cỡ trang cho phép (DC-14) và mặc định. */
export const GUEST_REPORT_PAGE_SIZES: readonly number[] = [20, 50, 100];
export const GUEST_REPORT_PAGE_SIZE = 50;
/** Khoảng tối đa (R-15-14-6). */
export const GUEST_REPORT_MAX_DAYS = 366;
/** Độ dài tối đa ô tìm kiếm / số phòng (R-15-17-9, R-15-19-9). */
export const GUEST_REPORT_KEYWORD_MAX = 50;
/** Số người ghi tối đa mỗi lần lọc (R-15-17-10). */
export const GUEST_REPORT_MAX_USERS = 100;
/** Mã ca lớn nhất (int của BE — R-15-18-10). */
export const GUEST_REPORT_MAX_SHIFT = 2_147_483_647;
/** Số mã đơn tối đa mỗi lần lật trang F-15-19 (R-15-19-29). */
export const GUEST_REPORT_ORDER_BATCH = 100;
/** Trang ô Đối tác ban đầu (≤ 100 — tìm tiếp qua máy chủ). */
export const GUEST_REPORT_OPTION_PAGE = 100;
/** Chữ chờ hiện sau 10 giây đang tính (UI-15-xx chung). */
export const GUEST_REPORT_SLOW_MS = 10_000;
/** Bốn giá trị PaymentKind (0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Ghi công nợ — R-15-18-9). */
export const PAYMENT_KINDS: readonly number[] = [0, 1, 2, 3];

/** Một mục của ô lọc (kể cả Ngừng sử dụng — `status` false). */
export interface GuestReportOptionDTO { id: number; code: string; name: string; status: boolean; parentId?: number | null; }

/** Ngữ cảnh màn (GET GetContext). */
export interface GuestReportContextDTO {
  hotelId: number;
  hotelName: string;
  hotelActive: boolean;
  systemDate?: string | null;
  monthStart?: string | null;
  cancelFeeConfigured: boolean;
  pageSizes: number[];
  defaultPageSize: number;
  maxDays: number;
  exportLimit: number;
  printLimit: number;
  roomTypes: GuestReportOptionDTO[];
  serviceTypes: GuestReportOptionDTO[];
  revenueServices: GuestReportOptionDTO[];
  paymentServices: GuestReportOptionDTO[];
}

/** Đầu báo cáo (R-15-14-33). */
export interface GuestReportHeaderDTO {
  hotelName: string;
  address?: string | null;
  companyReportTitle1?: string | null;
  companyReportTitle2?: string | null;
  logo?: string | null;
  reportName: string;
  filterText: string;
  dataAt: string;
  systemDate: string;
  readMark?: number | null;
  notes: string[];
  userId: number;
  userObject?: GuestReportUserDTO | null;
}

/** Trang báo cáo chung (GuestReportPageDTO<TRow>). */
export interface GuestReportPageDTO<T> {
  header: GuestReportHeaderDTO;
  rows: T[];
  total?: T | null;
  totalRows: number;
  pageIndex: number;
  pageSize: number;
  hasSystemDay: boolean;
}

/** F-15-14 — một dòng quốc tịch / hạng khách. */
export interface GuestReportGuestRowDTO { id?: number | null; label: string; isDomestic?: boolean | null; isHighlighted?: boolean | null; guests: number; sharePercent?: number | null; }
/** F-15-14 — khối tổng hợp. */
export interface GuestReportGuestSummaryDTO { domestic: number; foreign: number; anonymized: number; totalGuests: number; staysWithoutGuest: number; }
/** F-15-14 — kết quả. */
export interface GuestReportGuestPageDTO extends GuestReportPageDTO<GuestReportGuestRowDTO> { summary: GuestReportGuestSummaryDTO; }

/** F-15-15 — một dòng loại phòng / nhóm nguồn khách. */
export interface GuestReportCancelRowDTO {
  id?: number | null; label: string; booked: number; cancelled: number; noShow: number;
  cancelPercent?: number | null; noShowPercent?: number | null; cancelNoShowPercent?: number | null; cancelFee?: number | null;
}
/** F-15-15 — kết quả. */
export interface GuestReportCancelPageDTO extends GuestReportPageDTO<GuestReportCancelRowDTO> { basisMode: number; cancelFeeNotConfigured: boolean; }

/** F-15-16 — một dòng loại phòng. */
export interface GuestReportStayRowDTO { id?: number | null; label: string; stays: number; nights: number; averageNights?: number | null; guests: number; averageGuests?: number | null; }
/** F-15-16 — kết quả. */
export interface GuestReportStayPageDTO extends GuestReportPageDTO<GuestReportStayRowDTO> { hourlyExcluded: number; }

/** F-15-17 — dòng con sản phẩm. */
export interface GuestReportServiceItemDTO { productName: string; quantity: number; price: number; total: number; }
/** F-15-17 — một giao dịch (hàng Tổng cùng kiểu). */
export interface GuestReportServiceUsageRowDTO {
  id: number; dateSystem?: string | null; bookingReference?: string | null; roomCode?: string | null; guestName?: string | null; serviceCode?: string | null; serviceName?: string | null;
  serviceTypeName?: string | null; quantity?: number | null; price?: number | null; discount: number; netAmount: number; serviceCharge: number; tax: number; total: number; isNet?: boolean | null;
  transactionKind?: string | null; mismatch?: number | null; note?: string | null; count: number | null; itemTotal?: number | null; createdUser: number; createdUserObject?: GuestReportUserDTO | null;
  createdUserName: string; items: GuestReportServiceItemDTO[];
}
/** F-15-17 — một dòng lệch (dải cảnh báo). */
export interface GuestReportMismatchDTO { transactionId: number; dateSystem: string; serviceName: string; amount: number; }
/** F-15-17 — kết quả. */
export interface GuestReportServiceUsagePageDTO extends GuestReportPageDTO<GuestReportServiceUsageRowDTO> { mismatchCount: number; mismatchAmount: number; mismatches: GuestReportMismatchDTO[]; }

/** F-15-18 — một giao dịch thanh toán (Số tiền = −Total). */
export interface GuestReportPaymentRowDTO {
  id: number; dateSystem: string; createdDate: string; bookingReference?: string | null; roomLabel: string; guestName?: string | null; serviceName?: string | null; paymentKind: number;
  paymentKindLabel: string; amount: number; paymentRef: string; shiftLabel: string; transactionKind: string; createdUser: number; createdUserObject?: GuestReportUserDTO | null; createdUserName: string;
}
/** F-15-18 — dòng bảng theo hình thức. */
export interface GuestReportPaymentMethodRowDTO {
  serviceId?: number | null; serviceName: string; isCash?: boolean | null; payment: number; deposit: number; refund: number; receivable: number; netReceived: number;
}
/** F-15-18 — dòng bảng tiền mặt theo ca. */
export interface GuestReportShiftRowDTO { shiftId?: number | null; label: string; noRealCash: boolean; cashIn: number; cashOut: number; netCash: number; }
/** F-15-18 — kết quả. */
export interface GuestReportPaymentPageDTO extends GuestReportPageDTO<GuestReportPaymentRowDTO> {
  methods: GuestReportPaymentMethodRowDTO[]; methodTotal?: GuestReportPaymentMethodRowDTO | null; shifts: GuestReportShiftRowDTO[]; shiftTotal?: GuestReportShiftRowDTO | null; crossCheckSkipped: boolean;
}

/** F-15-19 — một đơn (hàng Tổng cùng kiểu). */
export interface GuestReportOrderRowDTO {
  reservationId: number; bookingReference: string; orderStatus?: number | null; orderStatusLabel?: string | null; guestName?: string | null; partnerName?: string | null; roomCodes: string;
  checkIn?: string | null; checkOut?: string | null; nights?: number | null; roomCharge: number; otherServices: number; serviceAmount: number; discount: number; total: number; paid: number; receivable: number;
  remaining: number; partnerDebtRemaining: number; hasTransactions: boolean; count: number | null;
}
/** F-15-19 — kết quả lần gọi đầu. */
export interface GuestReportOrderPageDTO extends GuestReportPageDTO<GuestReportOrderRowDTO> { orderIds: number[]; }
/** M7 — một giao dịch của đơn (dấu lưu). */
export interface GuestReportOrderDetailRowDTO {
  id: number; dateSystem: string; createdDate: string; roomCode?: string | null; serviceName: string; group: string; quantity: number; total: number; page: number; transactionKind: string;
  createdUser: number; createdUserObject?: GuestReportUserDTO | null; createdUserName: string;
}
/** M7 — tổng theo nhóm. */
export interface GuestReportOrderGroupDTO { group: string; total: number; count: number; }
/** M7 — hộp chi tiết. */
export interface GuestReportOrderDetailDTO {
  reservationId: number; bookingReference: string; rows: GuestReportOrderDetailRowDTO[]; totalRows: number; pageIndex: number; pageSize: number; readMark: number; groups: GuestReportOrderGroupDTO[];
}

/** Bản In (POST Print). */
export interface GuestReportPrintDTO {
  report: number;
  header: GuestReportHeaderDTO;
  guests?: GuestReportGuestPageDTO | null;
  cancelNoShow?: GuestReportCancelPageDTO | null;
  stayLength?: GuestReportStayPageDTO | null;
  serviceUsage?: GuestReportServiceUsagePageDTO | null;
  payments?: GuestReportPaymentPageDTO | null;
  orders?: GuestReportOrderPageDTO | null;
}

/** Thân lệnh Xuất / In (GuestReportOutputCommand — ĐỦ 17 trường, lessons #13). */
export interface GuestReportOutputCommand {
  report: GuestReportKind;
  fromDate: string | null;
  toDate: string | null;
  viewMode: number;
  basisMode: number;
  roomTypeIds: number[];
  serviceTypeIds: number[];
  serviceIds: number[];
  createdUserIds: number[];
  paymentKinds: number[];
  partnerIds: number[];
  keyword: string | null;
  roomCode: string | null;
  shiftId: number | null;
  unassignedShiftOnly: boolean;
  includeCancelled: boolean;
  orderStatus: number;
}

/** Bộ lọc của màn (một bản cho mọi báo cáo; mỗi báo cáo đọc đúng ô của nó). */
export interface GuestReportFilter {
  fromDate: string | null;
  toDate: string | null;
  viewMode: number;
  basisMode: number;
  roomTypeIds: number[];
  serviceTypeIds: number[];
  serviceIds: number[];
  createdUserIds: number[];
  paymentKinds: number[];
  partnerIds: number[];
  keyword: string;
  roomCode: string;
  shiftId: number | null;
  unassignedShiftOnly: boolean;
  includeCancelled: boolean;
  orderStatus: number;
}
