// declaration.model.ts — DTO / lệnh / hằng của module Khai báo lưu trú (#37, MOD-07 · F-07-01, 02, 03, 04, 06, 07). Chép đúng tên / kiểu của BE:
// `BE/Modules/App.Modules.PMS/Application/DTO/Declaration*DTO.cs`, `Command/Declaration*Command.cs`, `Domain/EStayDeclaration*.cs`, `DeclarationRules.cs` (api.yaml dtoVariants / commands).
// THEO KHÁCH SẠN (A-83): KHÔNG có HotelId ở lệnh nào — máy chủ suy từ vai trò. Dữ liệu cá nhân (họ tên, số giấy tờ, ngày sinh, ghi chú) KHÔNG vào dấu RequestId / kho trình duyệt (DEV CHỐT 4).

/** Cỡ trang mặc định (DeclarationRules.DefaultPageSize; tối đa 100). */
export const DECLARATION_PAGE_SIZE = 50;

/** Khoảng ngày tối đa của Làm mới / danh sách khách lưu trú (DeclarationRules.MaxRangeDays — R-07-01-37, R-07-07-7). */
export const DECLARATION_MAX_RANGE_DAYS = 31;

/** Số hồ sơ tối đa mỗi lần chọn để xuất / mỗi lô (DeclarationRules.MaxExportBatch — R-07-02-4). */
export const DECLARATION_EXPORT_MAX = 500;

/** Số hồ sơ tối đa của một lần Xác nhận / Báo lỗi / Thử lại / Khai báo lại (DeclarationRules.MaxProcessIds — R-07-03-27). */
export const DECLARATION_PROCESS_MAX = 100;

/** Mã kết quả «lần gửi trước CÙNG RequestId đang chạy» của lệnh Xuất (A-130 mục 1) — giữ mã, không tạo ý định mới. */
export const DECLARATION_IN_PROGRESS = 'IN_PROGRESS';

/** Độ dài tối đa của Ghi chú / Lý do (DeclarationRules.TextMaxLength). */
export const DECLARATION_TEXT_MAX = 500;

/** Số dòng tối đa của Xuất Excel / In danh sách khách lưu trú (DeclarationRules.GuestListMaxRows — R-07-07-31). */
export const DECLARATION_GUEST_LIST_MAX = 5000;

/** Độ dài tối đa ô Số phòng của danh sách khách lưu trú (DeclarationGuestListCommand.RoomCode). */
export const DECLARATION_ROOM_CODE_MAX = 50;

/** Bảy quyền của controller Declaration (DeclarationController — script sso-108, DEV CHỐT 5). Làm mới dùng quyền Index (decisions #8). */
export const DECLARATION_ROLE_ACTIONS = ['Index', 'Detail', 'Export', 'Confirm', 'Redeclare', 'ReportError', 'Retry'] as const;

/** `EStayDeclarationStatus` (SM-07). */
export const DECLARATION_STATUS = { Incomplete: 0, Ready: 1, Exported: 2, Declared: 3, Error: 4 } as const;

/** Loại khách (`GuestKind`: 0 Việt Nam · 1 Nước ngoài · 2 Chưa có khách — DeclarationSearchCommand). */
export const DECLARATION_GUEST_KIND = { Vietnam: 0, Foreign: 1, NoGuest: 2 } as const;

/** `EStayDeclarationExportResult`. */
export const DECLARATION_EXPORT_RESULT = { Creating: 0, Succeeded: 1, PartiallySucceeded: 2, Failed: 3 } as const;

/** Tình trạng hạn (`DeadlineState`: 0 Quá hạn · 1 Còn hạn · 2 Chưa xác định hạn; lệnh tìm thêm 3 Tất cả chưa khai báo — R-07-04-13). */
export const DECLARATION_DEADLINE_STATE = { Overdue: 0, Pending: 1, Undetermined: 2, All: 3 } as const;

/** Mã lỗi hồ sơ của máy chủ (`StayDeclarationErrorCodes`) — màn hiện tên, không hiện mã. */
export const DECLARATION_ERROR_CODES = ['KHONG_DOC_DUOC_GIAY_TO', 'LOI_TAO_FILE', 'CONG_TU_CHOI'] as const;

/** Thẻ của F-07-06 (`DeclarationPersonalDataSearchCommand.View`). */
export const DECLARATION_PERSONAL_VIEW = { Cleared: 0, PendingErasure: 1, RetentionExpired: 2 } as const;

/** Quốc tịch của danh sách khách lưu trú (`NationalityKind`: 0 Tất cả · 1 Trong nước · 2 Nước ngoài). */
export const DECLARATION_NATIONALITY_KIND = { All: 0, Domestic: 1, Foreign: 2 } as const;

/** Trạng thái khai báo của danh sách khách lưu trú (`DeclarationState`, trống = Tất cả). */
export const DECLARATION_GUEST_STATE = { Incomplete: 0, Waiting: 1, Declared: 2, Error: 3, NoRecord: 4 } as const;

/** Bốn lệnh xử lý hồ sơ đã xuất (F-07-03). */
export type DeclarationProcessAction = 'confirm' | 'reportError' | 'retry' | 'redeclare';

