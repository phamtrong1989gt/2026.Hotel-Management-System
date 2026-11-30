// reservation.command.model.ts — lệnh ghi + DTO của form TẠO ĐƠN (F-06-02) và KHÁCH TRONG PHÒNG (F-06-09) + xuất (F-06-01 M4). Khớp Command / DTO ở BE (kiểm bằng reservation-wiring.test.mjs, lessons #13).

export interface ReservationOptionDTO { id: number; code: string; name: string }
export interface ReservationFormContextDTO {
  systemDate?: string | null; checkInTimeStandard?: string | null; checkOutTimeStandard?: string | null; maxRoomsPerReservation: number; overbookingLimit?: number | null; minutesBlock: number;
  hasRoomDayBinding: boolean; hasRoomHourBinding: boolean; payments: ReservationOptionDTO[]; bookingStatuses: ReservationOptionDTO[];
}
export interface ReservationAvailabilityDTO { roomTypeId: number; roomTypeName?: string | null; guestNumber: number; totalRooms: number; heldRooms: number; available: number }
export interface ReservationPriceNightDTO { date: string; price?: number | null; isNET?: boolean | null; reason?: string | null }
export interface ReservationPriceQuoteDTO { nights: ReservationPriceNightDTO[]; missingMessage?: string | null; missingCode?: string | null }
export interface ReservationSaveResultDTO { reservationId: number; bookingReference: string; reservationRoomIds: number[]; warnings: string[]; isDuplicate: boolean; resultCode: string }
export interface ReservationGuestSaveResultDTO {
  reservationRoomId: number; reservationRoomCustomerId?: number | null; customerId?: number | null; outcome?: string | null; nameMismatch: boolean; candidateIds: number[]; messages: string[];
  isDuplicate: boolean; resultCode: string;
}

/** Một dòng loại phòng của lệnh tạo đơn (R-06-02-6/8/12/26). Mọi trường LUÔN có mặt (không bỏ trường). */
export interface CreateReservationLinePayload {
  roomTypeId: number; count: number; adults: number | null; checkInTime: string | null; checkOutTime: string | null;
  useManualPrice: boolean; manualPrice: number | null; manualPriceReason: string | null;
}

/** Lệnh tạo đơn K01 (R-06-02-1…35). Bool (isVisitors, autoMoveToMain, isHold, isBreakfast) LUÔN gửi (lessons #13). KHÔNG hotelId. */
export interface CreateReservationPayload {
  partnerId: number | null; partnerGroupId: number | null; paymentId: number | null; bookingStatusId: number | null; ordererCustomerId: number | null;
  ordererFullName: string | null; ordererPhone: string | null; ordererEmail: string | null; isVisitors: boolean; bookingName: string | null; colorVisitors: string | null;
  onlineCode: string | null; rentalType: number | null; checkInTime: string | null; checkOutTime: string | null; autoMoveToMain: boolean; isHold: boolean; holdUntil: string | null;
  isBreakfast: boolean; note: string | null; lines: CreateReservationLinePayload[]; requestId: string;
}

export interface AddGuestPayload { reservationRoomId: number; customerId: number; checkInTime: string | null; expectedStatus: number; requestId: string }
export interface AddNewGuestPayload {
  reservationRoomId: number; forceCreate: boolean; grantEmailConsent: boolean; grantSmsConsent: boolean; checkInTime: string | null; expectedStatus: number; requestId: string;
  fullName: string; sex: number | null; nationalityId: number | null; identificationCard: string | null; identificationType: number | null; phone: string | null; email: string | null;
  address: string | null; birthday: string | null; guestClassId: number | null; note: string | null;
}
export interface UpdateGuestTimePayload { reservationRoomCustomerId: number; checkInTime: string | null; checkOutTime: string | null; expectedStatus: number; requestId: string }
export interface RemoveGuestPayload { reservationRoomCustomerId: number; checkOutTime: string | null; expectedStatus: number; requestId: string }
export interface ToggleNoIdPayload { reservationRoomCustomerId: number; noIdDocument: boolean; reason: string | null; expectedStatus: number; requestId: string }

/** Lệnh xuất danh sách phòng-đơn (R-06-01-19): cùng bộ lọc của bảng + lý do tuỳ chọn. */
export interface ExportRoomsPayload { reservationId: number; status: number | null; roomTypeId: number | null; floorId: number | null; keyword: string | null; unassigned: boolean | null; noGuest: boolean | null; blockedRoom: boolean | null; reason: string | null }
