// operations-report.model.ts — kiểu dữ liệu FE của module Báo cáo vận hành #47 (MOD-15 · F-15-05, 06, 07, 09, 10, 12 — A-128). Chép ĐÚNG tên / kiểu của DTO / Query / Command BE
// (`BE/Modules/App.Modules.PMS/Application/DTO/OperationsReport*DTO.cs`, `Command/OperationsReport*.cs`, `Domain/EOperationsReportKind.cs`, `Domain/EOperationsDataState.cs`) ở dạng camelCase.
// Module CHỈ ĐỌC (R-15-05-2): không lệnh ghi; HotelId KHÔNG do client gửi (A-83, decisions #4). Ngày máy chủ trả chuỗi ISO; FE gửi `yyyy-MM-dd`.

/** Tham chiếu tối thiểu tới người dùng lõi (MinApplicationUserDTO của BE — Id + tên hiển thị). */
export interface OperationsReportUserDTO { id?: number; userName?: string; displayName?: string; fullName?: string; }

/** Bốn hành động của controller OperationsReport (= `[AuthorizePermission]` của BE = script sso-112; decisions #3). */
export const OPERATIONS_REPORT_ROLE_ACTIONS = ['Index', 'Detail', 'Export', 'Print'] as const;

/** `EOperationsReportKind` của BE (trường `Report` của lệnh Xuất / In). */
export const OPERATIONS_REPORT_KIND = {
  GuestLedger: 0,
  CityLedger: 1,
  Deposit: 2,
  ArrivalDeparture: 3,
  DailyFlash: 4,
  Stock: 5,
  InternalControl: 6,
} as const;
export type OperationsReportKind = (typeof OPERATIONS_REPORT_KIND)[keyof typeof OPERATIONS_REPORT_KIND];

/** Sáu trang báo cáo vận hành, Dashboard là màn gốc (screens.yaml: OperationsLedger · OperationsArrivalDeparture · OperationsDailyFlash · OperationsStock · OperationsDashboard · OperationsInternalControl). */
export const OPERATIONS_REPORT_PAGE = {
  Ledger: 'ledger',
  Arrival: 'arrival',
  Flash: 'flash',
  Stock: 'stock',
  Dashboard: 'dashboard',
  Control: 'control',
} as const;
export type OperationsReportPage = (typeof OPERATIONS_REPORT_PAGE)[keyof typeof OPERATIONS_REPORT_PAGE];

/** `EOperationsDataState` của BE (R-15-07-7, R-15-10-14; decisions #12). */
export const OPERATIONS_DATA_STATE = { Closed: 0, Provisional: 1, NoSnapshot: 2 } as const;

/** `EStockLevel` của BE (cảnh báo tồn — R-15-09-17). */
export const STOCK_LEVEL = { Disabled: 0, Negative: 1, BelowMinimum: 2, AboveMaximum: 3, Normal: 4 } as const;

/** `EStockMovementType` của BE (R-15-09-22). */
export const STOCK_MOVEMENT_TYPE = { Import: 0, Export: 1, Adjustment: 2 } as const;

/** `EReservationRoomStatus` của BE (ô Trạng thái của Khách đến và đi — R-15-06-10, 11). */
export const RESERVATION_ROOM_STATUS = { NoShow: 0, Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 } as const;

/** Miền ô Trạng thái theo thẻ (BE `_arrivalStatuses` / `_departureStatuses`) và mặc định (BE `_arrivalDefault`; thẻ Khách đi = cả miền). */
export const ARRIVAL_STATUSES: readonly number[] = [0, 1, 2, 3, 4];
export const ARRIVAL_DEFAULT_STATUSES: readonly number[] = [1, 3, 4, 0];
export const DEPARTURE_STATUSES: readonly number[] = [3, 4];

/** Cỡ trang 20 · 50 · 100, mặc định 50 (R-15-05-39). */
export const OPERATIONS_REPORT_PAGE_SIZES: readonly number[] = [20, 50, 100];
export const OPERATIONS_REPORT_PAGE_SIZE = 50;
/** Trần ngày của khoảng (OperationsReportRules.MaxDays). */
export const OPERATIONS_REPORT_MAX_DAYS = 366;
/** Từ khoá 2 – 100 ký tự (OperationsReportRules.KeywordMin / KeywordMax). */
export const OPERATIONS_REPORT_KEYWORD_MIN = 2;
export const OPERATIONS_REPORT_KEYWORD_MAX = 100;
/** Ô Kho tối đa 100 mục (OperationsReportRules.MaxWarehouses). */
export const OPERATIONS_REPORT_MAX_WAREHOUSES = 100;
/** Trang ô Đối tác (GetPartners, PageSize ≤ 100). */
export const OPERATIONS_REPORT_OPTION_PAGE = 100;

