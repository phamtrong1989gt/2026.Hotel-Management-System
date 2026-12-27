// e-invoice.model.ts — kiểu dữ liệu của module Hoá đơn điện tử (#34; MOD-09 · F-09-01, 02, 03). Khớp DTO / Command của BE (api.yaml, Controllers/EInvoiceController.cs).
// THEO KHÁCH SẠN (A-83): không có HotelId ở bất kỳ lệnh nào. Mọi lệnh ghi mang RequestId (DC-08, lessons #22).

/** Trạng thái hoá đơn (EInvoiceStatus). */
export const EINVOICE_STATUS = { Draft: 0, Signed: 1, Issued: 2, Cancelled: 3, Adjusted: 4, Replaced: 5 } as const;
/** Nguồn người mua (EInvoiceBuyerSourceType). */
export const BUYER_SOURCE = { Manual: 0, Partner: 1, Customer: 2 } as const;
/** Loại quan hệ (EInvoiceRelationType). */
export const RELATION_TYPE = { Adjustment: 0, Replacement: 1 } as const;
/** Nhóm danh sách (EInvoiceListView). Màn một danh sách dùng `All` (mọi trạng thái — decisions #35). */
export const LIST_VIEW = { Draft: 0, Sign: 1, Issued: 2, All: 3 } as const;
/** Kiểu người mua theo NĐ 254/2026 (EInvoiceBuyerKind — decisions #38). */
export const BUYER_KIND = { Individual: 0, Organization: 1, Consumer: 2 } as const;
/** Loại giấy tờ người mua (EInvoiceBuyerIdType). */
export const BUYER_ID_TYPE = { CitizenId: 1, Passport: 2 } as const;

/** Cỡ trang mặc định / tuỳ chọn (DC-14: 10 · 20 · 50 — EInvoiceRules.DefaultPageSize / MaxPageSize). */
export const EINVOICE_PAGE_SIZE = 20;
export const EINVOICE_PAGE_SIZES = [10, 20, 50];
/** Lý do 5…500 (R-09-02-26, R-09-03-3). */
export const REASON_MIN = 5;
export const REASON_MAX = 500;
/** Số văn bản thoả thuận ≤ 100 (R-09-03-18). */
export const AGREEMENT_REF_MAX = 100;
/** Xoá nháp: 1…50 mã một lệnh (decisions #19). */
export const DELETE_MAX = 50;
/** Chọn tất cả ≤ 1000 bill (R-09-01-8). */
export const SELECT_ALL_MAX = 1000;
/** Mã đặt phòng mỗi lần tìm ≤ 50 (R-09-01-6). */
export const BOOKING_REF_MAX = 50;

/** Quyền của controller EInvoice (DEV CHỐT 7, sso-118). */
export const EINVOICE_ROLE_ACTIONS = ['Index', 'Detail', 'Export', 'CreateDraft', 'DeleteDraft', 'Sign', 'Issue', 'CancelSigned', 'CancelIssued'] as const;

/** Một vướng / cảnh báo (R-09-01-5). level 0 = Chặn, 1 = Cảnh báo. */
export interface EInvoiceIssueDTO {
  code: string;
  message: string;
  level: number;
  reservationId?: number | null;
  folioReservationRoomId?: number | null;
  page?: number | null;
}

/** Kết quả lệnh ghi (EInvoiceWriteResultDTO). */
export interface EInvoiceWriteResultDTO {
  isDuplicate: boolean;
  resultCode: string;
  invoiceIds: number[];
  status?: number | null;
  stamp?: string | null;
  issues: EInvoiceIssueDTO[];
  phase2Message?: string | null;
  groupCount?: number | null;
}

/** Một dòng danh sách hoá đơn (EInvoiceListItemDTO). */
export interface EInvoiceListItemDTO {
  id: number;
  displayNumber: string;
  status: number;
  invoiceType: number;
  buyerName: string;
  buyerTaxCode?: string | null;
  orderCount: number;
  billCount: number;
  lineCount: number;
  totalAmount: number;
  invoiceDate: string;
  legalInvoiceDate?: string | null;
  invoiceNumber?: string | null;
  seriesSymbol?: string | null;
  lookupCode?: string | null;
  relatedInvoiceId?: number | null;
  relationType?: number | null;
  relationText?: string | null;
  needsRecheck: boolean;
  issueAttemptCount: number;
  issueUnknownResult: boolean;
  lastError?: string | null;
  providerEnvironment?: number | null;
  completedDate?: string | null;
  isLate: boolean;
  createdDate: string;
  createdUser: number;
  createdUserName?: string | null;
  stamp: string;
  /** Mã đặt phòng của các bill trong hoá đơn. */
  bookingReferences?: string[];
  /** Dòng đã điều chỉnh tay ⇒ không thêm bill từ dòng danh sách (decisions #39). */
  linesAdjusted?: boolean;
}

