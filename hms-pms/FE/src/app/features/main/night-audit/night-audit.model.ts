// night-audit.model.ts — DTO / lệnh của MOD-11 (api.yaml dtoVariants + commandVariants; chép đúng tên / kiểu của BE `Application/DTO/NightAudit*.cs`, `Application/Command/*`).
// Đợt 1: hộp «Ngày hệ thống» (F-11-01 M1, chỉ đọc). Đợt 2 (A-114): màn Đóng ngày (F-11-02), Mở lại ngày (F-11-03), Nhật ký đóng ngày (F-11-04).
// THEO KHÁCH SẠN (H1): không gửi HotelId — máy chủ suy khách sạn từ vai trò đang dùng. Ngày thuần dạng `yyyy-MM-ddT00:00:00`.

/** Dữ liệu hộp «Ngày hệ thống» (GET /api/main/NightAudit/CurrentDate). */
export interface NightAuditCurrentDateDTO {
  /** Khách sạn của vai trò đang dùng. */
  hotelId: number;
  /** Mã khách sạn. */
  hotelCode: string;
  /** Tên khách sạn. */
  hotelName: string;
  /** false = khách sạn chưa có dòng ngày hệ thống (R-11-01-17). */
  hasBusinessDate: boolean;
  /** Ngày hệ thống (ngày thuần, `yyyy-MM-ddT00:00:00`); null khi chưa có. */
  businessDate: string | null;
  /** Ngày đồng hồ theo UTC+7 (máy chủ tính). */
  clockDate: string;
  /** Ngày đồng hồ trừ ngày hệ thống (ngày): dương = trễ, âm = vượt; null khi chưa có. */
  lagDays: number | null;
}

/** Mức của một vướng (NightAuditIssueDTO.Level): Chặn · Cảnh báo cao · Cảnh báo cần lý do · Cảnh báo. */
export type NightAuditIssueLevel = 'BLOCK' | 'HIGH' | 'REASON' | 'WARN';

/** Trạng thái một dòng Kết quả kiểm (NightAuditCheckRowDTO.Status). */
export type NightAuditCheckStatus = 'PASS' | NightAuditIssueLevel | 'ERROR' | 'TIMEOUT';

/** Một dòng bảng Kết quả kiểm (R-11-02-9): MỖI cặp (mã kiểm, module) một dòng, kể cả kiểm đạt. */
export interface NightAuditCheckRowDTO {
  checkCode: string;
  module: string;
  status: NightAuditCheckStatus | string;
  issueCount: number;
  durationMs: number;
}

/** Một dòng bảng Vướng (R-11-02-27). */
export interface NightAuditIssueDTO {
  checkCode: string;
  module: string;
  issueCode: string;
  level: NightAuditIssueLevel | string;
  /** Thông điệp của module đăng ký — hiện nguyên văn. */
  message: string;
  groupKey: string | null;
  actorUser: number | null;
  /** Tên người thực hiện; trống ⇒ «Không xác định». */
  actorName: string | null;
  actedAt: string | null;
  /** Lối mở chỗ sửa do module đăng ký đặt (dạng `/main/<route>?…`); trống khi không có. */
  fixLink: string | null;
  /** Không có lối sửa trong ứng dụng ⇒ «Cần hỗ trợ kỹ thuật» (R-11-02-16). */
  needsSupport: boolean;
  /** Tổng số vướng thật của kiểm. */
  checkTotal: number;
  /** Số dòng chi tiết đã trả của kiểm (≤ 200). */
  checkDetailCount: number;
}

/** Màn Đóng ngày + hộp xác nhận (GET PreviewClose; F-11-02 M1 / M2). */
export interface NightAuditClosePreviewDTO {
  previewRunId: string;
  hotelId: number;
  hotelCode: string;
  hotelName: string;
  hasBusinessDate: boolean;
  businessDate: string | null;
  clockDate: string;
  nextDate: string | null;
  /** CF-30 (giờ) — 0 ⇒ hộp xác nhận nhắc «Khách sạn này không cho mở lại ngày» (UI-11-02-7). */
  reopenDayWithinHours: number | null;
  checkCount: number;
  blockCount: number;
  highWarningCount: number;
  reasonWarningCount: number;
  warningCount: number;
  totalIssueCount: number;
  durationMs: number;
  /** Dòng nhật ký mới nhất lúc xem — đưa vào dấu nội dung lệnh Đóng ngày. */
  latestLogId?: number | null;
  canClose: boolean;
  message: string | null;
  /** Mã kiểm có vướng mức Cảnh báo cần lý do — mỗi mã một ô Lý do (R-11-02-28). */
  reasonCheckCodes: string[];
  checks: NightAuditCheckRowDTO[];
  issues: NightAuditIssueDTO[];
  issueTotal: number;
}

