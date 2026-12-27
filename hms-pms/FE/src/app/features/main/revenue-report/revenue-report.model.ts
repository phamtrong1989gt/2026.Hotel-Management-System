// revenue-report.model.ts — kiểu DTO / lệnh của module Báo cáo doanh thu #46 (MOD-15 · F-15-01, 02, 03, 04, 08, 13 — A-124). CHÉP ĐÚNG tên / kiểu của BE
// (`BE/Modules/App.Modules.PMS/Application/DTO/RevenueReport*DTO.cs`, `Application/Command/RevenueReport*Query.cs`, `Domain/ERevenueReportKind.cs`) — JSON camelCase.
// Module CHỈ ĐỌC (R-15-01-2): không lệnh ghi; Xuất / In dùng MỘT lệnh `RevenueReportOutputCommand` có trường `report` (decisions #2). HotelId KHÔNG do client gửi (A-83, decisions #4).

/** Sáu hành động của controller RevenueReport: Index đọc 9 endpoint · Detail 3 chi tiết · Export · Print (script sso-110; decisions #3) · Reconciliation · ReconciliationExport (F-15-11, script sso-132). */
export const REVENUE_REPORT_ROLE_ACTIONS = ['Index', 'Detail', 'Export', 'Print', 'Reconciliation', 'ReconciliationExport'] as const;

/** Trang «Đối chiếu doanh thu và hoá đơn» (F-15-11): giá trị CHỈ của FE — trang này có endpoint Xem / Xuất riêng, không đi qua lệnh Xuất / In chung nên BE không có kind này. */
export const REVENUE_REPORT_RECONCILIATION = -1;

/** `ERevenueReportKind` của BE (trường `Report` của lệnh Xuất / In). */
export const REVENUE_REPORT_KIND = {
  Occupancy: 0,
  Adr: 1,
  Revpar: 2,
  ServiceRevenue: 3,
  NightAudit: 4,
  RevenueBySource: 5,
} as const;

/** Một giá trị của {@link REVENUE_REPORT_KIND}. */
export type RevenueReportKind = (typeof REVENUE_REPORT_KIND)[keyof typeof REVENUE_REPORT_KIND];

/** Báo cáo của một trang: sáu báo cáo của BE, hoặc trang đối chiếu. */
export type RevenueReportPageKind = RevenueReportKind | typeof REVENUE_REPORT_RECONCILIATION;

/** Cỡ trang cho phép (`RevenueReportRules.PageSizes`; ngoài tập ⇒ PARAM_INVALID — R-15-01-34). */
export const REVENUE_REPORT_PAGE_SIZES: readonly number[] = [20, 50, 100];

/** Cỡ trang mặc định (`RevenueReportRules.DefaultPageSize`). */
export const REVENUE_REPORT_PAGE_SIZE = 50;

/** Trần khoảng ngày (`RevenueReportRules.MaxDays`; R-15-01-10). */
export const REVENUE_REPORT_MAX_DAYS = 366;

/** Cỡ trang khi nạp ô lọc Đối tác / Ngày kinh doanh (GetPartners ≤ 100). */
export const REVENUE_REPORT_OPTION_PAGE = 100;

/** Số trang tối đa nạp cho ô lọc Đối tác (≤ 1.000 đối tác; quá thì báo ô chưa đủ). */
export const REVENUE_REPORT_PARTNER_MAX_PAGES = 10;

/** Mã giả của mục «Chưa xếp nhóm» trong ô Nhóm nguồn khách (map sang `IncludeUngrouped` — R-15-13-13). */
export const REVENUE_REPORT_UNGROUPED_ID = -1;

/** Giá trị của `EReservationRoomStatus` (cột Trạng thái của M2; BE `Domain/Reservation.cs`). */
export const RESERVATION_ROOM_STATUS = { NoShow: 0, Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 } as const;

/** Tóm tắt tài khoản (`MinApplicationUserDTO` của lõi). */
export interface RevenueReportUserDTO { id?: number; userName?: string; displayName?: string; fullName?: string; }

/** Một mục ô lọc (`RevenueReportOptionDTO`). */
export interface RevenueReportOptionDTO { id: number; code: string; name: string; status: boolean; parentId?: number | null; }

