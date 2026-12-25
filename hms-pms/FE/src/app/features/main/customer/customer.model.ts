// customer.model.ts — kiểu dữ liệu và hằng của module Khách hàng (F-03-03, F-03-04). Khoá = tên thuộc tính C# viết camelCase (BE trả JSON camelCase; enum trả SỐ).
// Dữ liệu CÁ NHÂN: không ghi giá trị của các kiểu này vào console / storage trình duyệt / URL trang (R-03-03-61, dev chốt lượt sinh 2026-11-26).

/** Cỡ trang mặc định của danh sách (R-03-03-43); BE kẹp tối đa 100. */
export const CUSTOMER_PAGE_SIZE = 50;

/** URL ô lọc cột Nhân viên chăm sóc (tương đối — `g-cell-find` tự ghép `serverAPI`). */
export const CUSTOMER_CARE_STAFF_FILTER_API = 'api/main/Customer/SearchCareStaff';

/** Tham số khách sạn đang XEM (đọc chéo chỉ đọc khi «Sao chép khách từ khách sạn khác», R-03-03-4/5). */
export const CUSTOMER_HOTEL_PARAM = 'hotelId';

/** Thời gian chờ sau lần gõ cuối của ô tìm nhanh trước khi tìm (R-03-03-43). */
export const CUSTOMER_TEXT_SEARCH_DELAY_MS = 500;

/** Giới tính điền sẵn khi THÊM khách = «Khác» (`ESex.Other` — dev 2026-12-10). */
export const CUSTOMER_DEFAULT_SEX = 2;

/** Cột lọc bằng chữ (tham số cùng tên cột) — mỗi cột một ô, không gộp (dev 2026-12-10). */
export const CUSTOMER_TEXT_FILTERS: readonly string[] = ['nameKeyword', 'cardKeyword', 'phoneKeyword', 'emailKeyword'];

/**
 * Khoá `categoryData` mà màn đọc. `sexs` (không phải `sexes`): lõi đặt khoá enum bằng cách bỏ chữ `E` rồi thêm `s` (`EnumDiscovery.Pluralize`) và BE khai `[CategoryEnum]` không tên cho `ESex`;
 * test nối dây đọc hai tệp đó. `nationalities` = danh mục Quốc tịch của lõi (A-58). Hạng khách KHÔNG có ở đây: danh mục theo khách sạn (A-97) nạp qua API có phạm vi `SearchGuestClasses`.
 */
export const CUSTOMER_CATEGORY = {
  sex: 'sexs',
  identificationType: 'identificationTypes',
  nationality: 'nationalities',
} as const;

/** Giá trị enum `EIdentificationType` của BE (giá trị 0 = Căn cước công dân LÀ giá trị hợp lệ — không được coi là «chưa chọn»). */
export const CUSTOMER_ID_TYPE = { citizenId: 0, identityCard: 1, passport: 2, drivingLicense: 3, other: 9 } as const;

/** Icon của nhãn Loại giấy tờ trong lưới (UL25: mọi trạng thái hiện ICON + CHỮ); khoá = giá trị `EIdentificationType`. */
export const CUSTOMER_ID_TYPE_ICONS: { [value: string]: string } = { 0: 'badge', 1: 'contact_page', 2: 'flight', 3: 'directions_car', 9: 'description' };

/** Giá trị enum `ECustomerDuplicateType` của BE. */
export const CUSTOMER_DUPLICATE_TYPE = { idAndNationality: 0, idOtherNationality: 1, phone: 2, nameBirthdayNationality: 3 } as const;   // 3: chỉ Xem trước sao chép (R-03-08-10)

/** Kênh của hộp Đồng ý nhận thông báo (`ENotificationChannel`: 0 Email · 1 SMS; Nội bộ không có ở hộp). */
export const CUSTOMER_CONSENT_CHANNEL = { email: 0, sms: 1 } as const;

/** Độ dài tối đa của các ô (R-03-03-6, R-03-03-9; khớp `CustomerInputCommand`). */
export const CUSTOMER_MAX_LENGTH = { fullName: 100, identificationCard: 50, phone: 20, email: 100, address: 200, note: 2000 } as const;

/** Độ dài tối đa của các ô hộp «Tạo đối tác từ khách» (khớp `CreatePartnerFromCustomerCommand`). */
export const CUSTOMER_PARTNER_MAX_LENGTH = { code: 50, name: 200, phone: 20, taxCode: 20, email: 100, address: 200 } as const;