/** Hạn mở lại (NightAuditReopenPreviewDTO.DeadlineState). */
export type NightAuditDeadlineState = 'UNLIMITED' | 'NOT_ALLOWED' | 'OPEN' | 'EXPIRED' | 'NONE';

/** Màn Mở lại ngày + hộp cảnh báo trách nhiệm (GET PreviewReopen; F-11-03 M1 / M2). */
export interface NightAuditReopenPreviewDTO {
  previewRunId: string;
  hotelId: number;
  hotelCode: string;
  hotelName: string;
  hasBusinessDate: boolean;
  businessDate: string | null;
  /** Ngày được mở lại (Date của dòng Close mới nhất); null khi dòng mới nhất không phải Close. */
  reopenDate: string | null;
  /** Id dòng nhật ký mới nhất — gửi lại ở lệnh (R-11-03-21). */
  expectedLogId: number | null;
  latestIsClose: boolean;
  closedAt: string | null;
  reopenDayWithinHours: number | null;
  deadline: string | null;
  deadlineState: NightAuditDeadlineState | string;
  totalIssueCount: number;
  /** Số vướng mức Chặn (A-134: chỉ mức này khoá Mở lại ngày; cảnh báo không tính vào «còn [n] vướng»). */
  blockCount: number;
  durationMs: number;
  canReopen: boolean;
  message: string | null;
  checks: NightAuditCheckRowDTO[];
  issues: NightAuditIssueDTO[];
  issueTotal: number;
}

/** Một trang Vướng đọc từ bản lưu tạm (GET CloseIssues / ReopenIssues). `restarted` = bản lưu tạm hết hạn, máy chủ đã chạy lượt xem trước MỚI. */
export interface NightAuditIssuePageDTO {
  previewRunId: string;
  restarted: boolean;
  items: NightAuditIssueDTO[];
  total: number;
}

/** Truy vấn xem trước / trang Vướng (NightAuditIssueQuery). `previewRunId` trống ⇒ lượt mới. */
export interface NightAuditIssueQuery {
  previewRunId?: string | null;
  module?: string | null;
  level?: NightAuditIssueLevel | null;
  pageIndex: number;
  pageSize: number;
}

/** Một lý do theo mã kiểm (NightAuditCheckReasonItem). */
export interface NightAuditCheckReasonItem {
  checkCode: string;
  reason: string;
}

/** Lệnh Đóng ngày (POST CloseDay; CloseDayCommand) — `requestId` gắn lúc gửi theo ý định (lessons #22). */
export interface CloseDayCommand {
  expectedDate: string | null;
  requestId: string;
  note: string | null;
  checkReasons: NightAuditCheckReasonItem[];
}

/** Lệnh Mở lại ngày (POST ReopenDay; ReopenDayCommand) — `note` là lý do bắt buộc. */
export interface ReopenDayCommand {
  expectedDate: string | null;
  expectedLogId: number | null;
  requestId: string;
  note: string | null;
}

/** Kết quả lệnh Đóng ngày / Mở lại ngày (NightAuditCommandResultDTO). */
export interface NightAuditCommandResultDTO {
  resultCode: string;
  isDuplicate: boolean;
  logId: number | null;
  actionDate: string | null;
  businessDate: string | null;
  missingReasonCodes: string[];
  blockCount: number;
  preview: NightAuditClosePreviewDTO | null;
  reopenPreview: NightAuditReopenPreviewDTO | null;
  /** Lượt xem trước Sửa ngày KHÔNG khoá khi SetDate bị chặn (đợt 3). */
  setDatePreview?: NightAuditSetDatePreviewDTO | null;
}

