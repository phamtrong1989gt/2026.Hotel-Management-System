// hotel.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/Hotel (api.yaml · model.yaml · screens.yaml). Module Hotel = entity gốc Hotel (S1: moduleName Main, route api/main/Hotel) ⇒ kiểu theo ENTITY (HotelDTO …).
// Vai trò TÁCH BẠCH: HotelDTO (đọc, khớp HotelDTO của BE) · HotelCommand (khung form chung của hộp Thêm / Sửa — thuộc tính = ô của form; KHÔNG gửi thẳng) · CreateHotelPayload / EditHotelPayload
// (lệnh THẬT gửi lên: CreateHotelCommand / EditHotelCommand — api.yaml commands, Sửa là PUT thay TOÀN PHẦN nên gửi đủ mọi trường) · HotelChannelSyncPayload (HotelChannelSyncCommand, action ChannelSync riêng)
// · HotelReferenceCountDTO (CountReferences, M5) · HotelDepartmentOptionDTO (SearchDepartments, ô «Đơn vị / Mã») · HotelDefaultRateOptionsDTO (GetDefaultRateOptions, hai ô mức mặc định).
// Không enum: Status là bit thật (model.yaml enums: []). Kiểu lô / xuất (BatchActionRequest, BulkResult) lấy từ `@core/models/*` — KHÔNG khai lại.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-02-01-51; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100; màn đọc hằng này ở accessor `defaultPageSize`. */
export const HOTEL_PAGE_SIZE = 50;

/** Giờ chuẩn chỉ nhận dạng HH:mm từ 00:00 đến 23:59 (model.yaml SettingCheckInTime / SettingCheckOutTime.pattern; R-02-01-10). Kiểm trên giá trị ĐÃ cắt khoảng trắng. */
export const HOTEL_TIME_PATTERN = /^([01][0-9]|2[0-3]):[0-5][0-9]$/;

/** Số ngày lùi tối đa của «Ngày hệ thống bắt đầu» mà KHÔNG bị cảnh báo mềm (R-02-01-29) — chỉ để chú thích; máy chủ mới là nơi kiểm. */
export const HOTEL_BACKDATE_SILENT_DAYS = 31;

/** Mã khoá lỗi ở phong bì BE cho hai cờ xác nhận (api.yaml CreateHotel / Edit): `Field` = tên cờ, `Message` = danh sách (mỗi dòng một cảnh báo / bảng — số bản ghi). */
export const HOTEL_FIELD_CONFIRM_WARNINGS = 'ConfirmWarnings';
export const HOTEL_FIELD_CONFIRM_DEACTIVATE = 'ConfirmDeactivate';

/** Mã lỗi máy chủ ở header `X-Error-Code` khi vai trò thuộc đơn vị CHƯA gán khách sạn (BE HotelScopeErrorCodes.NotAssigned; GAP G10 của GetDefaultRateOptions). */
export const HOTEL_ERR_NOT_ASSIGNED = 'HOTEL_NOT_ASSIGNED';

/** Mức thuế phí mặc định của khách sạn MỚI do máy chủ đặt (K77, R-02-01-31): hiện khoá ở hộp Thêm cho giống hộp Sửa; KHÔNG nằm trong CreateHotelCommand. */
export const HOTEL_NEW_DEFAULT_SERVICE_CHARGE = 5;
export const HOTEL_NEW_DEFAULT_TAX_RATE = 10;

