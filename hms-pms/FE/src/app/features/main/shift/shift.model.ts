// shift.model.ts — kiểu dữ liệu + hằng của module Ca làm việc (MOD-10 · F-10-01…06, module #26 đợt 1; _contracts/modules/Shift/api.yaml). KHÔNG Angular.

/** Cỡ trang mặc định của danh sách ca / yêu cầu (R-10-05-3, R-10-03-18); máy chủ kẹp tối đa 100. */
export const SHIFT_PAGE_SIZE = 50;

/** Độ dài tối đa của lý do / ghi chú (BR-M10-103). */
export const SHIFT_TEXT_MAX = 500;

/** Số tiền tối đa 13 chữ số (DC-11). */
export const SHIFT_MONEY_MAX = 9_999_999_999_999;

/** Số ngày lùi của bộ lọc ngày mặc định của danh sách ca: 6 ngày trước → hôm nay (R-10-05-3). */
export const SHIFT_DEFAULT_DAYS_BACK = 6;

/** Hành động của controller `Shift` ở SSO (script sso-094): chín quyền (DEV CHỐT 6); KHÔNG Export / Import / Delete. */
export const SHIFT_ROLE_ACTIONS = ['Index', 'Detail', 'Open', 'Close', 'WithdrawClose', 'Approve', 'Reject', 'ForceClose', 'Edit'] as const;

/** `Shift.Status` (EShiftStatus). */
export const SHIFT_STATUS = { Open: 0, Closed: 1, PendingClose: 2 } as const;

/** `Shift.CloseKind` (EShiftCloseKind). */
export const SHIFT_CLOSE_KIND = { Normal: 0, Forced: 1 } as const;

/** `ShiftCloseRequest.Status` (EShiftCloseRequestStatus). */
export const SHIFT_REQUEST_STATUS = { Pending: 0, Approved: 1, Rejected: 2, Withdrawn: 3 } as const;

/** Mã kết quả của lệnh ghi (api.yaml). */
export const SHIFT_CODES = {
  Ok: 'OK',
  Dup: 'ERR-DUP',
  State: 'ERR-STATE',
  Busy: 'ERR-BUSY',
  AlreadyOpen: 'ALREADY_OPEN',
  SharedDrawerBusy: 'SHARED_DRAWER_BUSY',
  DefinitionInactive: 'SHIFT_DEFINITION_INACTIVE',
  NoOpenShift: 'CA_CHUA_MO',
  PendingPayout: 'PENDING_PAYOUT',
  RecountLimit: 'RECOUNT_LIMIT',
  SameUser: 'SAME_USER',
  OwnShift: 'OWN_SHIFT_BLOCKED',
  PendingCloseBlocked: 'PENDING_CLOSE_BLOCKED',
} as const;

export interface MinUserRef {
  id: number;
  displayName: string;
}

/** Một dòng danh sách ca (ShiftDTO). */
export interface ShiftDTO {
  id: number;
  userId: number;
  userObject?: MinUserRef | null;
  status: number;
  openedAt: string;
  /** Ngày hệ thống lúc Mở ca (hiện «ngày hệ thống + giờ»; trống với ca cũ). */
  businessDate?: string | null;
  closedAt: string | null;
  /** Ngày hệ thống lúc đóng ca; trống khi chưa đóng / ca cũ. */
  closedBusinessDate?: string | null;
  openingCash: number;
  expectedCash: number | null;
  countedCash: number | null;
  difference: number | null;
  firstCountedCash: number | null;
  recountCount: number;
  closeKind: number | null;
  approvedByUserId: number | null;
  approvedByName: string | null;
  closedByUserId: number | null;
  closedByName: string | null;
  isOverdue: boolean;
}

export interface ShiftDefinitionOptionDTO {
  id: number;
  name: string;
  startTime: string;
  endTime: string;
}

/** «Ca của tôi» (đếm mù: không có số kỳ vọng). */
export interface ShiftCurrentDTO {
  hasShift: boolean;
  shiftId: number;
  status: number;
  openedAt: string;
  /** Ngày hệ thống lúc Mở ca (hiện «ngày hệ thống + giờ»; trống với ca cũ). */
  businessDate?: string | null;
  openMinutes: number;
  openingCash: number;
  shiftDefinitionId: number | null;
  shiftDefinitionName: string | null;
  isOverdue: boolean;
  maxShiftHours: number;
  recountCount: number;
  maxRecountCount: number | null;
  hasViewedDifference: boolean;
  pendingPayoutCount: number;
  closeRequestId: number | null;
  requestCountedCash: number | null;
  requestDifferenceReason: string | null;
  requestCloseNote: string | null;
  requestCreatedDate: string | null;
  /** Ngày hệ thống lúc gửi yêu cầu (hiện «ngày hệ thống + giờ»; trống với yêu cầu cũ). */
  requestBusinessDate?: string | null;
}