/** Một dòng lưới M1 / M4 / M7 / M12 (`DeclarationItemDTO`). */
export interface DeclarationItemDTO {
  id: number;
  reservationId: number;
  reservationRoomId: number;
  customerId: number | null;
  bookingReference: string | null;
  roomId: number | null;
  roomCode: string | null;
  fullName: string | null;
  nationalityId: number | null;
  nationalityCode: string | null;
  nationalityName: string | null;
  guestKind: number | null;
  identificationType: number | null;
  identificationTypeName: string | null;
  identificationCard: string | null;
  noIdDocument: boolean;
  arrivedAt: string | null;
  departedOn: string | null;
  status: number;
  missingCodes: string | null;
  missingLabels: string[];
  deadline: string | null;
  deadlineState: number;
  minutesOverdue: number | null;
  isOverdue: boolean;
  /** Cờ lệnh hàng loạt / dòng do máy chủ tính (cùng luật với khi chạy lệnh). */
  canExport: boolean;
  canConfirm: boolean;
  canReportError: boolean;
  canRetry: boolean;
  canRedeclare: boolean;
  lastExportId: number | null;
  lastExportedAt: string | null;
  note: string | null;
  isCheckinReverted: boolean;
  isObsolete: boolean;
  isPersonalDataCleared: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  declaredAt: string | null;
  contentVersion: number;
  exportedContentVersion: number | null;
  birthdayHint: string | null;
}

/** Lô xuất (`DeclarationExportBatchDTO`). */
export interface DeclarationExportBatchDTO {
  id: number;
  arrivalDateFrom: string | null;
  arrivalDateTo: string | null;
  rowCount: number;
  failedCount: number;
  formatCode: string;
  fileName: string | null;
  fileExpiresAt: string | null;
  fileDeletedAt: string | null;
  result: number;
  errorMessage: string | null;
  createdDate: string;
  createdUser: number;
  /** Tên người xuất; 0 ⇒ «Hệ thống». */
  createdUserName: string | null;
  canDownload: boolean;
}

/** Chi tiết một hồ sơ (`DeclarationDetailDTO` — kế thừa dòng lưới + lô gần nhất). */
export interface DeclarationDetailDTO extends DeclarationItemDTO {
  declaredBy: number | null;
  declaredContentVersion: number | null;
  deadlineBasisAt: string | null;
  checkinRevertedAt: string | null;
  personalDataClearedAt: string | null;
  createdDate: string;
  createdUser: number;
  updatedDate: string | null;
  updatedUser: number | null;
  declaredByName: string | null;
  createdUserName: string | null;
  updatedUserName: string | null;
  lastExport: DeclarationExportBatchDTO | null;
}

/** Một dòng lịch sử trạng thái (`DeclarationHistoryDTO`; Detail chỉ chứa mã). */
export interface DeclarationHistoryDTO {
  id: number;
  fromStatus: number | null;
  toStatus: number;
  trigger: string;
  triggerName: string;
  exportId: number | null;
  detail: string | null;
  createdDate: string;
  createdUser: number;
  createdUserName: string | null;
}

/** Kết quả Làm mới (`DeclarationRefreshResultDTO`). */
export interface DeclarationRefreshResultDTO {
  created: number;
  updated: number;
  obsoleted: number;
  failedRooms: number;
}

/** Kết quả một hồ sơ (`DeclarationRowResultDTO`). */
export interface DeclarationRowResultDTO {
  id: number;
  ok: boolean;
  reasonCode: string | null;
  message: string | null;
  /** Tên khách của hồ sơ bị loại khi xuất (chỉ hiện, không lưu vào dấu yêu cầu / nhật ký). */
  fullName: string | null;
}

/** Mã lý do loại hồ sơ mà máy chủ có thể trả (DeclarationRowResultDTO.ReasonCode) — có chữ đọc được ở `declaration.result.reasons.*`; mã khác ⇒ câu chung. */
export const DECLARATION_EXCLUSION_REASON_CODES = [
  'ERR-STATE', 'CONTENT_CHANGED', 'RETRY_NOT_ALLOWED', 'REDECLARE_NOT_ALLOWED', 'NOT_FOUND', 'MISSING',
  'ERR-BUSY', 'BATCH_FAILED', 'READ_FAILED', 'NOT_ELIGIBLE', 'FAILED',
] as const;

/** Kết quả xuất (`DeclarationExportResultDTO`). */
export interface DeclarationExportResultDTO {
  batches: DeclarationExportBatchDTO[];
  excluded: DeclarationRowResultDTO[];
  isDuplicate: boolean;
  resultCode: string;
}

/** Kết quả từng dòng (`DeclarationProcessResultDTO`). */
export interface DeclarationProcessResultDTO {
  rows: DeclarationRowResultDTO[];
  processedCount: number;
  isDuplicate: boolean;
  resultCode: string;
}

/** Thẻ đếm toàn khách sạn (`DeclarationOverdueCountsDTO`). */
export interface DeclarationOverdueCountsDTO {
  overdueVietnam: number;
  overdueForeign: number;
  overdueNoGuest: number;
  undetermined: number;
  roomsWithoutRecord: number;
  earliestMissingCheckIn: string | null;
}

