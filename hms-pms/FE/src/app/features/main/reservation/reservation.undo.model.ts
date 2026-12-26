// reservation.undo.model.ts — ĐỢT 3 (A-127) hoàn tác MỘT phòng-đơn: dữ liệu hộp (GetUndoPrecheck) + lệnh chung UndoReservationRoomCommand (UndoCheckIn / UndoCheckOut / UndoCancel). Khớp BE ReservationUndoPrecheckDTO.

/** Loại hoàn tác = tên action / quyền (tệp luồng §3 K10–K12). */
export type ReservationUndoKind = 'UndoCheckIn' | 'UndoCheckOut' | 'UndoCancel';

/** Dữ liệu hộp hoàn tác (chỉ đọc — máy chủ vẫn kiểm lại dưới khoá). Không họ tên / giấy tờ khách (R-06-14-18). */
export interface ReservationUndoPrecheckDTO {
  /** Số giây còn lại của hạn hoàn tác theo giờ máy chủ lúc trả (âm = quá hạn — A-233). */
  undoRemainingSeconds?: number | null;
  reservationRoomId: number; reservationId: number; bookingReference: string; kind: ReservationUndoKind | string; status: number; expectedRoomId?: number | null; roomCode?: string | null;
  checkInTime: string; checkOutTime: string; actualCheckInTime?: string | null; actualCheckOutTime?: string | null; statusChangedAt?: string | null;
  undoWithinMinutes: number; systemDate?: string | null; available: boolean; blockCode?: string | null; blockMessage?: string | null; warnings: string[];
}

/** Lệnh hoàn tác — LUÔN đủ trường (lessons #13); expectedDate = phần ngày của ngày hệ thống đã đọc; reason đã cắt khoảng trắng. */
export interface UndoRoomPayload {
  reservationRoomId: number; expectedStatus: number | null; expectedRoomId: number | null; expectedDate: string | null; reason: string | null; requestId: string;
}
