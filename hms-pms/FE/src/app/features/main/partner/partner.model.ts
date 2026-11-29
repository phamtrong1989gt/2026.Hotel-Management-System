// partner.model.ts — kiểu dữ liệu + hằng của module Partner (Đối tác; F-03-02; api.yaml / model.yaml / screens.yaml). Tên phẳng khớp BE (PartnerDTO, CreatePartnerCommand, EditPartnerCommand, các DTO phụ).
// THEO KHÁCH SẠN (H1, A-83): lệnh GHI KHÔNG quyết khách sạn — `hotelId` ở lệnh chỉ là khách sạn màn ĐANG XEM (đối chiếu; khác khách sạn của vai trò ⇒ 403); máy chủ gán HotelId từ vai trò (R-03-02-1).
// Đợt này KHÔNG có tra cứu mã số thuế (R-03-02-36): không kiểu, không lời gọi.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50, tối đa 100 (F-03-02 luồng Xem bước 1, 2). BE tự ép 50 khi không gửi và cắt ở 100; màn đọc hằng này ở accessor `defaultPageSize`. */
export const PARTNER_PAGE_SIZE = 50;

/** API của ô lọc Khách sạn (`find: select-api`, GET `?key=`, tối đa 10 mục `{ id, displayName }`; BE `SearchHotels`, quyền Index — R-03-02-2). */
export const PARTNER_HOTEL_FILTER_API = 'api/main/Partner/SearchHotels';

/** Tên tham số lọc của ô Khách sạn (khớp `PartnerSearchPagedCommand.HotelId`). */
export const PARTNER_HOTEL_PARAM = 'hotelId';

/** Mã của đối tác mặc định «Khách lẻ» (R-03-02-22; BE `PartnerRules.DefaultCode`) — giao diện chỉ dùng để bỏ cảnh báo thiếu MST / Địa chỉ khi đang thêm đúng đối tác mặc định. */
export const PARTNER_DEFAULT_CODE = 'KHACH_LE';

/** Độ dài tối đa từng ô (R-03-02-4/6/11; khớp `CreatePartnerCommand` / `EditPartnerCommand`). */
export const PARTNER_MAX_LENGTH = { code: 50, name: 200, taxCode: 20, phone: 20, email: 100, address: 200 } as const;

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

export class PartnerDTO {
  id: number;
  hotelId: number;
  hotelName: string;
  partnerGroupId: number;
  partnerGroupName: string;
  code: string;
  name: string;
  taxCode?: string | null;
  phone?: string | null;
  email?: string | null;
  /** Email ĐANG LƯU sai dạng (dữ liệu cũ — R-03-02-12) ⇒ hộp Sửa hiện cảnh báo, lưu được khi không đổi. */
  emailInvalid: boolean;
  address?: string | null;
  isDefault: boolean;
  status: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
  /** CHỈ ở FE: chữ nhãn «Mặc định» cạnh Tên (UI-03-02-5) — gắn sau khi tải lưới (`withDefaultTag`); BE không trả. */
  defaultTag?: string;
}

export class PartnerCommand {
  id?: number;
  /** Khách sạn màn đang XEM (chỉ để đối chiếu ở máy chủ); bỏ trống = khách sạn của vai trò. KHÔNG bao giờ quyết nơi ghi. */
  hotelId?: number | null;
  partnerGroupId?: number | null;
  code?: string;
  name?: string;
  taxCode?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  /** Trạng thái — mặc định bật khi Thêm (R-03-02-18). */
  status: boolean = true;
  /** true CHỈ sau khi người dùng bấm «Vẫn tạo mới» / «Vẫn lưu» ở hộp cảnh báo trùng (R-03-02-9/10). */
  confirmWarnings?: boolean;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới: bật sẵn). */
  constructor(dto?: PartnerDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một khách sạn của ô lọc Khách sạn (BE PartnerHotelOptionDTO): `isCurrent` = khách sạn của vai trò (mở khoá nút ghi). */
export interface PartnerHotelOption {
  id: number;
  code: string;
  name: string;
  displayName: string;
  isCurrent: boolean;
}

/** Một nhóm nguồn khách của ô chọn (BE PartnerSourceGroupOptionDTO). */
export interface PartnerGroupOption {
  id: number;
  code: string;
  name: string;
  displayName: string;
}

/** Khách sạn đang xem đã có đối tác mặc định chưa (BE PartnerDefaultStatusDTO — dải cảnh báo R-03-02-27). */
export interface PartnerDefaultStatus {
  hotelId: number;
  hasDefault: boolean;
}

/** Một đối tác trùng mềm (BE PartnerDuplicateDTO — hộp M4, R-03-02-9): cờ `match*` cho biết cột nào trùng. */
export interface PartnerDuplicate {
  id: number;
  code: string;
  name: string;
  taxCode?: string | null;
  phone?: string | null;
  createdDate: string;
  matchName: boolean;
  matchTaxCode: boolean;
  matchPhone: boolean;
}

/** Số bản ghi đang tham chiếu một đối tác theo từng bảng (BE PartnerReferenceCountDTO — DC-12). */
export interface PartnerReferenceCountDTO {
  tableName: string;
  count: number;
}

/** Số tham chiếu của TỪNG dòng đã chọn (BE PartnerBatchReferenceCountDTO — hộp đếm trước của «Xoá hàng loạt»). */
export interface PartnerBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
}
