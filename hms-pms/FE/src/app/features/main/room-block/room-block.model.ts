// room-block.model.ts — kiểu + hằng của module RoomBlock (#12, Khoá phòng; api.yaml / model.yaml / screens.yaml; F-02-06 + R-02-05-40 khoá hàng loạt). THEO KHÁCH SẠN (H1): KHÔNG có HotelId ở bất kỳ kiểu nào — khách sạn do máy chủ suy từ vai trò.
// Khoá CHỈ thêm và đóng (R-02-06-6): KHÔNG có lệnh Sửa / Xoá. Ba cột TÍNH RA (effectiveFrom · effectiveTo · isOverdue) do máy chủ tính (R-02-06-22 / 23) — FE chỉ hiện, KHÔNG tự suy.
// Ô ngày CHỈ là NGÀY (UI-02-06-4): lệnh gửi chuỗi `yyyy-MM-dd`; ngày hệ thống lấy từ GetSystemDate, KHÔNG dùng đồng hồ máy (R-02-06-4).
// Mọi lệnh có bool / enum LUÔN gửi ĐỦ trường (null tường minh khi trống — lessons #13): máy chủ khai kiểu «chưa chọn» + [Required] nên trường vắng bị từ chối đúng tên trường.

/** Cỡ trang MẶC ĐỊNH của danh sách khoá (model.yaml listStandard.pageSize.default = 50; máy chủ kẹp tối đa 100 — R-02-06-28). */
export const ROOM_BLOCK_PAGE_SIZE = 50;

/** Số phòng tối đa của MỘT lần khoá hàng loạt (R53.G — bằng cỡ trang tối đa; máy chủ từ chối lô lớn hơn). */
export const ROOM_BLOCK_BATCH_MAX = 100;

/** Lý do tối đa 500 ký tự (R-02-06-3; cột nvarchar(500)). */
export const ROOM_BLOCK_REASON_MAX = 500;

/** Mã ý định thao tác (RequestId) tối đa 64 ký tự (R-02-06-10; cột varchar(64)). */
export const ROOM_BLOCK_REQUEST_ID_MAX = 64;

/** Loại khoá (ERoomBlockType): OutOfOrder 0 = hỏng tạm thời (BẮT BUỘC có ngày cuối dự kiến) · OutOfService 1 = ngừng phục vụ dài hạn (KHÔNG có ngày cuối) — R-02-06-2 / 5. */
export const ROOM_BLOCK_TYPE = { OutOfOrder: 0, OutOfService: 1 } as const;

/** Trạng thái LỌC / CHIP (ERoomBlockState, không phải cột lưu): Open 0 = ActualEndDate trống · Closed 1 = đã đóng — R-02-06-28. */
export const ROOM_BLOCK_STATE = { Open: 0, Closed: 1 } as const;

/** Nhãn HIỂN THỊ của cột Trạng thái (do FE dẫn ra từ `state` + `isOverdue` của máy chủ): 0 Đang hiệu lực · 1 Đã đóng · 2 Quá hạn dự kiến (R-02-06-23 — nhãn, không phải giá trị riêng ở CSDL). */
export const ROOM_BLOCK_STATE_KIND = { Open: 0, Closed: 1, Overdue: 2 } as const;

/** Mã kết quả của lệnh Khoá / Gia hạn (RoomBlockSaveResultDTO.ResultCode): OK · ERR-DUP (gửi lại cùng RequestId đã Thành công ⇒ Status true, KHÔNG báo lỗi) · ERR-STATE (lỗi xung đột trạng thái ⇒ sinh RequestId MỚI — R-02-06-10 / 11). */
export const ROOM_BLOCK_RESULT_CODE = { Ok: 'OK', Duplicate: 'ERR-DUP', ErrState: 'ERR-STATE' } as const;

/** Tên người dùng tối thiểu của `createdUserObject` / `updatedUserObject` (cột Người tạo). */
export interface MinUserRef {
  id?: number;
  displayName?: string;
}

/** Một khoá phòng của danh sách (RoomBlockDTO của máy chủ). `stateKind` do FE gắn sau mỗi lần tải (xem `withStateKind`) cho cột Trạng thái; KHÔNG gửi lại máy chủ. */
export interface RoomBlockDTO {
  id: number;
  roomId: number;
  type: number;
  reason: string;
  startDate: string;
  plannedEndDate?: string | null;
  actualEndDate?: string | null;
  state: number;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  isOverdue: boolean;
  createdDate?: string | null;
  createdUser?: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: string | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
  stateKind?: number;
}