/** Ngày sinh nhỏ nhất (R-03-03-10) dạng `yyyy-MM-dd`. */
export const CUSTOMER_MIN_BIRTHDAY = '1900-01-01';

/** Tiền tố mã đối tác điền sẵn khi tạo đối tác từ khách (R-03-03-55: «KH» cộng Id khách). */
export const CUSTOMER_PARTNER_CODE_PREFIX = 'KH';

/** Người dùng rút gọn gắn kèm bản ghi đọc (ô Ngày tạo / Ngày sửa). */
export interface MinUserRef {
  id: number;
  userName?: string;
  displayName?: string;
  avatar?: string;
}

/** Một hồ sơ khách do BE trả (CustomerDTO). */
export interface CustomerDTO {
  id: number;
  hotelId: number;
  hotelName: string;
  fullName: string;
  /** Tên hiển thị ở danh sách: họ tên, «ĐÃ ẨN DANH» hoặc «ĐÃ GỘP VÀO …» (R-03-03-35). */
  listName: string;
  sex: number;
  nationalityId: number;
  nationalityName: string;
  identificationCard?: string | null;
  identificationType?: number | null;
  phone?: string | null;
  email?: string | null;
  /** Email đang lưu sai dạng (hồ sơ cũ — R-03-03-15). */
  emailInvalid: boolean;
  address?: string | null;
  birthday?: string | null;
  guestClassId?: number | null;
  guestClassName: string;
  careStaffId?: number | null;
  careStaffName: string;
  note?: string | null;
  isAnonymized: boolean;
  mergedIntoId?: number | null;
  /** Chỉ đọc: xem khách sạn khác, đã ẩn danh hoá hoặc đã gộp. */
  isReadOnly: boolean;
  consentEmail: boolean;
  consentSms: boolean;
  /** Kênh đồng ý chưa ghi được sau khi thêm (R-03-03-29). */
  consentFailedChannels?: number[];
  createdDate: string;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  /** Mốc đồng thời: gửi lại NGUYÊN CHUỖI ở `expectedUpdatedDate` (R-03-03-32). */
  updatedDate?: string | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Lệnh của hộp khách (lớp để lớp nền dựng từ DTO). Payload gửi đi thật dựng ở `buildWritePayload` (customer.util.ts). */
export class CustomerCommand {
  id?: number;
  hotelId?: number | null;
  fullName?: string;
  sex?: number | null;
  nationalityId?: number | null;
  identificationType?: number | null;
  identificationCard?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  birthday?: string | null;
  guestClassId?: number | null;
  careStaffId?: number | null;
  note?: string | null;
  /** Ô tick đồng ý — chỉ có ở form THÊM, mặc định không tick (R-03-03-28). */
  allowNotification?: boolean;

