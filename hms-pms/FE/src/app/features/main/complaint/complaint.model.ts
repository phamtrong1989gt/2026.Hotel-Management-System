// complaint.model.ts — kiểu dữ liệu FE của module Khiếu nại (#41, MOD-13 · F-13-01…04): DTO / lệnh khớp ĐÚNG tên trường của BE (`Application/DTO/Complaint*DTO.cs`, `Application/Command/*Complaint*Command.cs`,
// camelCase), hằng enum (`Domain/EComplaint*.cs`), trần độ dài (ComplaintRules) và danh sách quyền (api.yaml, decisions #12–#15). Không Excel / xoá / hàng loạt (DEV CHỐT 5).

/** Trạng thái khiếu nại (`EComplaintStatus`): giá trị số do BE trả — Open 0 · Resolved 1 · InProgress 2. */
export const COMPLAINT_STATUS = { Open: 0, Resolved: 1, InProgress: 2 } as const;

/** Thứ tự chip Trạng thái (screens.yaml `statusChips.order`): Mới ghi nhận · Đang xử lý · Đã xử lý xong. */
export const COMPLAINT_STATUS_ORDER: readonly number[] = [COMPLAINT_STATUS.Open, COMPLAINT_STATUS.InProgress, COMPLAINT_STATUS.Resolved];

/** Nhóm «Chưa xử lý xong» = Open + InProgress (R-13-04-4; decisions #17 — FE chọn sẵn hai chip). */
export const COMPLAINT_UNRESOLVED: readonly number[] = [COMPLAINT_STATUS.Open, COMPLAINT_STATUS.InProgress];

/** Khoá dịch của trạng thái khiếu nại (`complaint.statusName.<khoá>`). */
export const COMPLAINT_STATUS_KEYS: Record<number, string> = { 0: 'open', 1: 'resolved', 2: 'inProgress' };

/** Mức độ (`EComplaintSeverity`): Thấp 0 · Trung bình 1 · Cao 2. */
export const COMPLAINT_SEVERITY = { Low: 0, Medium: 1, High: 2 } as const;

/** Khoá dịch của mức độ (`complaint.severityName.<khoá>`). */
export const COMPLAINT_SEVERITY_KEYS: Record<number, string> = { 0: 'low', 1: 'medium', 2: 'high' };

/** Bộ lọc Có đền bù (`EComplaintCompensationFilter`): Không 0 · Có 1 · Đã huỷ 2. */
export const COMPLAINT_COMPENSATION_FILTER = { None: 0, Active: 1, Cancelled: 2 } as const;

/** Khoá dịch của trạng thái phòng-đơn / đơn (`EReservationRoomStatus`: NoShow 0 · Booked 1 · Cancel 2 · Checkin 3 · Checkout 4). */
export const COMPLAINT_ROOM_STATUS_KEYS: Record<number, string> = { 0: 'noShow', 1: 'booked', 2: 'cancel', 3: 'checkin', 4: 'checkout' };

/** Phòng-đơn còn «mở» (Giữ chỗ / Đang ở) — Folio chịu ghi đền bù chỉ chọn trong nhóm này (R-13-02-8). */
export const COMPLAINT_OPEN_ROOM_STATUSES: readonly number[] = [1, 3];

/** Quyền của controller `Complaint` (api.yaml; decisions #12 Edit, #13 Start gồm Assign, #14 Compensate gồm gắn / gỡ gắn). */
export const COMPLAINT_ROLE_ACTIONS = ['Index', 'Detail', 'Create', 'Edit', 'Start', 'Resolve', 'Reopen', 'Compensate'] as const;

/** Mô tả / cách xử lý tối đa 2000 ký tự (ComplaintRules.TextMaxLength). */
export const COMPLAINT_TEXT_MAX = 2000;
/** Lý do (mở lại, đền bù, gắn, gỡ gắn) tối đa 500 ký tự. */
export const COMPLAINT_REASON_MAX = 500;
/** Chuỗi tìm nhanh tối đa 100 ký tự (R-13-04-11). */
export const COMPLAINT_KEYWORD_MAX = 100;
/** Ô tìm đơn: gõ từ 2 ký tự mới gợi ý (R-13-01-5). */
export const COMPLAINT_SEARCH_MIN = 2;
/** Lọc Người phụ trách: 0 = «Chưa phân công» (decisions #18). */
export const COMPLAINT_UNASSIGNED = 0;
/** Cỡ trang mặc định 20 (chọn 10 · 20 · 50 — F-13-04 M1). */
export const COMPLAINT_PAGE_SIZE = 20;
/** Các cỡ trang được chọn. */
export const COMPLAINT_PAGE_SIZES = [10, 20, 50];
/** Folio «Sổ quỹ chung» ở ô chọn (lệnh gửi `null`). */
export const COMPLAINT_MAIN_FOLIO = 0;