/** Ngữ cảnh màn (`RevenueReportContextDTO` — GET GetContext). */
export interface RevenueReportContextDTO {
  hotelId: number;
  hotelName: string;
  hotelActive: boolean;
  systemDate: string | null;
  occupancyFrom: string | null;
  monthStart: string | null;
  latestClosedDay: string | null;
  roomDayConfigured: boolean;
  pageSizes: number[];
  defaultPageSize: number;
  maxDays: number;
  exportLimit: number;
  printLimit: number;
  roomTypes: RevenueReportOptionDTO[];
  serviceTypes: RevenueReportOptionDTO[];
  partnerGroups: RevenueReportOptionDTO[];
}

/** Một ngày đã đóng (`RevenueReportClosedDayDTO`). */
export interface RevenueReportClosedDayDTO { date: string; reopened: boolean; }

/** Đầu báo cáo / bản in (`RevenueReportHeaderDTO`). */
export interface RevenueReportHeaderDTO {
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
  userId: number;
  userObject?: RevenueReportUserDTO | null;
}

/** Một nhóm lệch Total ≠ ba khoản (`RevenueReportMismatchDTO`; R-15-04-21). */
export interface RevenueReportMismatchDTO { date: string; serviceId: number; serviceName: string; taxRate: number; createdUser: number; createdUserObject?: RevenueReportUserDTO | null; amount: number; }

/** Trang kết quả của một báo cáo theo khoảng (`RevenueReportPageDTO<TRow>`). */
export interface RevenueReportPageDTO<TRow> {
  header: RevenueReportHeaderDTO;
  rows: TRow[];
  total?: TRow | null;
  totalRows: number;
  pageIndex: number;
  pageSize: number;
  hasSystemDay: boolean;
  hasReopenedDay: boolean;
  roomDayNotConfigured: boolean;
  mismatchCount: number;
  mismatches: RevenueReportMismatchDTO[];
}

/** Dòng M1 Công suất (`RevenueReportOccupancyRowDTO`). */
export interface RevenueReportOccupancyRowDTO {
  label: string;
  date?: string | null;
  roomTypeId?: number | null;
  available: number;
  sold: number;
  booked?: number | null;
  unsold: number;
  occupancyPercent?: number | null;
  provisional: boolean;
  reopened: boolean;
}

/** Dòng M2 chi tiết Phòng bán (`RevenueReportOccupancyDetailRowDTO`; KHÔNG số giấy tờ — R-15-01-30). */
export interface RevenueReportOccupancyDetailRowDTO {
  reservationRoomId: number;
  bookingReference: string;
  roomCode?: string | null;
  roomTypeName?: string | null;
  checkInTime: string;
  checkOutTime: string;
  status: number;
  ordererFullName: string;
}

/** Dòng M3 ADR (`RevenueReportAdrRowDTO`). */
export interface RevenueReportAdrRowDTO {
  label: string;
  period?: string | null;
  roomDay: number;
  earlyIn: number;
  lateOut: number;
  roomRevenue?: number | null;
  soldNights: number;
  /** Tiền phòng loại phòng Không lưu trú (A-238) — đứng ngoài Doanh thu phòng, ADR, RevPAR. */
  nonLodgingRevenue: number;
  adr?: number | null;
  hourRevenue: number;
  discount: number;
  provisional: boolean;
  reopened: boolean;
}

/** Dòng M4 RevPAR (`RevenueReportRevparRowDTO`). */
export interface RevenueReportRevparRowDTO {
  label: string;
  period?: string | null;
  roomRevenue?: number | null;
  /** Tiền phòng loại phòng Không lưu trú (A-238) — đứng ngoài Doanh thu phòng, ADR, RevPAR. */
  nonLodgingRevenue: number;
  availableNights: number;
  revpar?: number | null;
  soldNights: number;
  occupancyPercent?: number | null;
  adr?: number | null;
  discount: number;
  provisional: boolean;
  reopened: boolean;
}