/** Ngữ cảnh màn (EInvoiceContextDTO). */
export interface EInvoiceContextDTO {
  systemDate?: string | null;
  maxLinesPerInvoice: number;
  maxOrdersPerInvoice: number;
  lateInvoiceWarnDays?: number | null;
  maxIssueAttempts: number;
  hasActiveConfig: boolean;
  providerConfigId?: number | null;
  providerCode?: string | null;
  isTestEnvironment: boolean;
  hasAdapter: boolean;
  isOneStep: boolean;
  supportsPreviewDraft: boolean;
  supportsQuery: boolean;
  supportsCancel: boolean;
  supportsAdjust: boolean;
  supportsReplace: boolean;
  warnings: string[];
}

/** Một bill (EInvoiceBillDTO). */
export interface EInvoiceBillDTO {
  reservationId: number;
  folioReservationRoomId?: number | null;
  page: number;
  bookingReference: string;
  partnerId?: number | null;
  partnerName?: string | null;
  completedDate?: string | null;
  folioName: string;
  revenueCount: number;
  revenueTotal: number;
  hasGuestInfo: boolean;
  revenuePageCount: number;
  isEligible: boolean;
  issues: EInvoiceIssueDTO[];
  eligibilityText: string;
  inDraftIds: number[];
  inDraftText?: string | null;
  hasAdjustmentTransaction: boolean;
  isLocked: boolean;
  /** Tên khách của bill (hộp chọn bill). */
  guestName?: string | null;
  /** Các lần phát sinh dịch vụ của bill (hộp chọn bill — chỉ xem). */
  serviceLines?: EInvoiceBillLineDTO[];
}

/** Một lần phát sinh dịch vụ của bill (EInvoiceBillLineDTO). */
export interface EInvoiceBillLineDTO {
  date: string;
  serviceName: string;
  quantity: number;
  unitPrice: number;
  amount: number;
}

/** Một bill gửi lên (EInvoiceBillInput). */
export interface EInvoiceBillInput {
  reservationId: number;
  folioReservationRoomId: number | null;
  page: number;
}

/** Một dòng hoá đơn (EInvoiceLineDTO). */
export interface EInvoiceLineDTO {
  lineNo: number;
  description: string;
  itemCode?: string | null;
  unit: string;
  quantity: number;
  unitPrice: number;
  amountBeforeTax: number;
  taxRateType: number;
  taxAmount: number;
  transactionId?: number | null;
  isDiscountLine: boolean;
  sourceCount: number;
  originalTaxRateType?: number | null;
  /** Giao dịch nguồn của dòng — gửi lại khi điều chỉnh tay (decisions #39). */
  sourceTransactionIds?: number[];
  /** Chỉ ở máy khách: số dòng trước khi điều chỉnh (null = dòng mới thêm). */
  originalLineNo?: number | null;
}

/** Tổng hợp thuế (EInvoiceTaxSummaryDTO). */
export interface EInvoiceTaxSummaryDTO {
  taxRateType: number;
  totalAmountBeforeTax: number;
  totalTaxAmount: number;
}

/** Người mua (EInvoiceBuyerDTO / EInvoiceBuyerInput). [PII] */
export interface EInvoiceBuyer {
  sourceType: number;
  sourceId?: number | null;
  name: string;
  taxCode?: string | null;
  address?: string | null;
  idCard?: string | null;
  idType?: number | null;
  budgetUnitCode?: string | null;
  email?: string | null;
  /** Kiểu người mua (BUYER_KIND) — nháp cũ có thể trống. */
  kind?: number | null;
  /** Quốc tịch khách nước ngoài (danh mục quốc tịch). */
  nationalityId?: number | null;
  nationality?: string | null;
}

