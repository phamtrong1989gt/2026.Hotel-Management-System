// guest/reservation-guest.util.ts — HÀM THUẦN của hộp Khách (F-06-09 M22 / M23 / M25 / M27). #112 (dev báo 2026-12-05 «Khách mới không lưu»): (1) chưa chọn Giới tính ⇒
// nút dừng ở ô `sex` trước khi gửi mà người dùng không thấy ô nào sai (nhóm nút ẩn nhãn) ⇒ Giới tính thành Ô CHỌN bắt buộc; (2) máy chủ trả «Created» không có dòng khách
// ⇒ hộp KHÔNG đóng như đã lưu (`newGuestLanded`); nút ghi KHÔNG BAO GIỜ thoát im lặng (`guestSaveBlock` — thiếu quyền ⇒ báo).
// KHÔNG Angular lúc chạy ⇒ nạp được vào `node --test` (scripts/tests/reservation-guest-112.test.mjs).

export type GuestDialogMode = 'pick' | 'new' | 'time' | 'remove';

/** Ô của từng chế độ theo thứ tự Tab (tìm ô lỗi đầu khi bấm nút chính) — G-8: nhóm ① Khách rồi nhóm ② Thông tin thêm. */
export const GUEST_MODE_FIELDS: Readonly<Record<GuestDialogMode, readonly string[]>> = {
  pick: ['customerId'],
  new: ['fullName', 'sex', 'nationalityId', 'identificationCard', 'identificationType', 'birthday', 'phone', 'email', 'address', 'guestClassId', 'note'],
  time: ['inDate', 'inTime', 'outDate', 'outTime'],
  remove: ['outDate', 'outTime'],
};

/** Ô BẮT BUỘC của từng chế độ (R-06-09-9: Họ tên · Giới tính · Quốc tịch — `CustomerInputCommand` `[Required]`; giờ: R-06-09-17 / -18). */
export const GUEST_REQUIRED: Readonly<Record<GuestDialogMode, readonly string[]>> = {
  pick: ['customerId'],
  new: ['fullName', 'sex', 'nationalityId'],
  time: ['inDate', 'inTime'],
  remove: ['outDate', 'outTime'],
};

/** Trạng thái tối thiểu của một control để chọn ô lỗi (khớp `AbstractControl`). */
export interface GuestControlState { enabled: boolean; invalid: boolean }

/**
 * Ô lỗi ĐẦU theo thứ tự Tab: bỏ ô đang khoá (Loại giấy tờ khi chưa có Số — R-06-09-13) và ô không có trong form.
 * @param fields thứ tự ô của chế độ (`GUEST_MODE_FIELDS[mode]`)
 * @param get đọc control theo tên (không có ⇒ null)
 * @returns tên ô lỗi đầu, hoặc null khi hợp lệ
 */
export function firstInvalidField(fields: readonly string[], get: (name: string) => GuestControlState | null | undefined): string | null {
  return fields.find((name) => { const c = get(name); return !!c && c.enabled && c.invalid; }) ?? null;
}

/**
 * Lý do nút ghi của hộp KHÔNG gửi (#112 — không thoát im lặng): 'hotel' khách sạn đổi sau khi mở (nút khoá + dải báo sẵn) · 'busy' đang gửi (nút khoá) ·
 * 'right' thiếu quyền ManageGuest ⇒ hộp PHẢI báo ở dải cuối thân · null = được gửi.
 * @param s cờ hiện tại của hộp
 * @returns lý do chặn hoặc null
 */
export function guestSaveBlock(s: { hotelChanged: boolean; busy: boolean; allowed: boolean }): 'hotel' | 'busy' | 'right' | null {
  if (s.hotelChanged) return 'hotel';
  if (s.busy) return 'busy';
  return s.allowed ? null : 'right';
}

/**
 * #112: «Thêm vào phòng» (Khách mới) chỉ coi là XONG khi máy chủ trả DÒNG khách trong phòng (`reservationRoomCustomerId` > 0). Tái hiện thật: máy chủ cũ trả
 * `outcome: 'Created'` mà không có dòng (CMD-04 chạy chế độ dự kiến) ⇒ hộp đóng như đã lưu mà không gán gì. Không dòng ⇒ hộp giữ giá trị và báo «chưa ghi».
 * @param result dữ liệu trả về của AddNewGuest (đã giải mã)
 * @returns true khi đã có dòng khách
 */
export function newGuestLanded(result: { reservationRoomCustomerId?: number | null } | null | undefined): boolean {
  return (result?.reservationRoomCustomerId ?? 0) > 0;
}