  /** Dựng lệnh từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường (hộp Sửa nạp sẵn); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: CustomerDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một khách sạn của SearchHotels (BE CustomerHotelOptionDTO): `isCurrent` = khách sạn của vai trò. */
export interface CustomerHotelOption {
  id: number;
  code: string;
  name: string;
  displayName: string;
  isCurrent: boolean;
  /** A-129 mục 3: được làm khách sạn NGUỒN của «Sao chép» (người dùng có vai trò ở khách sạn này). */
  canCopyFrom: boolean;
}

/** Một khách có thể trùng (BE CustomerDuplicateDTO) cho hộp cảnh báo M3. */
export interface CustomerDuplicate {
  id: number;
  fullName: string;
  identificationCard?: string | null;
  nationalityId: number;
  nationalityName: string;
  phone?: string | null;
  createdDate: string;
  matchType: number;
  matchTypeName: string;
  /** Trùng cả số giấy tờ và quốc tịch khi THÊM ⇒ không được «Vẫn tạo mới» (R-03-03-26). */
  isBlocking: boolean;
}

/** Số tham chiếu theo bảng (BE CustomerReferenceCountDTO). */
export interface CustomerReferenceCountDTO {
  tableName: string;
  count: number;
}

/** Một dòng đồng ý của hộp (BE CustomerConsentDTO). */
export interface CustomerConsent {
  channel: number;
  channelName: string;
  isAllowed: boolean;
  consentSource?: number | null;
  consentSourceName?: string | null;
  changedUser?: number | null;
  changedUserName?: string | null;
  changedDate?: string | null;
  /** BE: dòng chưa từng sửa (UpdatedDate trống). */
  isDefaultRow: boolean;
}

/** Dữ liệu hộp Đồng ý nhận thông báo (BE CustomerConsentSheetDTO). */
export interface CustomerConsentSheet {
  customerId: number;
  customerName: string;
  isReadOnly: boolean;
  readOnlyReason?: string | null;
  channels: CustomerConsent[];
}

/** Một nhóm nguồn khách của ô chọn ở hộp «Tạo đối tác từ khách» (GET Partner/SearchGroups). */
export interface CustomerPartnerGroupOption {
  id: number;
  code: string;
  name: string;
  displayName: string;
}

/** Một hạng khách của ô chọn / ô lọc «Hạng khách» (GET SearchGuestClasses — danh mục của MỘT khách sạn, kể cả hạng đã Ngừng sử dụng; A-97). */
export interface CustomerGuestClassOption {
  id: number;
  code: string;
  name: string;
  /** Hạng nổi bật (R-01-02-12) — màn này chưa dùng. */
  isHighlighted: boolean;
  /** false = đã Ngừng sử dụng: ẩn khỏi ô chọn mới, vẫn hiện ở ô lọc và hồ sơ đang gắn (R-01-02-7). */
  status: boolean;
}

/** Một đối tác trùng mềm (POST Partner/FindDuplicates) cho hộp cảnh báo đối tác. */
export interface CustomerPartnerDuplicate {
  id: number;
  code: string;
  name: string;
  taxCode?: string | null;
  phone?: string | null;
  matchName: boolean;
  matchTaxCode: boolean;
  matchPhone: boolean;
}

/** Phần dùng của đối tác vừa tạo (BE PartnerDTO): chỉ cần Id và Tên cho thông báo. */
export interface CustomerCreatedPartner {
  id: number;
  name: string;
}

// ── ĐỢT 2 (A-121): ẩn danh hoá F-03-05 · gộp F-03-07 · sao chép F-03-08 ─────────────────────────────────────────────
// Kiểu chép ĐÚNG tên thuộc tính của DTO / lệnh C# (camelCase) — test hợp đồng `customer-ops.test.mjs` so từng khoá.

/** Lý do ẩn danh hoá / gộp: 1–500 ký tự sau khi cắt (R-03-05-3, R-03-07-6 — `CustomerErasureRules.ReasonMaxLength`). */
export const CUSTOMER_REASON_MAX = 500;

/** Trần số khách MỘT lệnh ẩn danh hoá theo lô (`CustomerErasureRules.BatchMaxCustomers`, decisions #40). */
export const CUSTOMER_BATCH_MAX = 5000;

/** Cỡ trang của bảng khách đủ điều kiện (M8 trạng thái 1) và bảng kết quả lô (M8 trạng thái 3) — UI-03-05 «phân trang 50 / 100». */
export const CUSTOMER_BATCH_PAGE = 50;
export const CUSTOMER_BATCH_RESULT_PAGE = 100;

/** Số mã đặt phòng tối đa hiện trong hộp ẩn danh hoá (UI-03-05 M2 «tối đa 200, cuộn trong hộp»). */
export const CUSTOMER_GATE_ROWS_MAX = 200;

/** Số dòng của ô tìm hồ sơ còn lại ở hộp gộp (SearchPaged excludeReadOnly — decisions #44). */
export const CUSTOMER_MERGE_SEARCH_SIZE = 20;

/** Cột bảng vướng GATE-11 ở hộp ẩn danh hoá / gộp (UI-03-05 M2, dev 2026-12-24 chốt review UX S1a: CHỈ Mức · Thông điệp — mã vướng và mã module nằm ở title của dòng, không lên chữ chính). */
export const CUSTOMER_GATE_COLUMNS = [
  { key: 'levelName', label: 'customer.ops.colLevel', width: '8rem' },
  { key: 'message', label: 'customer.ops.colMessage' },
];

/** Mức của một vướng GATE-11 (`ECustomerGateLevel`). */
export const CUSTOMER_GATE_LEVEL = { block: 1, warn: 2 } as const;

/** Kết quả Xem trước sao chép (`ECustomerCopyOutcome`). */
export const CUSTOMER_COPY_OUTCOME = { sourceMerged: 1, sourceAnonymized: 2, alreadyExists: 3, duplicateWarning: 4, valid: 5 } as const;

/** Kết quả ghi một dòng sao chép (`ECustomerCopyResult`). */
export const CUSTOMER_COPY_RESULT = { copied: 1, skipped: 2, error: 3 } as const;

/** Kết quả một dòng lô (`EBatchItemResult`). */
export const CUSTOMER_BATCH_RESULT = { notProcessed: 0, processed: 1, skipped: 2, error: 3 } as const;

/** Một vướng của GATE-11 (BE CustomerGateIssueDTO). `source` = mã module (MOD-03 · MOD-13 …) — chỉ để hiện ở title / tên đọc được (`gateSourceKey`), không lên chữ chính. */
export interface CustomerGateIssue {
  customerId: number;
  source: string;
  code: string;
  message: string;
  level: number;
  levelName: string;
}

/** Kết quả «Kiểm tra điều kiện» (BE CustomerGateResultDTO). `truncatedSources` = module đã cắt danh sách (cờ «có thể chưa đủ»). */
export interface CustomerGateResult {
  operation: number;
  issues: CustomerGateIssue[];
  hasBlocking: boolean;
  truncatedSources: string[];
}

/** Phản hồi ẩn danh hoá một khách (BE CustomerAnonymizeResultDTO). */
export interface CustomerAnonymizeResult {
  customerId: number;
  issues: CustomerGateIssue[];
  truncatedSources: string[];
  isDuplicate: boolean;
  resultCode: string;
}

/** Một khách đủ điều kiện của lô (BE CustomerAnonymizeCandidateDTO). */
export interface CustomerAnonymizeCandidate {
  id: number;
  fullName: string;
  identificationCard?: string | null;
  phone?: string | null;
  email?: string | null;
  createdDate: string;
  warningCount: number;
}

/** Một lần quét «Lập danh sách» (BE CustomerAnonymizeCandidatePageDTO). */
export interface CustomerAnonymizeCandidatePage {
  snapshotMaxId: number;
  lastId: number;
  scannedCount: number;
  totalCount: number;
  isFinished: boolean;
  rows: CustomerAnonymizeCandidate[];
}

/** Một dòng kết quả lô (BE CustomerAnonymizeBatchItemDTO) — CHỈ mã khách, không họ tên (đã ẩn danh). */
export interface CustomerAnonymizeBatchItem {
  batchId: number;
  batchRequestId: string;
  batchStatus: number;
  itemNo: number;
  customerId: number;
  result: number;
  resultName: string;
  resultCode?: string | null;
}

/** Kết quả lệnh lô / thử lại (BE CustomerAnonymizeBatchResultDTO). */
export interface CustomerAnonymizeBatchResult {
  requestId: string;
  items: CustomerAnonymizeBatchItem[];
  processedCount: number;
  skippedCount: number;
  errorCount: number;
  /** A-129 mục 6: có lô đang được một lần chạy khác giữ — bảng là kết quả hiện có. */
  runningElsewhere: boolean;
  isDuplicate: boolean;
  resultCode: string;
}

/** Phản hồi gộp (BE CustomerMergeResultDTO). */
export interface CustomerMergeResult {
  keepCustomerId: number;
  mergedCustomerId: number;
  issues: CustomerGateIssue[];
  truncatedSources: string[];
  isDuplicate: boolean;
  resultCode: string;
}

/** Một dòng Xem trước sao chép (BE CustomerCopyPreviewRowDTO). */
export interface CustomerCopyPreviewRow {
  sourceCustomerId: number;
  fullName: string;
  identificationCard?: string | null;
  nationalityName: string;
  outcome: number;
  outcomeName: string;
  existingCustomerId?: number | null;
  duplicates: CustomerDuplicate[];
}

/** Xem trước sao chép (BE CustomerCopyPreviewDTO); `limit` = CF-11 của khách sạn đích. */
export interface CustomerCopyPreview {
  sourceHotelId: number;
  sourceHotelName: string;
  targetHotelId: number;
  targetHotelName: string;
  limit: number;
  rows: CustomerCopyPreviewRow[];
}

/** Một dòng kết quả sao chép (BE CustomerCopyResultRowDTO). */
export interface CustomerCopyResultRow {
  sourceCustomerId: number;
  fullName: string;
  identificationCard?: string | null;
  result: number;
  resultName: string;
  code?: string | null;
  targetCustomerId?: number | null;
}

/** Kết quả sao chép (BE CustomerCopyResultDTO). */
export interface CustomerCopyResult {
  sourceHotelId: number;
  rows: CustomerCopyResultRow[];
  copiedCount: number;
  skippedCount: number;
  errorCount: number;
  isDuplicate: boolean;
  resultCode: string;
}
