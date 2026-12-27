// shift-cash-movement.model.ts — kiểu dữ liệu + hằng của module Nộp két và chi tiền mặt (MOD-10 · F-10-08, module #27; _contracts/modules/ShiftCashMovement/api.yaml). KHÔNG Angular.
// Không kiểu nào của module mang tổng nộp / chi; tiền mặt kỳ vọng chỉ đọc qua phiếu đóng ca của module Shift (hộp ghi khoản, quyền Shift/Close — R-10-08-9).

/** Cỡ trang mặc định của hai bảng (R-10-08-26); máy chủ kẹp tối đa 100. */
export const SCM_PAGE_SIZE = 50;

/** Độ dài tối đa của lý do / ghi chú (BR-M10-103). */
export const SCM_TEXT_MAX = 500;

/** Độ dài tối đa của Người nhận (R-10-08-6). */
export const SCM_RECIPIENT_MAX = 200;

/** Số tiền tối đa 13 chữ số (DC-11). */
export const SCM_MONEY_MAX = 9_999_999_999_999;

/** Hành động của controller `ShiftCashMovement` ở SSO (script sso-100): sáu quyền (DEV CHỐT 5); KHÔNG Edit / Delete / Export / Import. */
export const SCM_ROLE_ACTIONS = ['Index', 'Detail', 'Add', 'Void', 'Confirm', 'Reject'] as const;

/** `ShiftCashMovement.Type` (EShiftCashMovementType). */
export const SCM_TYPE = { NopKet: 0, ChiTienMat: 1 } as const;

/** `ShiftCashMovement.ApprovalStatus` (EShiftCashApprovalStatus; null = không cần xác nhận). */
export const SCM_APPROVAL = { Pending: 0, Confirmed: 1, Rejected: 2 } as const;

/** `Shift.Status` (EShiftStatus). */
export const SCM_SHIFT_STATUS = { Open: 0, Closed: 1, PendingClose: 2 } as const;

/** Mã kết quả của lệnh ghi (api.yaml). */
export const SCM_CODES = {
  Ok: 'OK',
  Dup: 'ERR-DUP',
  State: 'ERR-STATE',
  Busy: 'ERR-BUSY',
  NoOpenShift: 'CA_CHUA_MO',
  PendingClose: 'CA_CHO_DUYET',
  SameUser: 'SAME_USER',
  NotShiftOwner: 'NOT_SHIFT_OWNER',
  TypeInvalid: 'TYPE_INVALID',
} as const;

export interface MinUserRef {
  id: number;
  displayName: string;
}

/** Ngữ cảnh trang (ShiftCashMovementContextDTO) — không số tiền. */
export interface ShiftCashMovementContextDTO {
  hasShift: boolean;
  shiftId: number | null;
  shiftStatus: number | null;
  openedAt: string | null;
  /** Ngày hệ thống lúc Mở ca (hiện «ngày hệ thống + giờ»; trống với ca cũ). */
  businessDate?: string | null;
  firstCountedAt: string | null;
  pendingCount: number;
  /** Hạn mức chi CF-19 (trống = không đặt hạn mức) — hộp ghi báo TRƯỚC khi ghi. */
  payoutApprovalLimit?: number | null;
}

/** Một khoản (ShiftCashMovementItemDTO). */
export interface ShiftCashMovementItemDTO {
  id: number;
  shiftId: number;
  type: number;
  amount: number;
  reason: string;
  recipient: string | null;
  isVoided: boolean;
  voidReason: string | null;
  approvalStatus: number | null;
  decidedByUserId: number | null;
  decidedByName: string | null;
  decidedAt: string | null;
  /** Ngày hệ thống lúc xác nhận / từ chối (hiện «ngày hệ thống + giờ»; trống với khoản cũ). */
  decidedBusinessDate?: string | null;
  decisionNote: string | null;
  createdDate: string;
  /** Ngày hệ thống lúc ghi khoản (hiện «ngày hệ thống + giờ»; trống với khoản cũ). */
  businessDate?: string | null;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate: string | null;
  /** Ngày hệ thống lúc huỷ khoản (hiện «ngày hệ thống + giờ»; trống với khoản cũ). */
  voidedBusinessDate?: string | null;
  updatedUser: number | null;
  voidedByName: string | null;
  writtenAfterFirstCount: boolean;
  voidedAfterFirstCount: boolean;
  isMine: boolean;
  shiftStatus: number;
}

/** Kết quả lệnh ghi (ShiftCashMovementSaveResultDTO). */
export interface ShiftCashMovementSaveResultDTO {
  isDuplicate: boolean;
  resultCode: string;
  movementId: number;
  shiftId: number;
  approvalStatus: number | null;
  isVoided: boolean;
  overLimit: boolean;
  payoutApprovalLimit: number | null;
}

/** Thân lệnh Ghi khoản (AddShiftCashMovementCommand) — LUÔN đủ trường (lessons #13). */
export interface AddPayload {
  type: number;
  amount: number | null;
  reason: string | null;
  recipient: string | null;
  requestId: string;
}

/** Thân lệnh Huỷ khoản (VoidShiftCashMovementCommand). */
export interface VoidPayload {
  movementId: number | null;
  voidReason: string | null;
  requestId: string;
}

/** Thân lệnh Xác nhận / Từ chối (DecideShiftCashMovementCommand). */
export interface DecidePayload {
  movementId: number | null;
  decisionNote: string | null;
  requestId: string;
}