/** Giá trị mặc định của các ô hiện sẵn khi Thêm (model.yaml default; R-02-01-13…21). */
export const HOTEL_DEFAULTS = {
  minutesBlock: 10,
  maxRoomsPerReservation: 100,
  batchChunkSize: 50,
  gateCheckTimeoutSeconds: 15,
  guestImportFileRetentionHours: 24,
  cleaningBufferMinutes: 0,
  resetHousekeepingOnDayClose: true,
  compensationRequiresComplaint: false,
  reopenDayWithinHours: 0,
  gateRunTimeoutSeconds: 60,
  dataScanMaxDays: 31,
  checkInUndoWithinMinutes: 15,
} as const;

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả) ──────────────────────────────────────────
// Ngày khai `Date` (giá trị chạy thật là chuỗi ISO — chỉ hiển thị qua g-cell / pipe `date`).
export class HotelDTO {
  id: number;
  code: string;
  departmentMappingId: number;
  name: string;
  taxCode: string;
  address?: string | null;
  phone?: string | null;
  email?: string | null;
  fax?: string | null;
  companyName?: string | null;
  companyReportTitle1?: string | null;
  companyReportTitle2?: string | null;
  logo?: string | null;
  /** Ảnh logo nhúng `data:image/png|jpeg;base64,…` (R-02-01-9, decisions #29): CHỈ có ở GetById / phản hồi Thêm · Sửa · ChannelSync — danh sách KHÔNG mang ảnh. */
  logoImage?: string | null;
  settingCheckInTime: string;
  settingCheckOutTime: string;
  minutesBlock: number;
  maxRoomsPerReservation: number;
  batchChunkSize: number;
  gateCheckTimeoutSeconds: number;
  guestImportFileRetentionHours: number;
  overbookingLimit?: number | null;
  cleaningBufferMinutes: number;
  resetHousekeepingOnDayClose: boolean;
  compensationRequiresComplaint?: boolean | null;
  reopenDayWithinHours?: number | null;
  gateRunTimeoutSeconds?: number | null;
  dataScanMaxDays?: number | null;
  checkInUndoWithinMinutes?: number | null;
  bookingTerms?: string | null;
  reservationRetentionYears?: number | null;
  channelSyncEnabled?: boolean | null;
  channelSyncChangedAt?: Date | null;
  defaultServiceCharge?: number | null;
  defaultTaxRate?: number | null;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

// ─── Command của FORM (ô của hộp Thêm / Sửa — KHÔNG gửi thẳng; lệnh thật dựng ở hộp từ giá trị form) ──────────────────────────
// Trường bắt buộc có giá trị đầu; trường tuỳ chọn để trống = null. `initialBusinessDate` chỉ dùng ở chế độ Thêm (R-02-01-27).
export class HotelCommand {
  id?: number;
  code?: string | null;
  name?: string | null;
  taxCode?: string | null;
  address?: string | null;
  phone?: string | null;
  email?: string | null;
  fax?: string | null;
  status?: boolean;
  companyName?: string | null;
  companyReportTitle1?: string | null;
  companyReportTitle2?: string | null;
  logo?: string | null;
  /** Ảnh logo nhúng `data:image/png|jpeg;base64,…` (R-02-01-9, decisions #29): CHỈ có ở GetById / phản hồi Thêm · Sửa · ChannelSync — danh sách KHÔNG mang ảnh. */
  logoImage?: string | null;
  settingCheckInTime?: string | null;
  settingCheckOutTime?: string | null;
  minutesBlock?: number | null;
  initialBusinessDate?: Date | null;
  maxRoomsPerReservation?: number | null;
  batchChunkSize?: number | null;
  gateCheckTimeoutSeconds?: number | null;
  guestImportFileRetentionHours?: number | null;
  overbookingLimit?: number | null;
  cleaningBufferMinutes?: number | null;
  resetHousekeepingOnDayClose?: boolean | null;
  compensationRequiresComplaint?: boolean | null;
  reopenDayWithinHours?: number | null;
  gateRunTimeoutSeconds?: number | null;
  dataScanMaxDays?: number | null;
  checkInUndoWithinMinutes?: number | null;
  bookingTerms?: string | null;
  reservationRetentionYears?: number | null;
  defaultServiceCharge?: number | null;
  defaultTaxRate?: number | null;