/** Mục ô lọc (OperationsReportOptionDTO). */
export interface OperationsReportOptionDTO { id: number; code: string; name: string; status: boolean; }

/** Ngữ cảnh khách sạn (GET GetContext). */
export interface OperationsReportContextDTO {
  systemDate?: string | null;
  flashDate?: string | null;
  monthStart?: string | null;
  internalControlFrom?: string | null;
  pageSizes: number[];
  defaultPageSize: number;
  exportLimit: number;
  printLimit: number;
  roomTypes: OperationsReportOptionDTO[];
  warehouses: OperationsReportOptionDTO[];
}

/** Đầu báo cáo (OperationsReportHeaderDTO). */
export interface OperationsReportHeaderDTO {
  hotelName: string;
  address?: string | null;
  companyReportTitle1?: string | null;
  companyReportTitle2?: string | null;
  logo?: string | null;
  reportName: string;
  filterText: string;
  dataAt: string;
  systemDate: string;
  userId: number;
  userObject?: OperationsReportUserDTO | null;
}

/** Trang báo cáo (OperationsReportPageDTO<TRow>). */
export interface OperationsReportPageDTO<T> {
  header: OperationsReportHeaderDTO;
  rows: T[];
  total?: T | null;
  totalRows: number;
  pageIndex: number;
  pageSize: number;
  notes: string[];
}

/** Dòng Guest Ledger (F-15-05, R-15-05-17). */
export interface OperationsReportGuestLedgerRowDTO {
  label?: string | null;
  reservationId: number;
  bookingReference: string;
  folioReservationRoomId?: number | null;
  folioName: string;
  page: number | null;
  guests: string;
  ordererFullName: string;
  partnerName: string;
  checkInTime?: string | null;
  checkOutTime?: string | null;
  debit: number;
  credit: number;
  billCount: number | null;
}

/** Dòng Tiền cọc nhận trước (R-15-05-22…25). */
export interface OperationsReportDepositRowDTO {
  label?: string | null;
  reservationId: number;
  bookingReference: string;
  ordererFullName: string;
  partnerName: string;
  earliestCheckIn?: string | null;
  roomCount: number | null;
  depositBillCount: number | null;
  deposit: number;
  unpaidDebit: number;
  reservationCount: number | null;
}

/** Bill có cọc của M2 (R-15-05-26). */
export interface OperationsReportDepositBillDTO { folioReservationRoomId?: number | null; folioName: string; page: number; deposit: number; }

/** Dòng City Ledger (R-15-05-28…34). */
export interface OperationsReportCityLedgerRowDTO {
  label?: string | null;
  partnerId: number;
  partnerName: string;
  partnerGroupName: string;
  reservationCount: number;
  transactionCount: number;
  debt: number;
  age0To30: number;
  age31To60: number;
  age61To90: number;
  ageOver90: number;
  unallocated: number;
  oldestDate?: string | null;
  latestDate?: string | null;
}

/** Dòng M3 (R-15-05-37). */
export interface OperationsReportCityLedgerDetailRowDTO { reservationId: number; bookingReference: string; transactionCount: number; outstanding: number; oldestDate?: string | null; }

/** Dòng phòng-đơn Khách đến và đi (F-15-06, M4 / M5). */
export interface OperationsReportArrivalRowDTO {
  reservationRoomId: number;
  reservationId: number;
  bookingReference: string;
  ordererFullName: string;
  partnerName: string;
  roomCode: string;
  roomTypeName: string;
  checkInTime: string;
  checkOutTime: string;
  nights?: number | null;
  rentalType: number;
  status: number;
  statusLabel: string;
  guests: string;
  guestCount: number;
  expectedGuests?: number | null;
  housekeeping?: string | null;
  folioBalance?: number | null;
  nonZeroBills?: number | null;
  highlight: boolean;
}

/** Dòng đơn khi Gom theo đơn (R-15-06-23). */
export interface OperationsReportArrivalGroupRowDTO {
  reservationId: number;
  bookingReference: string;
  ordererFullName: string;
  partnerName: string;
  roomCount: number;
  guestCount: number;
  date: string;
  statusSummary: string;
  folioBalance?: number | null;
}

/** Khối tổng hợp đầu bảng (R-15-06-22 — KHÔNG theo ô Trạng thái). */
export interface OperationsReportArrivalSummaryDTO { expected: number; done: number; pending: number; noShow: number; }