/** Dòng M5 doanh thu theo nhóm dịch vụ (`RevenueReportServiceRowDTO`; `level` 0 = loại dịch vụ, 1 = dịch vụ con). */
export interface RevenueReportServiceRowDTO {
  label: string;
  level: number;
  serviceTypeId?: number | null;
  serviceTypeCode?: string | null;
  serviceId?: number | null;
  serviceCode?: string | null;
  date?: string | null;
  quantity?: number | null;
  netAmount: number;
  serviceCharge: number;
  tax: number;
  total: number;
  sharePercent?: number | null;
  mismatch: number;
  transactionCount: number;
}

/** Dòng giao dịch của M6 / bảng giao dịch M7 (`RevenueReportTransactionRowDTO`). */
export interface RevenueReportTransactionRowDTO {
  id: number;
  dateSystem: string;
  createdDate: string;
  bookingReference?: string | null;
  roomCode?: string | null;
  folioReservationRoomId?: number | null;
  page: number;
  serviceName: string;
  serviceTypeName?: string | null;
  quantity: number;
  netAmount: number;
  serviceCharge: number;
  tax: number;
  total: number;
  shiftId?: number | null;
  transactionKind: string;
  note?: string | null;
  createdUser: number;
  createdUserObject?: RevenueReportUserDTO | null;
  createdUserName?: string;
}

/** Dòng thanh toán của M7 khối (c) (`RevenueReportPaymentRowDTO`). */
export interface RevenueReportPaymentRowDTO { label: string; serviceId?: number | null; kind: string; isCash: boolean; netAmount: number; }

/** Dòng theo ca của M7 khối (d) (`RevenueReportShiftRowDTO`; `shiftId` null = «Không gắn ca»). */
export interface RevenueReportShiftRowDTO {
  shiftId?: number | null;
  cashIn: number;
  cashOut: number;
  nonCashIn: number;
  nonCashOut: number;
  noRealCash: number;
  transactionCount: number;
}

/** Dòng kết quả kiểm của M7 khối (g) (`RevenueReportCheckRowDTO`). */
export interface RevenueReportCheckRowDTO { checkCode: string; checkName: string; level: string; levelLabel: string; issueCount: number; byUser: string; reason?: string | null; }

/** Dòng niêm phong của M7 khối (h) (`RevenueReportSealRowDTO`; `matched` null = không đối chiếu được). */
export interface RevenueReportSealRowDTO { label: string; sealed?: number | null; reported: number; matched?: boolean | null; difference?: number | null; }

/** Báo cáo Night Audit một ngày (`RevenueReportNightAuditDTO` — M7). */
export interface RevenueReportNightAuditDTO {
  header: RevenueReportHeaderDTO;
  date: string;
  reopened: boolean;
  userId: number;
  userObject?: RevenueReportUserDTO | null;
  closedAt: string;
  note?: string | null;
  reopenCount: number;
  available: number;
  sold: number;
  occupancyPercent?: number | null;
  arrivals: number;
  departures: number;
  roomRevenue?: number | null;
  /** Tiền phòng loại phòng Không lưu trú (A-238) — đứng ngoài Doanh thu phòng, ADR, RevPAR. */
  nonLodgingRevenue: number;
  adr?: number | null;
  revpar?: number | null;
  roomDayNotConfigured: boolean;
  serviceTypes: RevenueReportServiceRowDTO[];
  serviceTotal: RevenueReportServiceRowDTO;
  mismatchCount: number;
  mismatches: RevenueReportMismatchDTO[];
  payments: RevenueReportPaymentRowDTO[];
  partnerCollection: number;
  shifts: RevenueReportShiftRowDTO[];
  debtChange: number;
  deposit?: number | null;
  checkCount?: number | null;
  warningCount?: number | null;
  highWarningCount: number;
  checkSeconds?: number | null;
  checks: RevenueReportCheckRowDTO[];
  seal: RevenueReportSealRowDTO[];
  transactionCount: number;
}

/** Dòng M9 doanh thu theo nguồn khách (`RevenueReportSourceRowDTO`; `level` 0 = nhóm, 1 = đối tác). */
export interface RevenueReportSourceRowDTO {
  label: string;
  level: number;
  partnerGroupId?: number | null;
  partnerId?: number | null;
  ungrouped: boolean;
  revenue: number;
  nights: number;
  revenuePercent?: number | null;
  nightsPercent?: number | null;
}