  /** Dựng lệnh form từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới). */
  constructor(dto?: HotelDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

// ─── Giá trị thô của form (`form.getRawValue()`) — đầu vào của các hàm dựng lệnh ở hotel-payload.util.ts ─────────────────────────────────
/** Giá trị một ô số của form: số, chuỗi (ô số có thể ra chuỗi rỗng khi xoá trắng) hoặc trống. */
export type FormNumber = number | string | null | undefined;

/** Giá trị thô của form hộp Thêm / Sửa (mọi ô, kể cả ô vô hiệu — `getRawValue`): kiểu LỎNG vì ô có thể trống / chuỗi; hàm dựng lệnh chuẩn hoá thành kiểu đúng của lệnh. */
export interface HotelFormValue {
  id?: FormNumber;
  code?: string | null;
  name?: string | null;
  taxCode?: string | null;
  phone?: string | null;
  email?: string | null;
  fax?: string | null;
  address?: string | null;
  status?: boolean | null;
  companyName?: string | null;
  companyReportTitle1?: string | null;
  companyReportTitle2?: string | null;
  logo?: string | null;
  /** Ảnh logo nhúng `data:image/png|jpeg;base64,…` (R-02-01-9, decisions #29): CHỈ có ở GetById / phản hồi Thêm · Sửa · ChannelSync — danh sách KHÔNG mang ảnh. */
  logoImage?: string | null;
  settingCheckInTime?: string | null;
  settingCheckOutTime?: string | null;
  minutesBlock?: FormNumber;
  /** Ô ngày của form: `Date` (chế độ form của ct-date); chuỗi ngày được chấp nhận nhưng chỉ là phòng thủ. */
  initialBusinessDate?: Date | string | null;
  maxRoomsPerReservation?: FormNumber;
  batchChunkSize?: FormNumber;
  gateCheckTimeoutSeconds?: FormNumber;
  guestImportFileRetentionHours?: FormNumber;
  overbookingLimit?: FormNumber;
  cleaningBufferMinutes?: FormNumber;
  resetHousekeepingOnDayClose?: boolean | null;
  compensationRequiresComplaint?: boolean | null;
  reopenDayWithinHours?: FormNumber;
  gateRunTimeoutSeconds?: FormNumber;
  dataScanMaxDays?: FormNumber;
  checkInUndoWithinMinutes?: FormNumber;
  bookingTerms?: string | null;
  reservationRetentionYears?: FormNumber;
  defaultServiceCharge?: FormNumber;
  defaultTaxRate?: FormNumber;
}

// ─── Lệnh THẬT gửi lên (api.yaml `commands:`) ───────────────────────────────────────────────────────────────────────────────
/** Các trường chung của lệnh Thêm / Sửa (api.yaml commands: CreateHotelCommand ∩ EditHotelCommand). Chuỗi tuỳ chọn trống gửi null; số tuỳ chọn trống gửi null (máy chủ lưu mặc định, R-02-01-13). */
export interface HotelPayloadBase {
  code: string;
  name: string;
  taxCode: string;
  address: string | null;
  phone: string | null;
  email: string | null;
  fax: string | null;
  companyName: string | null;
  companyReportTitle1: string | null;
  companyReportTitle2: string | null;
  logo: string | null;
  /** Ảnh logo nhúng (null = không logo); Sửa là PUT toàn phần nên trống = XOÁ logo. */
  logoImage: string | null;
  settingCheckInTime: string;
  settingCheckOutTime: string;
  /** Bắt buộc ở cả hai lệnh (CreateHotelCommand `int`, EditHotelCommand `[Required] int?` — R-02-01-12): giao diện luôn gửi số, không bao giờ null. */
  minutesBlock: number;
  maxRoomsPerReservation: number | null;
  batchChunkSize: number | null;
  gateCheckTimeoutSeconds: number | null;
  guestImportFileRetentionHours: number | null;
  overbookingLimit: number | null;
  cleaningBufferMinutes: number | null;
  resetHousekeepingOnDayClose: boolean | null;
  compensationRequiresComplaint: boolean | null;
  reopenDayWithinHours: number | null;
  gateRunTimeoutSeconds: number | null;
  dataScanMaxDays: number | null;
  checkInUndoWithinMinutes: number | null;
  bookingTerms: string | null;
  reservationRetentionYears: number | null;
  /** Cờ xác nhận CẢNH BÁO MỀM (R-02-01-53): false ở lần gửi đầu; «Vẫn lưu» gửi lại với true. */
  confirmWarnings: boolean;
}

/** CreateHotelCommand (K77): KHÔNG nhận Status / DefaultServiceCharge / DefaultTaxRate / ChannelSync* (máy chủ đặt); thêm ngày hệ thống bắt đầu (chuỗi `yyyy-MM-dd`, phần ngày theo UTC+7). */
export interface CreateHotelPayload extends HotelPayloadBase {
  initialBusinessDate: string;
}

/** EditHotelCommand (PUT thay TOÀN PHẦN): luôn gửi đủ — kể cả công tắc / số có mặc định; KHÔNG InitialBusinessDate, KHÔNG ChannelSync*. `status` là `bool?` ở máy chủ nhưng giao diện luôn gửi giá trị thật. */
export interface EditHotelPayload extends HotelPayloadBase {
  id: number;
  status: boolean;
  defaultServiceCharge: number | null;
  defaultTaxRate: number | null;
  /** Cờ xác nhận NGỪNG SỬ DỤNG khi còn bản ghi tham chiếu (M5, R-02-01-37, 53). */
  confirmDeactivate: boolean;
  /** CF-27 — BẮT BUỘC ở lệnh Sửa (BE `[Required]`, A-142): form đổ từ bản ghi nên là true / false; ô thiếu ⇒ null tường minh (máy chủ từ chối — lessons #13, KHÔNG tự gán Bật). */
  resetHousekeepingOnDayClose: boolean | null;
  /** Mốc khoá lạc quan (A-142): `UpdatedDate ?? CreatedDate` của bản ghi lúc mở hộp — nơi gọi truyền `editStamp(dto)` (`features/shared/catalog-edit-stamp.util.ts`) vào `buildEditPayload`; lệch ⇒ ERR-STATE. */
  expectedUpdatedDate: string | null;
}

/** HotelChannelSyncCommand (action ChannelSync, M6): bật / tắt kết nối kênh bán kèm lý do 1–500 ký tự (R-02-01-41). */
export interface HotelChannelSyncPayload {
  id: number;
  channelSyncEnabled: boolean;
  channelSyncReason: string;
  /** Mốc khoá lạc quan (A-142, A-143): `editStamp(dto)` của bản hộp Sửa đang hiện; lệch ⇒ ERR-STATE kèm Field ⇒ nạp lại, không ghi. */
  expectedUpdatedDate: string | null;
}

// ─── DTO phụ (api.yaml dtoVariants) ──────────────────────────────────────────────────────────────────────────────────────────
/** Một dòng kết quả CountReferences: số bản ghi của MỘT bảng đang trỏ tới khách sạn (DC-12, R-02-01-37). BE chỉ trả bảng có `count` > 0; danh sách rỗng = không còn tham chiếu. */
export interface HotelReferenceCountDTO {
  tableName: string;
  count: number;
}

/** Một đơn vị chọn được cho ô «Đơn vị / Mã»: `code` là giá trị ô (lệnh mang Code), `name` điền sẵn Tên khách sạn, `departmentId` chỉ để đối chiếu. */
export interface HotelDepartmentOptionDTO {
  code: string;
  name: string;
  departmentId: number;
}

/** Một mức thuế / phí đang Sử dụng của TaxAndServiceCharge (mục của ô chọn «Phí dịch vụ mặc định» / «Thuế mặc định»). */
export interface HotelRateOptionDTO {
  id: number;
  percentage: number;
}

/** Hai danh sách mức mặc định chọn được của MỘT khách sạn: ServiceCharges (Type ServiceCharge) và TaxRates (Type Tax, chỉ 0 / 5 / 8 / 10). */
export interface HotelDefaultRateOptionsDTO {
  serviceCharges: HotelRateOptionDTO[];
  taxRates: HotelRateOptionDTO[];
}

/** Mục hiển thị của ô chọn mức mặc định: `value` là PHẦN TRĂM (giá trị lưu ở Hotel.DefaultServiceCharge / DefaultTaxRate), `name` là chữ «5%». */
export interface HotelRateSelectItem {
  value: number;
  name: string;
}

/**
 * Mã của tám nhóm ô của hộp khách sạn (ui-design UI-02-01-14, -15): MÃ phần của `g-section-accordion` (= `GSectionDef.id` = khoá `gSection` của mẫu thân = `data-g-section` của thẻ) và để tìm thẻ chứa ô lỗi.
 * Thứ tự = thứ tự đọc = thứ tự Tab: Thông tin khách sạn · Liên hệ và địa chỉ · Công ty và báo cáo · Giờ chuẩn (kèm ngày hệ thống ở hộp Thêm) · Tham số vận hành · Kết nối kênh bán · Thuế và phí dịch vụ mặc định ·
 * Thiết lập tiếp theo (CHỈ hộp Sửa, khách sạn đang Sử dụng).
 */
export const HOTEL_SECTION_IDS = [
  'hotel-sec-info', 'hotel-sec-contact', 'hotel-sec-company', 'hotel-sec-hours',
  'hotel-sec-params', 'hotel-sec-channel', 'hotel-sec-rates', 'hotel-sec-next',
] as const;