/** Trang Khách đến và đi (OperationsReportArrivalPageDTO). */
export interface OperationsReportArrivalPageDTO {
  header: OperationsReportHeaderDTO;
  summary: OperationsReportArrivalSummaryDTO;
  rows: OperationsReportArrivalRowDTO[];
  groups: OperationsReportArrivalGroupRowDTO[];
  totalRows: number;
  pageIndex: number;
  pageSize: number;
  showHousekeeping: boolean;
}

/** Top 5 dịch vụ (R-15-07-19). */
export interface OperationsReportTopServiceDTO { serviceId: number; code: string; name: string; total: number; }

/** Báo cáo nhanh cuối ngày (F-15-07). */
export interface OperationsReportDailyFlashDTO {
  header: OperationsReportHeaderDTO;
  date: string;
  dataState: number;
  stateNote?: string | null;
  available: number;
  sold: number;
  occupancyPercent?: number | null;
  roomRevenue?: number | null;
  /** Tiền phòng loại phòng Không lưu trú (A-238) — đứng ngoài Doanh thu phòng, ADR, RevPAR. */
  nonLodgingRevenue: number;
  adr?: number | null;
  revpar?: number | null;
  roomDayNotConfigured: boolean;
  totalRevenue: number;
  roomPart: number;
  hourPart: number;
  otherPart: number;
  netAmount: number;
  serviceCharge: number;
  tax: number;
  mismatch: number;
  arrivals: number;
  departures: number;
  arrivalGuests: number;
  departureGuests: number;
  topServices: OperationsReportTopServiceDTO[];
  warnings: string[];
}

/** Dòng tồn kho (F-15-09). */
export interface OperationsReportStockRowDTO {
  productId: number;
  productCode: string;
  productName: string;
  warehouseId?: number | null;
  warehouseName?: string | null;
  unitName: string;
  opening: number;
  import: number;
  export: number;
  adjustment: number;
  closing: number;
  minimumInventory?: number | null;
  maximumInventory?: number | null;
  level: number;
  levelLabel?: string | null;
  hasMovement: boolean;
}

/** Dòng biến động kho M8 (R-15-09-21…23). */
export interface OperationsReportStockMovementRowDTO {
  id: number;
  date: string;
  type: number;
  typeLabel: string;
  warehouseName: string;
  quantity: number;
  note?: string | null;
  transactionId?: number | null;
  createdUser: number;
  createdUserObject?: OperationsReportUserDTO | null;
  createdDate: string;
}

/** Dòng phòng trống đêm mai theo loại phòng (R-15-10-12). */
export interface OperationsReportTomorrowRowDTO { roomTypeId: number; roomTypeName: string; totalRooms: number; heldRooms: number; freeRooms: number; overbooked: number; }

/** Tổng doanh thu (Tiền DV) của Ngày xem và lũy kế từ ngày 1 của tháng — chỉ khi vai trò có quyền Doanh thu (R-15-10-25, 29). */
export interface OperationsReportDashboardRevenueDTO { day: number; monthToDate: number; }

/** Số của ngày liền trước — chỉ để so sánh (R-15-10-24). Trường null bị lõi bỏ khỏi phản hồi; tiền không quyền ⇒ không gửi. */
export interface OperationsReportDashboardPreviousDTO {
  date: string;
  dataState: number;
  occupancyPercent?: number | null;
  adr?: number | null;
  revpar?: number | null;
  revenue?: number | null;
}

/** MỘT ngày của biểu đồ 7 ngày (cũ → mới, R-15-10-26). */
export interface OperationsReportDashboardTrendDayDTO { date: string; occupancyPercent?: number | null; revenue?: number | null; dataState: number; }

/** MỘT đêm của «Phòng đã đặt 14 đêm tới» (từ D+1, R-15-10-27). `freeRooms` / `overbooked` máy chủ cộng theo TỪNG LOẠI phòng (không bù loại khác) ⇒ có thể cùng khác 0. */
export interface OperationsReportDashboardForwardNightDTO { date: string; totalRooms: number; heldRooms: number; freeRooms: number; overbooked: number; }