/** Loại dòng nhật ký (ENightAuditAction): 0 Đóng ngày · 1 Mở lại ngày · 2 Sửa ngày hệ thống. */
export const NIGHT_AUDIT_ACTION = { Close: 0, Reopen: 1, SetDate: 2 } as const;

/** Một dòng nhật ký đóng ngày (GET SearchPaged; F-11-04 M1). */
export interface NightAuditLogDTO {
  id: number;
  date: string;
  action: number;
  userId: number;
  userName: string;
  createdDate: string;
  note: string | null;
  previousDate: string | null;
  hasCheckData: boolean;
  checkCount: number | null;
  warningCount: number | null;
  highWarningCount: number | null;
  checkDurationMs: number | null;
  sealTransactionCount: number | null;
  sealRevenue: number | null;
  sealPayment: number | null;
  sealCash: number | null;
}

/** Số vướng của một người trong một phần tóm tắt kiểm. */
export interface NightAuditUserCountDTO {
  key: string;
  userId: number | null;
  userName: string | null;
  count: number;
}

/** Một phần của CheckSummary đã tách (R-11-04-15); `parsed` false ⇒ hiện nguyên văn `raw`. */
export interface NightAuditSummaryLineDTO {
  checkCode: string | null;
  level: string | null;
  issueCount: number;
  byUser: NightAuditUserCountDTO[];
  reason: string | null;
  raw: string;
  parsed: boolean;
}

/** Hộp xem một dòng nhật ký (GET GetById/{id}; F-11-04 M2). */
export interface NightAuditLogDetailDTO extends NightAuditLogDTO {
  summaryLines: NightAuditSummaryLineDTO[];
}

/** Số đếm chip Loại (GET CountByAction). */
export interface NightAuditActionCountDTO {
  all: number;
  close: number;
  reopen: number;
  setDate: number;
}

// ── ĐỢT 3 (A-135): F-11-05 Sửa ngày hệ thống · F-11-06 Rà soát dữ liệu ──

/** Màn Sửa ngày hệ thống (GET PreviewSetDate; NightAuditSetDatePreviewDTO): D · C · L · C + 1, ExpectedLogId, điều kiện của N, GATE-06 với FromDate = min(N, D). */
export interface NightAuditSetDatePreviewDTO {
  previewRunId: string;
  hotelId: number;
  hotelCode: string;
  hotelName: string;
  hasBusinessDate: boolean;
  businessDate: string | null;
  clockDate: string;
  /** Ngày lớn nhất chọn được (C + 1, R-11-05-6). */
  maxDate: string;
  /** Ngày đóng gần nhất L (R-11-05-7); null khi chưa có dòng Close. */
  lastClosedDate: string | null;
  /** Id dòng nhật ký mới nhất (null khi chưa có — vẫn hợp lệ, R-11-05-19). */
  expectedLogId: number | null;
  newDate: string | null;
  fromDate: string | null;
  /** NEW_DATE_SAME · NEW_DATE_TOO_LATE · NEW_DATE_BEFORE_CLOSE hoặc null. */
  dateErrorCode: string | null;
  dateErrorMessage: string | null;
  checkCount: number;
  totalIssueCount: number;
  /** Số vướng mức Chặn. */
  blockCount: number;
  durationMs: number;
  canSetDate: boolean;
  message: string | null;
  checks: NightAuditCheckRowDTO[];
  issues: NightAuditIssueDTO[];
  issueTotal: number;
}

/** Truy vấn xem trước / trang Vướng Sửa ngày (NightAuditSetDateQuery) — newDate dạng yyyy-MM-dd. */
export interface NightAuditSetDateQuery extends NightAuditIssueQuery {
  newDate?: string | null;
}

/** Lệnh Sửa ngày hệ thống (POST SetDate; SetDateCommand) — note là lý do bắt buộc 1–500 ký tự. */
export interface SetDateCommand {
  newDate: string | null;
  expectedDate: string | null;
  expectedLogId: number | null;
  requestId: string;
  note: string | null;
}

/** Một mã kiểm chọn được ở bộ lọc Rà soát. */
export interface NightAuditScanCheckOptionDTO {
  checkCode: string;
  module: string;
  /** DAILY · CURRENT. */
  kind: string;
  /** false ⇒ lượt chạy hiện dòng UNSUPPORTED (không giả đạt). */
  supported: boolean;
}