/** MỘT dòng cảnh báo của hộp M5 (RoomBlockWarningDTO): mã đặt phòng · khoảng ngày trùng · câu của bên đăng ký cổng. */
export interface RoomBlockWarningDTO {
  reservationCode: string;
  fromDate?: string | null;
  toDate?: string | null;
  message?: string | null;
  /** Khách đang ở sẽ trả phòng trước khi khoá bắt đầu: chỉ nhắc ngày trả, KHÔNG phải đơn trùng. */
  isDeparting?: boolean;
}

/** Kết quả của lệnh Khoá / Gia hạn (`data` của phong bì): khoá mới · cảnh báo từng đơn · cờ «kết quả cũ» · mã kết quả. */
export interface RoomBlockSaveResultDTO {
  block?: RoomBlockDTO | null;
  warnings?: RoomBlockWarningDTO[] | null;
  isDuplicate?: boolean;
  resultCode?: string;
}

/** Ngày hệ thống của khách sạn (GetSystemDate): `date` dạng `yyyy-MM-ddT00:00:00`. */
export interface RoomBlockSystemDateDTO {
  date: string;
}

/** Thân lệnh KHOÁ PHÒNG (POST CreateRoomBlock): đủ sáu trường, trống = null tường minh (lessons #13). `requestId` theo NỘI DUNG gửi: bấm lại đúng nội dung thì giữ, nội dung khác thì mã khác (R-02-06-10). */
export interface CreateRoomBlockPayload {
  roomId: number | null;
  type: number | null;
  reason: string;
  startDate: string | null;
  plannedEndDate: string | null;
  requestId: string;
}

/** Thân lệnh GIA HẠN (POST ExtendRoomBlock): khoá cũ + lý do (kế thừa, sửa được) + ngày cuối mới + RequestId theo nội dung gửi (R-02-06-10). */
export interface ExtendRoomBlockPayload {
  id: number | null;
  reason: string;
  newPlannedEndDate: string | null;
  requestId: string;
}

/** Thân lệnh ĐÓNG KHOÁ (POST CloseRoomBlock): chỉ Id — lệnh KHÔNG mang RequestId (R-02-06-10, decisions #19). */
export interface CloseRoomBlockPayload {
  id: number | null;
}

/** Thân lệnh KHOÁ HÀNG LOẠT (POST BatchCreate): BatchActionRequest (selectedIds = ID PHÒNG) + MỘT bộ giá trị («nhập MỘT giá trị», lessons #12). KHÔNG khoá idempotency do FE sinh — máy chủ ghép hash bộ giá trị. */
export interface RoomBlockBatchPayload {
  selectedIds: number[];
  type: number | null;
  reason: string;
  startDate: string | null;
  plannedEndDate: string | null;
}

/** Phòng đang thao tác — lấy từ DÒNG PHÒNG của màn Room truyền sang (không gọi API riêng): đầu hộp «Khoá phòng [Mã] · [Loại phòng] · [Tầng] · [Khu vực]». */
export interface RoomBlockRoomRef {
  id: number;
  code: string;
  roomTypeName: string;
  floorName: string;
  zoneName: string;
}

/** Khoá quyền (hash RoleAction) của controller RoomBlock: Index · Create · Extend · Close · BatchCreate · Export. Thiếu ⇒ khoá giả `__no-role-<Action>__` (FAIL-CLOSED — `hasRole(undefined)` của lõi trả TRUE). */
export interface RoomBlockRoleKeys {
  Index: string;
  Create: string;
  Extend: string;
  Close: string;
  BatchCreate: string;
  Export: string;
}

/** Dữ liệu hộp M1 (danh sách khoá của MỘT phòng) do màn Room truyền qua `extraParams` của `openEditDialogAny`. */
export interface RoomBlockListData {
  room: RoomBlockRoomRef;
  roleKey: Record<string, string>;
  modulePrefix: string;
  moduleName: string;
}

/** Dữ liệu hộp M2 / M3 / B6: phòng + (M3) khoá cũ ở `dto`; `roleKey` là của controller RoomBlock (hộp M1 mở). */
export interface RoomBlockFormData {
  dto: RoomBlockDTO | null;
  room: RoomBlockRoomRef | null;
  roleKey: Record<string, string>;
  modulePrefix: string;
  moduleName: string;
  roomIds?: number[];
  /**
   * Hộp báo danh sách phía sau đã cũ: máy chủ trả ERR-STATE, hoặc hộp đóng khi còn lần bấm chưa rõ kết quả.
   * `saved` = phong bì thành công về SAU khi hộp đã đóng (kèm cảnh báo cho M5); vắng ⇒ chỉ cần nạp lại.
   */
  refreshList?: (saved?: unknown) => void;
}
