// customer.model.ts — kiểu dữ liệu và hằng của module Khách hàng (F-03-03, F-03-04). Khoá = tên thuộc tính C# viết camelCase (BE trả JSON camelCase; enum trả SỐ).
// Dữ liệu CÁ NHÂN: không ghi giá trị của các kiểu này vào console / storage trình duyệt / URL trang (R-03-03-61, dev chốt lượt sinh 2026-11-26).

/** Cỡ trang mặc định của danh sách (R-03-03-43); BE kẹp tối đa 100. */
export const CUSTOMER_PAGE_SIZE = 50;

/** URL ô lọc cột Khách sạn (tương đối — `g-cell-find` tự ghép `serverAPI`). */
export const CUSTOMER_HOTEL_FILTER_API = 'api/main/Customer/SearchHotels';

/** URL ô lọc cột Nhân viên chăm sóc (tương đối — `g-cell-find` tự ghép `serverAPI`). */
export const CUSTOMER_CARE_STAFF_FILTER_API = 'api/main/Customer/SearchCareStaff';

/** Tham số lọc của ô Khách sạn (khách sạn đang XEM — đọc chéo chỉ đọc, R-03-03-4/5). */
export const CUSTOMER_HOTEL_PARAM = 'hotelId';

/** Thời gian chờ sau lần gõ cuối của ô tìm nhanh trước khi tìm (R-03-03-43). */
export const CUSTOMER_NAME_SEARCH_DELAY_MS = 500;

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

/** Giá trị enum `ECustomerDuplicateType` của BE. */
export const CUSTOMER_DUPLICATE_TYPE = { idAndNationality: 0, idOtherNationality: 1, phone: 2 } as const;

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

/** Một khách sạn của ô lọc Khách sạn (BE CustomerHotelOptionDTO): `isCurrent` = khách sạn của vai trò. */
export interface CustomerHotelOption {
  id: number;
  code: string;
  name: string;
  displayName: string;
  isCurrent: boolean;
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