/** Bản in (`RevenueReportPrintDTO` — POST Print): đầu báo cáo + MỘT báo cáo khớp `report`. */
export interface RevenueReportPrintDTO {
  header: RevenueReportHeaderDTO;
  occupancy?: RevenueReportPageDTO<RevenueReportOccupancyRowDTO> | null;
  adr?: RevenueReportPageDTO<RevenueReportAdrRowDTO> | null;
  revpar?: RevenueReportPageDTO<RevenueReportRevparRowDTO> | null;
  serviceRevenue?: RevenueReportPageDTO<RevenueReportServiceRowDTO> | null;
  nightAudit?: RevenueReportNightAuditDTO | null;
  revenueBySource?: RevenueReportPageDTO<RevenueReportSourceRowDTO> | null;
}

/** Thân lệnh Xuất / In (`RevenueReportOutputCommand`) — FE LUÔN gửi ĐỦ trường (lessons #13). */
export interface RevenueReportOutputCommand {
  report: RevenueReportKind;
  fromDate: string | null;
  toDate: string | null;
  viewMode: number;
  roomTypeIds: number[];
  serviceTypeIds: number[];
  discountFilter: number;
  groupByDate: boolean;
  partnerGroupIds: number[];
  includeUngrouped: boolean;
  partnerIds: number[];
  date: string | null;
}

/** Một dòng bảng đối chiếu (`RevenueReportReconciliationRowDTO`): nhóm thuế suất hoặc hàng Tổng; phía hoá đơn và Chênh lệch null khi khách sạn chưa có hoá đơn đã phát hành. */
export interface RevenueReportReconciliationRowDTO {
  label: string;
  ledgerBeforeTax: number;
  ledgerTax: number;
  ledgerTotal: number;
  invoiceBeforeTax?: number | null;
  invoiceTax?: number | null;
  invoiceTotal?: number | null;
  diffBeforeTax?: number | null;
  diffTax?: number | null;
  diffTotal?: number | null;
  mismatch: number;
}

/** Một bill của đơn hoàn tất chưa nằm trong hoá đơn (`RevenueReportUnbilledRowDTO`). */
export interface RevenueReportUnbilledRowDTO {
  reservationId: number;
  folioReservationRoomId?: number | null;
  page: number;
  bookingReference: string;
  partnerName?: string | null;
  completedDate: string;
  folioName: string;
  transactionCount: number;
  revenueTotal: number;
}

/** Kết quả một lần Xem đối chiếu (`RevenueReportReconciliationDTO` — GET GetReconciliation). */
export interface RevenueReportReconciliationDTO {
  header: RevenueReportHeaderDTO;
  rows: RevenueReportReconciliationRowDTO[];
  total: RevenueReportReconciliationRowDTO;
  hasInvoices: boolean;
  bills: RevenueReportUnbilledRowDTO[];
  billCount: number;
  billRevenueTotal: number;
  pageIndex: number;
  pageSize: number;
}

/** Trang của bảng bill kèm TOÀN BỘ kết quả đối chiếu của cùng lượt đọc (chỉ của FE — để lớp nền phân trang, bỏ lượt cũ và xử lý lỗi như sáu báo cáo kia). */
export interface RevenueReportReconciliationPage extends RevenueReportPageDTO<RevenueReportUnbilledRowDTO> { source: RevenueReportReconciliationDTO; }

/** Thân lệnh Xuất đối chiếu (`RevenueReportReconciliationExportCommand`). */
export interface RevenueReportReconciliationExportCommand {
  fromDate: string | null;
  toDate: string | null;
}

/** Bộ lọc của màn (ô đang chỉnh, hoặc bản chụp lúc bấm Xem). Ngày dạng `yyyy-MM-dd`. */
export interface RevenueReportFilter {
  fromDate: string | null;
  toDate: string | null;
  viewMode: number;
  roomTypeIds: number[];
  serviceTypeIds: number[];
  discountFilter: number;
  groupByDate: boolean;
  /** Mục ô Nhóm nguồn khách — có thể chứa {@link REVENUE_REPORT_UNGROUPED_ID}. */
  partnerGroupIds: number[];
  partnerIds: number[];
  date: string | null;
}