/** Một dòng M15 (`ComplaintItemDTO`). */
export interface ComplaintItemDTO {
  id: number;
  createdDate: string;
  reservationId: number;
  bookingReference: string | null;
  reservationStatus: number | null;
  roomId: number | null;
  roomCode: string | null;
  reservationRoomId: number | null;
  currentRoomCode: string | null;
  complaintCategoryId: number;
  complaintCategoryName: string | null;
  severity: number;
  status: number;
  assignedUserId: number | null;
  assignedUserName: string | null;
  transactionId: number | null;
  compensationAmount: number | null;
  compensationCancelled: boolean;
  createdUser: number;
  createdUserName: string | null;
}

/** Ba thẻ đếm (`ComplaintSummaryDTO`) — KHÔNG theo bộ lọc (R-13-04-16). */
export interface ComplaintSummaryDTO {
  openCount: number;
  highCount: number;
  mineCount: number;
}

/** Một phòng-đơn của đơn (`ComplaintRoomDTO`). */
export interface ComplaintRoomDTO {
  reservationRoomId: number;
  roomId: number | null;
  roomCode: string | null;
  status: number;
}

/** Một giao dịch đền bù / hoàn tiền (`ComplaintTransactionDTO`, VW-05). */
export interface ComplaintTransactionDTO {
  id: number;
  serviceName: string;
  amount: number;
  folioReservationRoomId: number | null;
  page: number;
  useReservationRoomId: number | null;
  useRoomCode: string | null;
  dateSystem: string;
  note: string | null;
  createdUser: number;
  createdUserName: string | null;
  isCancelled: boolean;
}

/** Chi tiết M9 (`ComplaintDetailDTO`). */
export interface ComplaintDetailDTO {
  id: number;
  hotelId: number;
  reservationId: number;
  reservationRoomId: number | null;
  roomId: number | null;
  complaintCategoryId: number;
  severity: number;
  description: string;
  status: number;
  assignedUserId: number | null;
  resolvedNote: string | null;
  resolvedDate: string | null;
  transactionId: number | null;
  refundTransactionId: number | null;
  dateSystem: string | null;
  createdDate: string;
  createdUser: number;
  updatedDate: string | null;
  updatedUser: number | null;
  expectedUpdatedDate: string;
  bookingReference: string | null;
  bookingName: string | null;
  ordererFullName: string | null;
  reservationStatus: number | null;
  roomCode: string | null;
  currentRoomCode: string | null;
  rooms: ComplaintRoomDTO[];
  complaintCategoryName: string | null;
  complaintCategoryActive: boolean;
  assignedUserName: string | null;
  createdUserName: string | null;
  updatedUserName: string | null;
  compensation: ComplaintTransactionDTO | null;
  refund: ComplaintTransactionDTO | null;
  hasActiveCompensation: boolean;
  hasActiveRefund: boolean;
  compensationConfigured: boolean;
  hasOpenRoom: boolean;
  reservationStateUnknown: boolean;
  isAnonymized: boolean;
  unlinkedCompensationCount: number;
}

/** Một đơn gợi ý ở ô tìm đơn (`ComplaintReservationOptionDTO`). */
export interface ComplaintReservationOptionDTO {
  id: number;
  bookingReference: string;
  bookingName: string | null;
  ordererFullName: string;
  status: number;
}

/** Kết quả ô tìm đơn (`ComplaintReservationSearchDTO`). */
export interface ComplaintReservationSearchDTO {
  items: ComplaintReservationOptionDTO[];
  hasMore: boolean;
}

/** Đơn đã chọn + phòng-đơn (`ComplaintReservationDTO`). */
export interface ComplaintReservationDTO {
  id: number;
  bookingReference: string;
  bookingName: string | null;
  ordererFullName: string;
  status: number;
  rooms: ComplaintRoomDTO[];
}