/** Phiếu đóng ca của ca đang mở (quyền Close): các số cộng thành tiền mặt phải có trong két. API bỏ thuộc tính null nên ngưỡng có thể vắng. */
export interface ShiftCloseSheetDTO {
  shiftId: number;
  openingCash: number;
  totalCashIn: number;
  totalCashOut: number;
  totalDrop: number;
  totalPayout: number;
  expectedCash: number;
  differenceThreshold?: number | null;
}

/** Loại khoản của «Tiền trong ca» có chi tiết (khớp `ShiftCashLinesCommand.Kind` ở máy chủ). */
export const SHIFT_LINE_KIND = { Receipt: 0, Refund: 1, Drop: 2, Payout: 3 } as const;
export type ShiftLineKind = (typeof SHIFT_LINE_KIND)[keyof typeof SHIFT_LINE_KIND];

/** Một dòng chi tiết của một khoản trong «Tiền trong ca» (số tiền luôn dương). API bỏ thuộc tính null nên `note` có thể vắng. */
export interface ShiftCashLineDTO {
  id: number;
  createdDate: string;
  /** Ngày hệ thống của dòng (giao dịch: DateSystem; nộp két / chi: BusinessDate); trống với khoản cũ ⇒ rơi về giờ thật. */
  dateSystem?: string | null;
  content: string;
  note?: string | null;
  reservationId?: number;
  amount: number;
}

export interface ShiftOpenContextDTO {
  sharedCashDrawer: boolean;
  suggestedOpeningCash: number | null;
  suggestedFromUserName: string | null;
  suggestedFromClosedAt: string | null;
  blockedCode: string | null;
  blockedMessage: string | null;
  definitions: ShiftDefinitionOptionDTO[];
  preselectedDefinitionId: number | null;
  serverTime: string;
}

export interface ShiftMethodRowDTO {
  serviceId: number;
  serviceName: string;
  isCash: boolean;
  receiptCount: number;
  receiptTotal: number;
  paymentCount: number;
  paymentTotal: number;
  net: number;
}

export interface ShiftSettleRowDTO {
  transactionId: number;
  dateSystem: string;
  serviceName: string;
  total: number;
}

export interface ShiftDayRowDTO {
  date: string;
  cashIn: number;
  cashOut: number;
  settle: number;
  nonCashIn: number;
  nonCashOut: number;
}

export interface ShiftDayCutDTO {
  id: number;
  businessDate: string | null;
  cutAt: string;
  cutByName: string | null;
}

export interface ShiftCashMovementDTO {
  id: number;
  type: number;
  createdDate: string;
  /** Ngày hệ thống lúc ghi khoản (hiện «ngày hệ thống + giờ»; trống với khoản cũ). */
  businessDate?: string | null;
  amount: number;
  reason: string;
  recipient: string | null;
  isVoided: boolean;
  voidReason: string | null;
  approvalStatus: number | null;
  decidedByName: string | null;
  decisionNote: string | null;
  writtenAfterFirstCount: boolean;
  voidedAfterFirstCount: boolean;
}

export interface ShiftOpeningEditDTO {
  id: number;
  createdDate: string;
  /** Ngày hệ thống lúc sửa (hiện «ngày hệ thống + giờ»; trống với lần sửa cũ). */
  businessDate?: string | null;
  editedByName: string | null;
  oldOpeningCash: number;
  newOpeningCash: number;
  editReason: string;
  writtenAfterFirstCount: boolean;
}

export interface ShiftReversalDTO {
  realCount: number;
  realTotal: number;
  settles: ShiftSettleRowDTO[];
}

export interface ShiftReportDTO {
  shift: ShiftDTO;
  hotelName: string;
  isDraft: boolean;
  numbersHidden: boolean;
  status: number;
  openingCashAtOpen: number;
  suggestedOpeningCash: number | null;
  openingDelta: number | null;
  openingReason: string | null;
  totalCashIn: number | null;
  totalCashOut: number | null;
  totalDrop: number | null;
  totalPayout: number | null;
  expectedCash: number | null;
  firstCountedCash: number | null;
  firstCountedAt: string | null;
  /** Ngày hệ thống lúc đếm lần đầu (hiện «ngày hệ thống + giờ»; trống với ca cũ). */
  firstCountedBusinessDate?: string | null;
  recountCount: number;
  differenceReason: string | null;
  approverName: string | null;
  approverNote: string | null;
  methods: ShiftMethodRowDTO[];
  settles: ShiftSettleRowDTO[];
  days: ShiftDayRowDTO[];
  dayCuts: ShiftDayCutDTO[];
  drops: ShiftCashMovementDTO[];
  payouts: ShiftCashMovementDTO[];
  openingEdits: ShiftOpeningEditDTO[];
  /** Tổng số lần Sửa tiền đầu ca THẬT (danh sách chỉ trả tối đa 200 lần mới nhất — R88). */
  openingEditCount: number;
  /** Tổng số khoản Nộp két THẬT (khối 5a chỉ trả tối đa 200 khoản mới nhất — R88, #27). */
  dropCount: number;
  /** Tổng số khoản Chi tiền mặt THẬT (khối 5b chỉ trả tối đa 200 khoản mới nhất — R88, #27). */
  payoutCount: number;
  reversals: ShiftReversalDTO;
}