/** Dựng thử nháp (EInvoiceDraftPreviewDTO). */
export interface EInvoiceDraftPreviewDTO {
  lines: EInvoiceLineDTO[];
  taxSummaries: EInvoiceTaxSummaryDTO[];
  bills: EInvoiceBillDTO[];
  totalAmountBeforeTax: number;
  totalTaxAmount: number;
  totalAmount: number;
  amountInWords: string;
  orderCount: number;
  overLimit: boolean;
  groupCount: number;
  buyer?: EInvoiceBuyer | null;
  paymentMethod?: number | null;
  issues: EInvoiceIssueDTO[];
  roomNightsGrouped?: boolean;
}

/** Người mua để chọn (EInvoiceBuyerOptionDTO). */
export interface EInvoiceBuyerOptionDTO {
  id: number;
  name: string;
  taxCode?: string | null;
  address?: string | null;
  email?: string | null;
  isDefault: boolean;
  isAssigned: boolean;
}

/** Một mắt chuỗi quan hệ (EInvoiceRelationDTO). */
export interface EInvoiceRelationDTO {
  id: number;
  displayNumber: string;
  isOriginal: boolean;
  relationType?: number | null;
  relationTypeName: string;
  status: number;
  signedAt?: string | null;
  relationReason?: string | null;
}

/** Chi tiết hoá đơn (EInvoiceDetailDTO). [PII] */
export interface EInvoiceDetailDTO {
  id: number;
  displayNumber: string;
  status: number;
  invoiceType: number;
  hasTaxAuthorityCode: boolean;
  invoiceDate: string;
  legalInvoiceDate?: string | null;
  templateNo?: string | null;
  seriesSymbol?: string | null;
  providerCode?: string | null;
  providerEnvironment?: number | null;
  sellerName?: string | null;
  sellerTaxCode?: string | null;
  sellerAddress?: string | null;
  buyer: EInvoiceBuyer;
  buyerPersonalDataCleared: boolean;
  needsRecheck: boolean;
  paymentMethod: number;
  linesMerged: boolean;
  /** Gom tiền phòng (decisions #37). */
  roomNightsGrouped?: boolean;
  /** Dòng đã điều chỉnh tay (decisions #39). */
  linesAdjusted?: boolean;
  /** Tổng tiền giao dịch nguồn (chỉ có ở nháp đã điều chỉnh tay). */
  sourceTotalAmount?: number | null;
  totalAmountBeforeTax: number;
  totalTaxAmount: number;
  totalAmount: number;
  amountInWords: string;
  relatedInvoiceId?: number | null;
  relationType?: number | null;
  relationReason?: string | null;
  relationAgreementRef?: string | null;
  relationAgreementDate?: string | null;
  signedAt?: string | null;
  invoiceNumber?: string | null;
  lookupCode?: string | null;
  taxAuthorityCode?: string | null;
  providerInvoiceId?: string | null;
  issueAttemptCount: number;
  issueUnknownResult: boolean;
  issuedAt?: string | null;
  cancelledAt?: string | null;
  cancelReason?: string | null;
  createdDate: string;
  createdUser: number;
  stamp: string;
  lastError?: string | null;
  items: EInvoiceLineDTO[];
  bills: EInvoiceBillDTO[];
  taxSummaries: EInvoiceTaxSummaryDTO[];
  relations: EInvoiceRelationDTO[];
  warnings: EInvoiceIssueDTO[];
}

/** Kết quả Kiểm tra (EInvoiceValidationDTO). */
export interface EInvoiceValidationDTO {
  issues: EInvoiceIssueDTO[];
  hasBlock: boolean;
  recheckCleared: boolean;
}

/** Lấy số giấy tờ (EInvoiceIdCardDTO). [PII] */
export interface EInvoiceIdCardDTO {
  idCard?: string | null;
  idType?: number | null;
  nationalityId?: number | null;
  message?: string | null;
}

/** Lệnh lập nháp (CreateEInvoiceDraftCommand). */
export interface CreateEInvoiceDraftCommand {
  requestId: string;
  bills: EInvoiceBillInput[];
  splitWhenOverLimit: boolean;
  linesMerged: boolean;
  invoiceType: number;
  hasTaxAuthorityCode: boolean;
  paymentMethod: number | null;
  buyer: EInvoiceBuyer;
  roomNightsGrouped?: boolean;
  /** true = `lines` là ĐỦ mọi dòng sau điều chỉnh; false = bỏ điều chỉnh; vắng = giữ trạng thái đang lưu (decisions #39). */
  manualAdjusted?: boolean;
  lines?: EInvoiceLineInput[];
}