/** Dashboard (F-15-10). Trường null bị đường mã hoá của lõi BỎ ⇒ coi thiếu = null (`normalizeDashboard`). */
export interface OperationsReportDashboardDTO {
  dataAt: string;
  systemDate: string;
  date: string;
  dataState: number;
  stateNote?: string | null;
  available: number;
  sold: number;
  occupancyPercent?: number | null;
  /** Ngày đầu của kỳ lũy kế Công suất / ADR / RevPAR (R-15-10-48): ngày 1, hoặc ngày khách sạn bắt đầu hoạt động khi muộn hơn. Vắng (bản lưu cũ) ⇒ ngày 1. */
  monthFrom?: string | null;
  monthOccupancyPercent?: number | null;
  adr?: number | null;
  monthAdr?: number | null;
  revpar?: number | null;
  monthRevpar?: number | null;
  roomRevenueMissing: boolean;
  monthUntilPrevious: boolean;
  roomDayNotConfigured: boolean;
  tomorrow: string;
  tomorrowFree: number;
  tomorrowRows: OperationsReportTomorrowRowDTO[];
  overdueTotal: number;
  overdueVietnam: number;
  overdueForeign: number;
  overdueNoGuest: number;
  /** Máy chủ quyết theo quyền Doanh thu (R-15-10-29): false ⇒ không có số tiền nào trong phản hồi. */
  revenueAllowed: boolean;
  excludedRooms?: number | null;
  revenue?: OperationsReportDashboardRevenueDTO | null;
  previous: OperationsReportDashboardPreviousDTO;
  trend: OperationsReportDashboardTrendDayDTO[];
  forward: OperationsReportDashboardForwardNightDTO[];
  topServices?: OperationsReportTopServiceDTO[] | null;
}

/** Dòng Đền bù và điều chỉnh (F-15-12). */
export interface OperationsReportInternalControlRowDTO {
  label?: string | null;
  userId?: number | null;
  userObject?: OperationsReportUserDTO | null;
  month?: string | null;
  compensationCount: number;
  compensationTotal: number;
  compensationNet: number;
  adjustmentCount: number;
  adjustmentTotal: number;
  adjustmentNet: number;
  deduction: number;
  roomRevenue: number;
  percent?: number | null;
}

/** Dòng Điều chỉnh kiểm kê (R-15-12-23…27). */
export interface OperationsReportInternalStockRowDTO {
  label?: string | null;
  createdUser: number;
  createdUserObject?: OperationsReportUserDTO | null;
  resolvedUser?: number | null;
  resolvedUserName: string;
  weekStart?: string | null;
  decreaseCount: number;
  decreaseValue: number;
  increaseCount: number;
  increaseValue: number;
}

/** Kiểm soát nội bộ (hai phần phân trang RIÊNG — R-15-12-30). */
export interface OperationsReportInternalControlDTO {
  header: OperationsReportHeaderDTO;
  rows: OperationsReportInternalControlRowDTO[];
  total: OperationsReportInternalControlRowDTO;
  totalRows: number;
  pageIndex: number;
  pageSize: number;
  stockRows: OperationsReportInternalStockRowDTO[];
  stockTotal: OperationsReportInternalStockRowDTO;
  stockTotalRows: number;
  stockPageIndex: number;
  stockPageSize: number;
  notes: string[];
}

/** Bản in (POST Print — một trong các khối, theo `Report`). */
export interface OperationsReportPrintDTO {
  header: OperationsReportHeaderDTO;
  guestLedger?: OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO> | null;
  deposits?: OperationsReportPageDTO<OperationsReportDepositRowDTO> | null;
  cityLedger?: OperationsReportPageDTO<OperationsReportCityLedgerRowDTO> | null;
  arrivalDeparture?: OperationsReportArrivalPageDTO | null;
  dailyFlash?: OperationsReportDailyFlashDTO | null;
  stock?: OperationsReportPageDTO<OperationsReportStockRowDTO> | null;
}

/** Lệnh Xuất / In (OperationsReportOutputCommand — LUÔN gửi đủ 15 trường, lessons #13). */
export interface OperationsReportOutputCommand {
  report: OperationsReportKind;
  keyword: string | null;
  balanceKind: number;
  asOfDate: string | null;
  partnerId: number | null;
  date: string | null;
  tab: number;
  statuses: number[];
  roomTypeIds: number[];
  groupByReservation: boolean;
  fromDate: string | null;
  toDate: string | null;
  warehouseIds: number[];
  onlyWarning: boolean;
  viewMode: number;
}

/** Bộ lọc FE của MỘT báo cáo (ngày `yyyy-MM-dd`; danh sách trống = mọi giá trị / mặc định của máy chủ). */
export interface OperationsReportFilter {
  keyword: string;
  balanceKind: number;
  asOfDate: string | null;
  partnerId: number | null;
  date: string | null;
  tab: number;
  statuses: number[];
  roomTypeIds: number[];
  groupByReservation: boolean;
  fromDate: string | null;
  toDate: string | null;
  warehouseIds: number[];
  onlyWarning: boolean;
  viewMode: number;
}
