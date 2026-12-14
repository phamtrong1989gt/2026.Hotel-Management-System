// partner-receipt.model.ts — kiểu dữ liệu + hằng của module Thu công nợ đối tác (MOD-08 · F-08-11, module #32; _contracts/modules/PartnerReceipt/api.yaml). KHÔNG Angular.

/** Cỡ trang mặc định (DC-14, R-08-11-42); máy chủ kẹp tối đa 100. Lưới phân bổ M3 phân trang máy khách cùng cỡ (R-08-11-27). */
export const PR_PAGE_SIZE = 50;

/** Tối đa dòng phân bổ khác 0 mỗi phiếu (R-08-11-27). */
export const PR_MAX_ALLOCATIONS = 200;

/** Độ dài tối đa ghi chú / lý do đảo (R-08-11-22, R-08-11-35). */
export const PR_TEXT_MAX = 500;

/** Độ dài tối đa mã tham chiếu (R-08-11-20). */
export const PR_REF_MAX = 50;

/** Số tiền tối đa (R-08-11-18). */
export const PR_MONEY_MAX = 9_999_999_999_999;

/** Hành động của controller `PartnerReceipt` ở SSO (script sso-103 + sso-124 cho Export; R-08-11-53): KHÔNG Edit / Delete / Import. */
export const PR_ROLE_ACTIONS = ['Index', 'Detail', 'Create', 'Reverse', 'Export'] as const;

/** Chip công nợ của M1 (`EPartnerDebtState`); không gửi = tất cả đối tác đã phát sinh công nợ. */
export const PR_DEBT_STATE = { Owing: 1, Settled: 2 } as const;

/** Tham số lọc của chip công nợ. */
export const PR_DEBT_STATE_PARAM = 'debtState';

/** `PartnerReceipt.Kind` (EPartnerReceiptKind). */
export const PR_KIND = { Receipt: 0, Reversal: 1 } as const;

/** Mã kết quả của lệnh ghi (api.yaml). */
export const PR_CODES = {
  Ok: 'OK',
  Dup: 'ERR-DUP',
  State: 'ERR-STATE',
  Busy: 'ERR-BUSY',
  Day: 'ERR-DAY',
  Input: 'ERR-INPUT',
  DupRef: 'WARN_DUP_PAYMENTREF',
} as const;

export interface MinUserRef {
  id: number;
  displayName: string;
}

/** Một dòng M1 (PartnerDebtItemDTO). */
export interface PartnerDebtItemDTO {
  id: number;
  code: string;
  name: string;
  status: boolean;
  isDefault: boolean;
  debt: number;
  unallocated: number;
  age0To30: number;
  age31To60: number;
  age61To90: number;
  ageOver90: number;
}

/** Đầu hộp + KPI M2 (PartnerDebtSummaryDTO). */
export interface PartnerDebtSummaryDTO extends PartnerDebtItemDTO {
  systemDate: string | null;
  canReceive: boolean;
}

/** Phần còn nợ của một Receivable gốc (PartnerReceivableLineDTO). */
export interface PartnerReceivableLineDTO {
  transactionId: number;
  reservationId: number;
  bookingReference: string;
  dateSystem: string;
  ageDays: number;
  amount: number;
  reversedAmount: number;
  allocatedAmount: number;
  outstanding: number;
}

/** Một phiếu (PartnerReceiptItemDTO). */
export interface PartnerReceiptItemDTO {
  id: number;
  kind: number;
  serviceId: number;
  serviceName: string;
  paymentRef: string | null;
  amount: number;
  dateSystem: string;
  note: string | null;
  reversesReceiptId: number | null;
  isReversed: boolean;
  reversedById: number | null;
  allocatedAmount: number;
  allocationCount: number;
  createdDate: string;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
}

/** Một dòng phân bổ của phiếu (M6). */
export interface PartnerReceiptAllocationLineDTO {
  transactionId: number;
  reservationId: number;
  bookingReference: string;
  dateSystem: string | null;
  amount: number;
}

/** Chi tiết phiếu (M6 — PartnerReceiptDetailDTO). */
export interface PartnerReceiptDetailDTO extends PartnerReceiptItemDTO {
  partnerId: number;
  partnerCode: string;
  partnerName: string;
  reversedByDate: string | null;
  unallocated: number;
  allocations: PartnerReceiptAllocationLineDTO[];
}

/** Một dịch vụ chọn được ở M3. */
export interface PartnerReceiptServiceOptionDTO {
  id: number;
  code: string;
  name: string;
  requirePaymentRef: boolean;
}

/** Ngữ cảnh M3 (PartnerReceiptCreateContextDTO). */
export interface PartnerReceiptCreateContextDTO {
  partnerId: number;
  partnerCode: string;
  partnerName: string;
  partnerStatus: boolean;
  isDefault: boolean;
  debt: number;
  unallocated: number;
  systemDate: string | null;
  services: PartnerReceiptServiceOptionDTO[];
  receivables: PartnerReceivableLineDTO[];
  receivableTotal: number;
}

/** Kết quả lệnh ghi (PartnerReceiptSaveResultDTO). */
export interface PartnerReceiptSaveResultDTO {
  isDuplicate: boolean;
  resultCode: string;
  receiptId: number;
  partnerId: number;
  amount: number;
  allocatedAmount: number;
  debtAfter: number;
}

/** Một dòng phân bổ của lệnh (PartnerReceiptAllocationInput). */
export interface AllocationInput {
  transactionId: number;
  amount: number;
}

/** Thân K20 (CreatePartnerReceiptCommand) — LUÔN đủ trường (lessons #13). */
export interface CreatePayload {
  partnerId: number;
  serviceId: number | null;
  amount: number | null;
  paymentRef: string | null;
  note: string | null;
  allocations: AllocationInput[];
  confirmDuplicateRef: boolean;
  expectedDate: string | null;
  requestId: string;
}

/** Thân K21 (ReversePartnerReceiptCommand). */
export interface ReversePayload {
  receiptId: number | null;
  reason: string | null;
  expectedDate: string | null;
  requestId: string;
}