/** Một dòng gửi lên (EInvoiceLineInput). `lineNo` null = dòng mới thêm. */
export interface EInvoiceLineInput {
  lineNo: number | null;
  description: string;
  itemCode: string | null;
  unit: string;
  quantity?: number;
  unitPrice?: number;
  amountBeforeTax?: number;
  taxRateType?: number;
  taxAmount?: number;
  sourceTransactionIds?: number[];
}

/** Lệnh sửa nháp (EditEInvoiceDraftCommand). */
export interface EditEInvoiceDraftCommand extends Omit<CreateEInvoiceDraftCommand, 'splitWhenOverLimit'> {
  id: number;
  expectedStamp: string;
  lines: EInvoiceLineInput[];
}

/** Ba nhóm lệnh theo một hoá đơn. */
export interface EInvoiceIdCommand { requestId: string; id: number; }
export interface EInvoiceIssueCommand extends EInvoiceIdCommand { manualReconcileConfirmed: boolean; }
export interface CancelSignedEInvoiceCommand extends EInvoiceIdCommand { reason: string; manualReconcileConfirmed: boolean; }
export interface CreateEInvoiceRelationCommand { requestId: string; originalId: number; reason: string; agreementRef: string | null; agreementDate: string | null; }
export interface EditEInvoiceAdjustmentCommand {
  requestId: string; id: number; expectedStamp: string; bills: EInvoiceBillInput[]; reason: string; agreementRef: string | null; agreementDate: string | null;
}
export interface CancelIssuedEInvoiceCommand extends EInvoiceIdCommand {
  reason: string; agreementRef: string | null; agreementDate: string | null; manualCancelConfirmed: boolean;
}

/** Hộp xác nhận ký / ký và phát hành / phát hành / thử lại (M7). */
export type EInvoiceSignMode = 'sign' | 'signIssue' | 'issue';
export interface EInvoiceSignDialogData { mode: EInvoiceSignMode; row: EInvoiceListItemDTO; context: EInvoiceContextDTO | null; }

/** Hộp lý do: huỷ đã ký (K41) · huỷ đã phát hành (K42, M9) · lập nháp điều chỉnh / thay thế (K37). */
export type EInvoiceReasonMode = 'cancelSigned' | 'cancelIssued' | 'adjust' | 'replace';
export interface EInvoiceReasonDialogData { mode: EInvoiceReasonMode; row: EInvoiceListItemDTO; context: EInvoiceContextDTO | null; }

/**
 * Màn chi tiết MỘT trang (decisions #38). `id` null = nháp mới từ `bills`; `addBills` = bill vừa chọn để thêm vào nháp đang mở (chưa lưu).
 * `context` = ngữ cảnh màn (trần dòng / đơn, khả năng bộ chuyển đổi).
 */
export interface EInvoiceFormData {
  id: number | null;
  bills?: EInvoiceBillDTO[];
  addBills?: EInvoiceBillDTO[];
  context?: EInvoiceContextDTO | null;
  createdUserName?: string | null;
}

/** Kết quả đóng màn chi tiết: `reload` = danh sách nạp lại; `next` = nháp điều chỉnh / thay thế vừa lập để mở tiếp. */
export interface EInvoiceFormResult { reload: boolean; next?: { id: number; relationType: number } | null; }

/** Hộp chọn bill: `addTo` = đang thêm bill vào hoá đơn (số nháp hiện ở tiêu đề); `exclude` = khoá bill đã có. */
export interface EInvoiceBillPickData {
  context: EInvoiceContextDTO | null;
  /** Mã đặt phòng lọc sẵn khi mở từ đơn / Folio. */
  bookingReference?: string | null;
  addTo?: { id: number | null; displayNumber: string } | null;
  exclude?: string[];
}

/** Kết quả tra cứu mã số thuế (EInvoiceTaxLookupResultDTO — decisions #41). */
export interface EInvoiceTaxLookupResultDTO {
  taxCode: string;
  name: string;
  address?: string | null;
  status?: string | null;
  email?: string | null;
  sourceName: string;
}
