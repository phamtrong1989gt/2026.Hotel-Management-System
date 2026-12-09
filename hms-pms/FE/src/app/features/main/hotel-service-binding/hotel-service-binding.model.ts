// hotel-service-binding.model.ts — gen bởi fe-developer (gradus-native) từ _contracts/modules/HotelServiceBinding (api.yaml · screens.yaml · PRD) + F-02-12 «Dev chốt 2026-11-22» (màn riêng route `hotel-service-binding`, ô lọc Khách sạn — A-88, KHÔNG Excel).
// Vai trò TÁCH BẠCH: HotelServiceBindingDTO (đọc, một dòng của bảng SÁU mã cố định — KHÔNG có `id`: khoá là `bindingCode` trong khách sạn) · HotelServiceBindingCommand (khung dữ liệu của hộp Gán / Đổi) · SaveHotelServiceBindingPayload
// (thân GỬI của SaveBinding, dựng bằng hàm thuần ở hotel-service-binding.util.ts) · HotelOptionDTO (SearchHotels — ô lọc / ô Khách sạn) · EligibleServiceOptionDTO (SearchEligibleServices — ô Dịch vụ + khối xem trước Giá · Thuế · Phí · IsNET).
// Tệp THUẦN (không import Angular) — nạp được vào `node --test` (scripts/tests/hotel-service-binding.util.test.mjs).

/** BẢY mã cấu hình CỐ ĐỊNH, đúng thứ tự dòng của bảng (R-02-12-2, R-02-12-19): mã mới chỉ thêm ở CUỐI, không đổi tên, không bỏ mã cũ. DEPOSIT thêm 2026-12-03 (dev — dịch vụ chọn sẵn «Phương thức cọc» của form Tạo đơn; luật dịch vụ riêng R-02-12-20). */
export const BINDING_CODES = ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION', 'DEPOSIT'] as const;

/** Mã dùng luật dịch vụ của dịch vụ THANH TOÁN (loại Payment + PaymentKind Deposit — R-02-12-20) thay cho Revenue + RequireRoom (R-02-12-4). */
export const BINDING_PAYMENT_CODES: readonly BindingCode[] = ['DEPOSIT'];
export type BindingCode = (typeof BINDING_CODES)[number];

/** Mã DUY NHẤT mà kiểm tra sẵn sàng của khách sạn đòi phải có dịch vụ gán (R-02-12-11; F-02-14) — dòng chưa gán mã này hiện thêm nhãn «Bắt buộc để qua kiểm tra sẵn sàng». */
export const BINDING_REQUIRED_CODE: BindingCode = 'ROOM_DAY';

/** Địa chỉ TƯƠNG ĐỐI của danh sách khách sạn ĐƯỢC PHÉP (g-cell-find / ô chọn ghép `serverAPI`): do MÁY CHỦ trả theo quyền (A-88; hiện CHỈ khách sạn của vai trò — H1 / A-83, Q-75 mở). */
export const BINDING_HOTEL_SEARCH_API = 'api/main/HotelServiceBinding/SearchHotels';

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

// ─── DTO (đọc — mọi trường BE trả; HotelServiceBindingDTO) ──────────────────────────────────────────────────
// Dòng CHƯA gán: `serviceId` null, `isAssigned` false. Sáu trường `meaning` · `consequence` · `unassignedLabel` · `requiredLabel` · `taxRateText` · `serviceChargeText` (hai trường cuối: Thuế / Phí theo định dạng Việt Nam «10,5») là chuỗi PHẲNG do màn gắn sau mỗi lần tải lưới (`withBindingTexts`) — BE KHÔNG trả
// (cột «Ý nghĩa» / hậu quả là chữ của FE qua i18n; DTO chỉ mang `bindingCode` — screens.yaml).
export class HotelServiceBindingDTO {
  bindingCode: string;
  serviceId?: number | null;
  serviceCode: string;
  serviceName: string;
  price?: number | null;
  taxRate?: number | null;
  serviceCharge?: number | null;
  isNET?: boolean | null;
  isAssigned: boolean;
  createdDate?: Date | null;
  updatedDate?: Date | null;
  meaning?: string;
  consequence?: string;
  unassignedLabel?: string;
  requiredLabel?: string;
  taxRateText?: string;
  serviceChargeText?: string;
}

/** Một khách sạn ĐƯỢC PHÉP của người dùng (HotelServiceBindingHotelOptionDTO): `displayName` = «Mã - Tên»; `isCurrent` = khách sạn của vai trò đang dùng. */
export interface HotelOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
  isCurrent: boolean;
}

/** Một dịch vụ ĐỦ ĐIỀU KIỆN gán cho một mã (HotelServiceBindingServiceOptionDTO; R-02-12-10): kèm Giá · Thuế · Phí · IsNET để xem trước (R-02-12-13). */
export interface EligibleServiceOptionDTO {
  id: number;
  code: string;
  name: string;
  displayName: string;
  serviceTypeName: string;
  price: number;
  taxRate: number;
  serviceCharge: number;
  isNET: boolean;
}

// ─── Command (khung dữ liệu của hộp Gán / Đổi) ──────────────────────────────────────────────────────────────
export class HotelServiceBindingCommand {
  hotelId?: number | null;
  bindingCode?: string;
  serviceId?: number | null;

  /** Dựng lệnh từ dòng đang Gán / Đổi: có `dto` ⇒ chép `bindingCode` + `serviceId` (Đổi nạp sẵn dịch vụ đang gán); không truyền ⇒ lệnh trống. */
  constructor(dto?: HotelServiceBindingDTO) {
    if (dto) { this.bindingCode = dto.bindingCode; this.serviceId = dto.serviceId ?? null; }
  }
}

/** Thân GỬI của SaveBinding (SaveHotelServiceBindingCommand): `hotelId` chỉ là LỰA CHỌN (A-88) — máy chủ kiểm thuộc tập khách sạn được phép, khác ⇒ 403; thiếu `bindingCode` / `serviceId` ⇒ máy chủ báo REQUIRED. */
export interface SaveHotelServiceBindingPayload {
  hotelId: number | null;
  bindingCode: string;
  serviceId: number | null;
  /** Dịch vụ ĐANG THẤY ở dòng lúc mở hộp (null = «Chưa gán») — máy chủ so với dịch vụ đang gán, lệch ⇒ ERR-STATE (A-142, decisions #5). */
  expectedServiceId: number | null;
}

/** Tham số query của DeleteBinding: khách sạn (lựa chọn, A-88) + dịch vụ ĐANG THẤY ở dòng (bắt buộc; lệch ⇒ ERR-STATE — A-142). Khoá trống bị bỏ khỏi query. */
export type DeleteHotelServiceBindingParams = {
  hotelId?: number;
  expectedServiceId?: number;
};