/** Đầu màn Rà soát dữ liệu (GET ScanInfo). */
export interface NightAuditScanInfoDTO {
  hotelId: number;
  hotelCode: string;
  hotelName: string;
  hasBusinessDate: boolean;
  businessDate: string | null;
  maxDays: number;
  defaultFromDate: string | null;
  defaultToDate: string | null;
  modules: string[];
  checks: NightAuditScanCheckOptionDTO[];
  latestScanRunId: string | null;
  message: string | null;
}

/** Một ngày của lượt rà soát (done false ⇒ «Chưa rà soát xong»). */
export interface NightAuditScanDayDTO {
  date: string;
  done: boolean;
  issueCount: number;
  durationMs: number;
}

/** Trạng thái dòng kết quả rà soát: như cổng + UNSUPPORTED. */
export type NightAuditScanRowStatus = NightAuditCheckStatus | 'UNSUPPORTED' | 'NOT_SCANNED';

/** Một dòng kết quả kiểm của lượt rà soát. */
export interface NightAuditScanRowDTO {
  date: string | null;
  checkCode: string;
  module: string;
  kind: string;
  status: NightAuditScanRowStatus | string;
  issueCount: number;
  detailCount: number;
  durationMs: number;
  note: string | null;
}

/** Tổng số vướng theo mã kiểm / người. */
export interface NightAuditScanCountDTO {
  key: string;
  checkCode: string | null;
  module: string | null;
  userId: number | null;
  userName: string | null;
  count: number;
}

/** Một dòng vướng của lượt rà soát. */
export interface NightAuditScanIssueDTO extends NightAuditIssueDTO {
  date: string | null;
}

/** Kết quả tổng của lượt (POST Scan / ScanDay, GET ScanResult). */
export interface NightAuditScanResultDTO {
  /** Mã từ chối (SCAN_RUN_EXPIRED · PAGE_INVALID · SCAN_TOO_LARGE · SCAN_DAY_DONE …); null khi thành công. */
  resultCode?: string | null;
  scanRunId: string;
  /** DONE · INTERRUPTED. */
  status: string;
  fromDate: string;
  toDate: string;
  module: string | null;
  checkCode: string | null;
  startedAt: string;
  finishedAt: string;
  durationMs: number;
  dayCount: number;
  doneDayCount: number;
  totalIssueCount: number;
  message: string | null;
  days: NightAuditScanDayDTO[];
  rows: NightAuditScanRowDTO[];
  byCheck: NightAuditScanCountDTO[];
  byUser: NightAuditScanCountDTO[];
  issues: NightAuditScanIssueDTO[];
  issueTotal: number;
}

/** Một trang dòng vướng (GET ScanIssues). */
export interface NightAuditScanIssuePageDTO {
  /** Mã từ chối; null khi thành công. */
  resultCode?: string | null;
  scanRunId: string;
  items: NightAuditScanIssueDTO[];
  total: number;
}

/** Lệnh Chạy rà soát (POST Scan). Ngày yyyy-MM-dd. */
export interface NightAuditScanCommand {
  fromDate: string | null;
  toDate: string | null;
  module: string | null;
  checkCode: string | null;
}

/** Truy vấn đọc / xuất kết quả lượt (GET ScanResult · ScanIssues, POST ScanExport). */
export interface NightAuditScanQuery {
  scanRunId: string;
  module?: string | null;
  checkCode?: string | null;
  date?: string | null;
  level?: string | null;
  pageIndex?: number;
  pageSize?: number;
}

/** Dữ liệu trang «Ngày hệ thống» truyền cho một hộp chức năng phụ (Nhật ký · Mở lại ngày · Sửa ngày hệ thống · Rà soát dữ liệu). */
export interface NightAuditPopupData {
  dto: null;
  modulePrefix: string;
  moduleName: string;
  roleKey: any;
  /** Ngày trang đang hiện: hộp vẽ ngay tên khách sạn + ngày ở đầu hộp trong lúc chờ lượt đọc của chính nó. */
  day?: NightAuditCurrentDateDTO | null;
}
