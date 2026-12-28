// shift-definition.model.ts — kiểu dữ liệu của module Danh mục ca (MOD-10 · F-10-09; screens.yaml ShiftDefinitionList / ShiftDefinitionForm; api.yaml DTO + lệnh).
// Ba điều quan trọng của module (R-10-09-15 / 16 / 13):
//  (1) MỌI lệnh ghi mang `requestId` (chống gửi trùng) — sinh MỘT lần mỗi ý định, giữ khi bấm lại, đổi sau Thành công / ERR-STATE;
//  (2) Sửa / Ngừng dùng / Dùng lại mang `expectedUpdatedDate` = `updatedDate` lúc mở màn — GIỮ NGUYÊN CHUỖI nhận từ máy chủ (datetime2 chính xác 100 ns; KHÔNG đi qua `Date` của JavaScript, chỉ chính xác tới mili-giây);
//  (3) Sửa luôn gửi ĐỦ trường (lessons #13) kèm `confirmUsed` tường minh.

/** Cỡ trang mặc định của danh sách (R-10-09-21: 50 dòng, tối đa 100 do máy chủ kẹp). */
export const SHIFT_DEFINITION_PAGE_SIZE = 50;

/** Độ dài tối đa của tên ca (R-10-09-4). */
export const SHIFT_DEFINITION_NAME_MAX = 100;

/** Miền Thứ tự (R-10-09-9). */
export const SHIFT_DEFINITION_ORDER_MIN = 0;
export const SHIFT_DEFINITION_ORDER_MAX = 9999;

/** Độ dài tối đa của `requestId` (R-10-09-15). */
export const SHIFT_DEFINITION_REQUEST_ID_MAX = 64;

/** Mã kết quả của lệnh ghi (`data.resultCode`): `ERR-DUP` = kết quả CŨ của cùng RequestId (thành công); `ERR-STATE` = xung đột (sinh RequestId MỚI); `USED_CONFIRM_REQUIRED` = thiếu `confirmUsed` (KHÔNG lưu). */
export const SHIFT_DEFINITION_RESULT_CODE = {
  Ok: 'OK',
  Duplicate: 'ERR-DUP',
  ErrState: 'ERR-STATE',
  UsedConfirmRequired: 'USED_CONFIRM_REQUIRED',
} as const;

/** Người tạo / người sửa gắn bởi máy chủ. */
export interface MinUserRef { id?: number; displayName?: string; avatar?: string | null; }

/** MỘT ca của danh sách / hộp Sửa. Ngày giờ là CHUỖI máy chủ trả (không đổi sang Date). `isOvernight`, `usedCount` TÍNH RA ở máy chủ. */
export interface ShiftDefinitionDTO {
  id: number;
  name: string;
  startTime: string;
  endTime: string;
  isActive: boolean;
  order: number;
  isOvernight: boolean;
  usedCount: number;
  createdDate?: string | null;
  createdUser?: number;
  createdUserObject?: MinUserRef | null;
  updatedDate: string;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Kết quả MỘT lệnh ghi (api.yaml ShiftDefinitionSaveResultDTO). */
export interface ShiftDefinitionSaveResultDTO {
  item?: ShiftDefinitionDTO | null;
  isDuplicate?: boolean;
  resultCode?: string;
}

/** Thứ tự điền sẵn của hộp Thêm (GET GetNextOrder). */
export interface ShiftDefinitionNextOrderDTO { order: number; }

/** Lệnh Thêm (POST CreateShiftDefinition). `order` null ⇒ máy chủ đặt lớn nhất + 1. */
export interface CreateShiftDefinitionPayload {
  name: string;
  startTime: string;
  endTime: string;
  order: number | null;
  requestId: string;
}

/** Lệnh Sửa (PUT Edit) — ĐỦ trường (lessons #13), `confirmUsed` tường minh. */
export interface EditShiftDefinitionPayload {
  id: number | null;
  name: string;
  startTime: string;
  endTime: string;
  order: number | null;
  expectedUpdatedDate: string | null;
  confirmUsed: boolean;
  requestId: string;
}

/** Lệnh Ngừng dùng / Dùng lại — HƯỚNG đổi do endpoint quyết định, lệnh KHÔNG mang cờ bool. */
export interface SetShiftDefinitionActivePayload {
  id: number | null;
  expectedUpdatedDate: string | null;
  requestId: string;
  /** Đã xác nhận Ngừng dùng dù còn ca làm việc chưa đóng (R-10-09-24). */
  confirmUsed: boolean;
}

/** Lệnh của form (screens.yaml `command: ShiftDefinitionCommand`) — lớp lệnh gốc cho `initFormWithDto`. */
export class ShiftDefinitionCommand {
  id?: number;
  name?: string;
  startTime?: string;
  endTime?: string;
  order?: number;

  /** Dựng lệnh form từ DTO (Sửa) hoặc rỗng (Thêm): chép các trường trùng tên. */
  constructor(dto?: ShiftDefinitionDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Các khoá quyền SSO của controller (Index · Create · Edit · Deactivate · Reactivate · Export). */
export interface ShiftDefinitionRoleKeys {
  Index: string;
  Create: string;
  Edit: string;
  Deactivate: string;
  Reactivate: string;
  Export: string;
}