/** Loại khiếu nại cho ô chọn / ô lọc (`ComplaintCategoryOptionDTO`; `status` = đang Sử dụng). */
export interface ComplaintCategoryOptionDTO {
  id: number;
  code: string;
  name: string;
  status: boolean;
}

/** Người dùng của lõi (`ComplaintUserOptionDTO`). */
export interface ComplaintUserOptionDTO {
  id: number;
  displayName: string;
}

/** Một bill của đơn (`ComplaintBillDTO`; `folioReservationRoomId` null = sổ quỹ chung). */
export interface ComplaintBillDTO {
  folioReservationRoomId: number | null;
  page: number;
  balance: number;
}

/** Ngữ cảnh mở hộp ghi đền bù (`ComplaintCompensationContextDTO`). */
export interface ComplaintCompensationContextDTO {
  complaintId: number;
  status: number;
  expectedUpdatedDate: string;
  transactionId: number | null;
  serviceConfigured: boolean;
  serviceName: string | null;
  defaultPrice: number | null;
  systemDate: string | null;
  autoMoveToMain: boolean;
  rooms: ComplaintRoomDTO[];
  bills: ComplaintBillDTO[];
  defaultUseReservationRoomId: number | null;
  defaultFolioReservationRoomId: number | null;
  defaultPage: number | null;
  blockCode: string | null;
  blockMessage: string | null;
}

/** Kết quả lệnh ghi (`ComplaintSaveResultDTO`). */
export interface ComplaintSaveResultDTO {
  isDuplicate: boolean;
  resultCode: string;
  complaintId: number;
  status: number | null;
  updatedDate: string | null;
  transactionId: number | null;
  refundTransactionId: number | null;
  billBalance: number | null;
  duplicateComplaintId: number | null;
}

/** K51 `CreateComplaintCommand` — gửi ĐỦ trường (lessons #13). */
export interface CreateComplaintPayload {
  reservationId: number | null;
  reservationRoomId: number | null;
  complaintCategoryId: number | null;
  severity: number | null;
  description: string | null;
  confirmDuplicate: boolean;
  requestId: string;
}

/** Mốc so-sánh-rồi-ghi chung (`ComplaintStateCommand` — Start). */
export interface ComplaintStatePayload {
  id: number;
  expectedStatus: number;
  expectedUpdatedDate: string;
  requestId: string;
}

/** Sửa (`EditComplaintCommand`) — gửi ĐỦ trường sửa được (lessons #13 / #20). */
export interface EditComplaintPayload extends ComplaintStatePayload {
  reservationId: number | null;
  reservationRoomId: number | null;
  complaintCategoryId: number | null;
  severity: number | null;
  description: string | null;
}

/** Phân công (`AssignComplaintCommand`; trống = bỏ phân công, chỉ khi Open). */
export interface AssignComplaintPayload extends ComplaintStatePayload {
  assignedUserId: number | null;
}

/** K53 (`ResolveComplaintCommand`). */
export interface ResolveComplaintPayload extends ComplaintStatePayload {
  resolvedNote: string | null;
}

/** K54 (`ReopenComplaintCommand`). */
export interface ReopenComplaintPayload extends ComplaintStatePayload {
  reason: string | null;
}

/** K55 (`CompensateComplaintCommand`; `folioReservationRoomId` null = sổ quỹ chung). */
export interface CompensateComplaintPayload extends ComplaintStatePayload {
  expectedTransactionId: number | null;
  useReservationRoomId: number | null;
  folioReservationRoomId: number | null;
  page: number | null;
  amount: number | null;
  reason: string | null;
  expectedDate: string | null;
}

/** Gắn đền bù / hoàn tiền (`LinkComplaintTransactionCommand`; `expectedTransactionId` = giá trị ĐANG thấy của cột đích). */
export interface LinkComplaintTransactionPayload extends ComplaintStatePayload {
  expectedTransactionId: number | null;
  transactionId: number | null;
  reason: string | null;
}

/** Gỡ gắn đền bù / hoàn tiền (`UnlinkComplaintTransactionCommand`; lý do 1–500 bắt buộc). */
export interface UnlinkComplaintTransactionPayload extends ComplaintStatePayload {
  expectedTransactionId: number | null;
  reason: string | null;
}

/** Loại giao dịch gắn vào khiếu nại: đền bù (`TransactionId`) hay hoàn tiền (`RefundTransactionId`). */
export type ComplaintLinkKind = 'compensation' | 'refund';
