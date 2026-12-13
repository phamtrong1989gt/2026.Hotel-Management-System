// e-invoice-log.model.ts — hợp đồng FE của «Tra cứu hoá đơn và nhật ký nhà cung cấp» (MOD-09 · F-09-06, module #35 — api.yaml baseRoute api/main/EInvoiceLog).
// CHỈ ĐỌC (R-09-06-2): không lệnh ghi, không Xuất / Nhập. Chi tiết dùng lại hình `EInvoiceDetailDTO` của #34 (e-invoice.model).

import type { EInvoiceDetailDTO } from '../e-invoice/e-invoice.model';

/** Cỡ trang mặc định / lựa chọn (DC-14: 10 · 20 · 50 — EInvoiceLogRules). */
export const EINVOICE_LOG_PAGE_SIZE = 20;
export const EINVOICE_LOG_PAGE_SIZES = [10, 20, 50];

/** Hành động quyền SSO của controller EInvoiceLog (DEV CHỐT 3; sso-119). */
export const EINVOICE_LOG_ROLE_ACTIONS = ['Index', 'Detail', 'LogIndex', 'ViewPayload', 'Locks'] as const;

/** «Hoá đơn cần xem lại» (EInvoiceNightCheckFilter — R-09-06-10). */
export const NIGHT_CHECK = { None: 0, SourceMismatch: 1, SignedNotIssued: 2, DraftOfCompletedOrder: 3 } as const;
export type NightCheckValue = (typeof NIGHT_CHECK)[keyof typeof NIGHT_CHECK];

/** Hành động gọi nhà cung cấp (EInvoiceProviderLogAction 0…8 — R-09-06-22). */
export const PROVIDER_ACTIONS = [0, 1, 2, 3, 4, 5, 6, 7, 8] as const;

/** Hai hành động xem file: chỉ có dòng tóm tắt (R-09-06-24). */
export const SUMMARY_ONLY_ACTIONS: readonly number[] = [7, 8];

/** Số ký tự tối đa của mỗi phần payload máy chủ trả (R-09-06-24). */
export const PAYLOAD_MAX_CHARS = 20000;

/** Dòng danh sách hoá đơn (EInvoiceLogListItemDTO). */
export interface EInvoiceLogListItemDTO {
  id: number;
  displayNumber: string;
  invoiceNumber: string | null;
  templateNo: string | null;
  seriesSymbol: string | null;
  status: number;
  invoiceType: number;
  invoiceDate: string;
  legalInvoiceDate: string | null;
  buyerName: string;
  buyerTaxCode: string | null;
  orderCount: number;
  billCount: number;
  totalAmount: number;
  relatedInvoiceId: number | null;
  relationType: number | null;
  relationText: string | null;
  cancelledBy: number | null;
  cancelledByName: string | null;
  providerEnvironment: number | null;
  retentionExpired: boolean;
  createdDate: string;
}

/** Ngữ cảnh màn (EInvoiceLogContextDTO — R-09-06-9, 10, 41). */
export interface EInvoiceLogContextDTO {
  systemDate: string | null;
  retentionYears: number;
  retentionExpiredCount: number;
  nightCheckFilter: number;
  nightCheckDate: string | null;
  signedFrom: string | null;
  signedTo: string | null;
}

/** Một giao dịch nguồn của dòng gộp. */
export interface EInvoiceLineSourceDTO { lineNo: number; transactionId: number; quantity: number; amountBeforeTax: number; taxAmount: number; }
/** Một mã định danh của nhà cung cấp. */
export interface EInvoiceProviderRefDTO { refKey: string; refValue: string; createdDate: string; }
/** Một bước lịch sử trạng thái. */
/** Một bước lịch sử trạng thái — `step` là MÃ (Created · Signed · Issued · Cancelled), FE dịch `e-invoice-log.historySteps.*`. */
export interface EInvoiceStatusHistoryDTO { step: string; at: string | null; userId: number | null; userName: string | null; note: string | null; agreementRef: string | null; agreementDate: string | null; }

/** Chi tiết hoá đơn chỉ đọc (EInvoiceLogDetailDTO — R-09-06-13…20). */
export interface EInvoiceLogDetailDTO {
  invoice: EInvoiceDetailDTO;
  sources: EInvoiceLineSourceDTO[];
  providerRefs: EInvoiceProviderRefDTO[];
  history: EInvoiceStatusHistoryDTO[];
  notices: string[];
  needsTechnicalSupport: boolean;
}

/** Dòng nhật ký nhà cung cấp (không kèm payload — R-09-06-26). */
export interface EInvoiceProviderLogListItemDTO {
  id: number;
  eInvoiceId: number;
  invoiceDisplayNumber: string;
  action: number;
  attemptNo: number | null;
  isSuccess: boolean;
  hasPayload: boolean;
  createdDate: string;
  createdUser: number;
  createdUserName: string | null;
}

/** Nội dung gửi và nhận (đã cắt 20000 ký tự — R-09-06-24). */
export interface EInvoiceProviderPayloadDTO {
  id: number;
  eInvoiceId: number;
  invoiceDisplayNumber: string;
  action: number;
  isSuccess: boolean;
  createdDate: string;
  requestPayload: string | null;
  requestTruncated: boolean;
  responsePayload: string | null;
  responseTruncated: boolean;
}

/** Một bill của tab Bill đã lập hoá đơn (R-09-06-28, 29). */
export interface EInvoiceLockBillDTO {
  reservationId: number;
  bookingReference: string;
  folioReservationRoomId: number | null;
  folioName: string;
  page: number;
  isLocked: boolean;
  invoiceId: number | null;
  invoiceDisplayNumber: string | null;
  invoiceStatus: number | null;
  lockedAt: string | null;
}

/** Bộ lọc «Hoá đơn cần xem lại» mà hộp M7 trả về (null ở mọi ô = bỏ lọc). */
export interface EInvoiceNightCheckValue {
  nightCheckFilter: number;
  nightCheckDate: string | null;
  signedFrom: string | null;
  signedTo: string | null;
}