/** Giá trị mặc định của bộ lọc (`DeclarationFilterDefaultsDTO`). */
export interface DeclarationFilterDefaultsDTO {
  systemDate: string | null;
  noIdAgeThreshold: number;
  exportFileRetentionHours: number;
  hotelName: string | null;
  hotelAddress: string | null;
  hotelTaxCode: string | null;
}

/** Một dòng của ba thẻ dữ liệu cá nhân (`DeclarationPersonalDataItemDTO` — KHÔNG họ tên / số giấy tờ). */
export interface DeclarationPersonalDataItemDTO {
  id: number;
  customerId: number | null;
  reservationRoomId: number;
  bookingReference: string | null;
  status: number;
  arrivedAt: string | null;
  personalDataClearedAt: string | null;
  erasureRequestedAt: string | null;
  retentionDueDate: string | null;
  yearsStored: number | null;
}

/** Một dòng danh sách khách lưu trú (`DeclarationGuestListRowDTO`). */
export interface DeclarationGuestListRowDTO {
  sequence: number;
  roomCode: string | null;
  customerId: number;
  fullName: string;
  sex: string | null;
  birthday: string | null;
  address: string | null;
  nationalityName: string | null;
  identificationText: string | null;
  arrivalDate: string | null;
  departureDate: string | null;
  departureIsPlanned: boolean;
  declarationStatusText: string;
}

/** Dữ liệu bản in (`DeclarationGuestListPrintDTO`). */
export interface DeclarationGuestListPrintDTO {
  hotelName: string | null;
  hotelAddress: string | null;
  hotelTaxCode: string | null;
  fromDate: string;
  toDate: string;
  printedAt: string;
  preparedBy?: string | null;
  rows: DeclarationGuestListRowDTO[];
}

/** Lệnh Làm mới (`DeclarationRefreshCommand`). */
export interface DeclarationRefreshCommand {
  arrivalDateFrom: string | null;
  arrivalDateTo: string | null;
}

/** Lệnh Xuất (`DeclarationExportCommand` — đủ mười trường, lessons #13). */
export interface DeclarationExportCommand {
  ids: number[];
  selectAllByFilter: boolean;
  arrivalDateFrom: string | null;
  arrivalDateTo: string | null;
  guestKind: number | null;
  keyword: string | null;
  onlyCheckinReverted: boolean | null;
  overdueOnly: boolean | null;
  exportId: number | null;
  requestId: string;
}

/** Lệnh xử lý (`DeclarationProcessCommand` — đủ bốn trường). */
export interface DeclarationProcessCommand {
  ids: number[];
  text: string | null;
  notIdNumberConfirmed: boolean;
  requestId: string;
}

/** Lệnh danh sách khách lưu trú (`DeclarationGuestListCommand`). */
export interface DeclarationGuestListCommand {
  fromDate: string;
  toDate: string;
  nationalityKind: number;
  declarationState: number | null;
  roomCode: string | null;
  logView: boolean;
  pageIndex: number;
  pageSize: number;
}

/** Bộ lọc của lưới ở LƯỢT TẢI gần nhất — «Xuất tất cả theo bộ lọc» gửi đúng bộ này (lessons #14 / #19: không lấy ô lọc chưa bấm tìm). */
export interface DeclarationExportFilter {
  arrivalDateFrom: string | null;
  arrivalDateTo: string | null;
  guestKind: number | null;
  keyword: string | null;
  onlyCheckinReverted: boolean | null;
  overdueOnly: boolean | null;
  exportId: number | null;
}

/** Dữ liệu mở hộp xác nhận xuất (M5). */
export interface DeclarationExportDialogData {
  ids: number[];
  selectAllByFilter: boolean;
  count: number;
  filter: DeclarationExportFilter;
  retentionHours: number | null;
}

/** Dữ liệu mở hộp xử lý (M8 / M9 / M10). */
export interface DeclarationProcessDialogData {
  action: Exclude<DeclarationProcessAction, 'retry'>;
  ids: number[];
}

/**
 * Dữ liệu mở hộp «Kết quả xuất» (M6): kết quả của máy chủ + họ tên / mã đặt phòng LẤY TỪ LƯỚI (chỉ trong bộ nhớ — DEV CHỐT 4) để dòng «Hồ sơ bị loại» đọc được
 * (dev 2026-12-24: không hiện Id hồ sơ / mã lý do thô). Xuất theo dòng chọn ⇒ có đủ họ tên; xuất tất cả theo bộ lọc ⇒ chỉ có các dòng đang hiện ở trang.
 */
export interface DeclarationExportResultData extends DeclarationExportResultDTO {
  names?: Record<number, string>;
  bookingReferences?: Record<number, string>;
}

/** Dữ liệu mở hộp kết quả từng dòng (M11): tên lấy từ lưới đang hiện, chỉ trong bộ nhớ. */
export interface DeclarationProcessResultData {
  action: DeclarationProcessAction;
  result: DeclarationProcessResultDTO;
  names: Record<number, string>;
}
