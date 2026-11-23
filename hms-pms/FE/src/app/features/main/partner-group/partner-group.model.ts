// partner-group.model.ts — kiểu dữ liệu + hằng của module PartnerGroup (Nhóm đối tác; api.yaml / model.yaml / screens.yaml). Tên phẳng khớp BE (PartnerGroupDTO, CreatePartnerGroupCommand, EditPartnerGroupCommand).
// THEO KHÁCH SẠN (H1, A-83): lệnh GHI KHÔNG quyết khách sạn — `hotelId` ở lệnh chỉ là khách sạn màn ĐANG XEM (đối chiếu; khác khách sạn của vai trò ⇒ 403, A-88); máy chủ gán HotelId từ vai trò.

/** Cỡ trang MẶC ĐỊNH của danh sách = 50 (R-03-01-20; model.yaml root.listStandard.pageSize.default). BE tự ép 50 khi không gửi và cắt ở 100; màn đọc hằng này ở accessor `defaultPageSize`. */
export const PARTNER_GROUP_PAGE_SIZE = 50;

/** API của ô lọc Khách sạn (`find: select-api`, GET `?key=`, tối đa 10 mục `{ id, displayName }`; BE `SearchHotels`, quyền Index — R-03-01-2). Tham số lọc gửi lên BE = `hotelId`. */
export const PARTNER_GROUP_HOTEL_FILTER_API = 'api/main/PartnerGroup/SearchHotels';

/** Tên tham số lọc của ô Khách sạn (khớp `PartnerGroupSearchPagedCommand.HotelId`). */
export const PARTNER_GROUP_HOTEL_PARAM = 'hotelId';

/** Tham chiếu tối thiểu tới người tạo / người sửa (MinApplicationUserDTO của BE — chỉ Id + tên hiển thị + ảnh). */
export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

export class PartnerGroupDTO {
  id: number;
  hotelId: number;
  hotelName: string;
  code: string;
  name: string;
  status: boolean;
  isOta: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

export class PartnerGroupCommand {
  id?: number;
  /** Khách sạn màn đang XEM (chỉ để đối chiếu ở máy chủ — A-88); bỏ trống = khách sạn của vai trò. KHÔNG bao giờ quyết nơi ghi. */
  hotelId?: number | null;
  code?: string;
  name?: string;
  /** Nhóm OTA — mặc định false khi Thêm (R-03-01-16). */
  isOta: boolean = false;
  /** Trạng thái — mặc định bật khi Thêm (R-03-01-10). */
  status: boolean = true;

  /** Dựng lệnh ghi từ bản ghi đọc: có `dto` ⇒ sao chép mọi trường của DTO vào lệnh (hộp Sửa nạp sẵn dữ liệu); không truyền ⇒ lệnh trống (Thêm mới: không OTA, bật sẵn). */
  constructor(dto?: PartnerGroupDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Một khách sạn của ô lọc Khách sạn (BE PartnerGroupHotelOptionDTO): `isCurrent` = khách sạn của vai trò (mở khoá nút ghi). */
export interface PartnerGroupHotelOption {
  id: number;
  code: string;
  name: string;
  displayName: string;
  isCurrent: boolean;
}

/** Một dòng CountReferences: số bản ghi của MỘT bảng (Partner · Reservation · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn) đang trỏ tới nhóm; BE chỉ trả bảng có `count` > 0. */
export interface PartnerGroupReferenceCountDTO {
  tableName: string;
  count: number;
}

/** Một dòng CountReferencesBatch: tổng tham chiếu của MỘT dòng đã chọn (mọi trạng thái); BE chỉ trả dòng có `count` > 0. */
export interface PartnerGroupBatchReferenceCountDTO {
  id: number;
  code: string;
  name: string;
  count: number;
}