export interface ShiftTransactionDTO {
  id: number;
  createdDate: string;
  dateSystem: string;
  reservationId: number;
  serviceName: string;
  isCash: boolean;
  hasRealCash: boolean;
  paymentRef: string | null;
  total: number;
}

export interface ShiftCloseRequestDTO {
  id: number;
  shiftId: number;
  status: number;
  createdDate: string;
  /** Ngày hệ thống lúc gửi yêu cầu (hiện «ngày hệ thống + giờ»; trống với yêu cầu cũ). */
  businessDate?: string | null;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  openedAt: string;
  /** Ngày hệ thống lúc mở ca (chép từ ca; trống với ca cũ). */
  openedBusinessDate?: string | null;
  openingCash: number;
  countedCash: number;
  expectedCash: number | null;
  difference: number | null;
  thresholdAtRequest: number;
  differenceReason: string;
  closeNote: string | null;
  decisionNote: string | null;
  updatedDate: string | null;
  /** Ngày hệ thống lúc quyết định (hiện «ngày hệ thống + giờ»; trống khi chưa quyết định / yêu cầu cũ). */
  decidedBusinessDate?: string | null;
  updatedUser: number | null;
  updatedUserObject?: MinUserRef | null;
  isMine: boolean;
}

export interface ShiftSettingDTO {
  hasRow: boolean;
  differenceThreshold: number | null;
  payoutApprovalLimit: number | null;
  maxRecountCount: number | null;
  sharedCashDrawer: boolean;
  maxShiftHours: number | null;
  /** Nguyên chuỗi máy chủ trả — gửi lại NGUYÊN VĂN làm `expectedUpdatedDate` (không qua Date: mất độ chính xác). */
  updatedDate: string | null;
  updatedUser: number | null;
  updatedUserObject?: MinUserRef | null;
  knownUserCount: number;
}

export interface ShiftSaveResultDTO {
  isDuplicate: boolean;
  resultCode: string;
  shiftId: number;
  status: number;
  closeRequestId: number | null;
  needsApproval: boolean;
  message: string | null;
  expectedCash: number | null;
  countedCash: number | null;
  difference: number | null;
}

export interface ShiftDifferenceResultDTO {
  isDuplicate: boolean;
  resultCode: string;
  shiftId: number;
  countedCash: number;
  openingCash: number;
  totalCashIn: number;
  totalCashOut: number;
  totalDrop: number;
  totalPayout: number;
  expectedCash: number;
  difference: number;
  recountCount: number;
  /** Ngưỡng cần người thứ hai duyệt tại lúc xem (D3); null = không đặt ngưỡng, hoặc lệnh Xem của quản lý. Chỉ có SAU lệnh Xem (đếm mù). */
  differenceThreshold: number | null;
  methods: ShiftMethodRowDTO[];
  settles: ShiftSettleRowDTO[];
}

export interface ShiftSettingSaveResultDTO {
  isDuplicate: boolean;
  resultCode: string;
  changed: boolean;
  setting: ShiftSettingDTO | null;
}

// ── Thân lệnh (mọi trường LUÔN gửi đủ — lessons #13) ──
export interface OpenShiftPayload {
  openingCash: number | null;
  openingReason: string | null;
  openNote: string | null;
  shiftDefinitionId: number | null;
  requestId: string;
}

export interface EditOpeningPayload {
  newOpeningCash: number | null;
  editReason: string | null;
  requestId: string;
}

export interface ViewDifferencePayload {
  shiftId: number | null;
  countedCash: number | null;
  rejectedCloseRequestId: string | null;
  requestId: string;
}

export interface ClosePayload {
  countedCash: number | null;
  expectedCashSeen: number | null;
  differenceReason: string | null;
  closeNote: string | null;
  requestId: string;
}

export interface WithdrawPayload {
  withdrawReason: string | null;
  requestId: string;
}

export interface DecidePayload {
  closeRequestId: number | null;
  decisionNote: string | null;
  requestId: string;
}

export interface ForceClosePayload {
  shiftId: number | null;
  countedCash: number | null;
  expectedCashSeen: number | null;
  forceReason: string | null;
  requestId: string;
}

export interface SaveSettingPayload {
  differenceThreshold: number | null;
  payoutApprovalLimit: number | null;
  maxRecountCount: number | null;
  sharedCashDrawer: boolean;
  maxShiftHours: number | null;
  expectedUpdatedDate: string | null;
  requestId: string;
}
