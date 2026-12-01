// reservation.model.ts — DTO / lệnh của module Đặt phòng (MOD-06 đợt 1; khớp BE ReservationService, api.yaml). KHÔNG có HotelId (máy chủ suy từ vai trò, A-83).
export const RESERVATION_PAGE_SIZE = 50;
export const RESERVATION_KEYWORD_MIN = 2;
export const RESERVATION_KEYWORD_MAX = 100;
export const RESERVATION_MAX_RANGE_DAYS = 366;
/** Quyền của controller Reservation (R67; script sso-095). */
export const RESERVATION_ROLE_ACTIONS = ['Index', 'Detail', 'Export', 'Create', 'AssignRoom', 'CheckIn', 'ManageGuest'] as const;

/** Trạng thái đơn / phòng-đơn (EReservationRoomStatus). */
export const RESERVATION_STATUS = { NoShow: 0, Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 } as const;
export const RESERVATION_STATUS_KEYS: Record<number, string> = { 0: 'noShow', 1: 'booked', 2: 'cancel', 3: 'checkin', 4: 'checkout' };

export interface ReservationDTO {
  id: number; bookingReference: string; status: number; partnerId: number; partnerName?: string | null; partnerGroupName?: string | null;
  ordererFullName: string; ordererPhone?: string | null; ordererEmail?: string | null; bookingName?: string | null; onlineCode?: string | null;
  rentalType: number; isVisitors: boolean; isHold: boolean; holdUntil?: string | null; isHoldOverdue: boolean; note?: string | null;
  createdDate: string; createdUser: number; createdUserObject?: unknown; updatedDate?: string | null; updatedUser?: number | null; updatedUserObject?: unknown;
}

export interface ReservationDetailDTO extends ReservationDTO {
  partnerGroupId: number; paymentId?: number | null; paymentName?: string | null; bookingStatusId?: number | null; bookingStatusName?: string | null;
  ordererCustomerId?: number | null; autoMoveToMain: boolean; isBreakfast: boolean; colorVisitors?: string | null; readOnly: boolean; exportLimit: number;
}

export interface ReservationRoomDTO {
  id: number; reservationId: number; roomTypeId: number; roomTypeName?: string | null; roomId?: number | null; roomCode?: string | null; floorName?: string | null;
  status: number; rentalType: number; checkInTime: string; checkOutTime: string; nights: number; adults: number; childrens: number; babies: number;
  isBreakfast: boolean; note?: string | null; isDefaultPrice: boolean; price: number; actualCheckInTime?: string | null; guestCount: number;
  representativeGuestName?: string | null; needsReassign: boolean; folioBalance?: number | null;
}

export interface ReservationRoomCountsDTO { total: number; booked: number; checkin: number; checkout: number; cancelOrNoShow: number; unassigned: number; noGuest: number; adults: number; childrens: number; babies: number }
export interface ReservationRoomPriceDTO { date: string; price: number; isNET?: boolean | null }
export interface ReservationHoldAlertDTO { count: number }
export interface ReservationVipGuestDTO { customerId: number; fullName?: string | null; guestClassName?: string | null; reservationRoomId?: number | null; isOrderer: boolean }

export interface ReservationGuestDTO {
  id: number; reservationRoomId: number; customerId: number; fullName?: string | null; identificationCard?: string | null; identificationType?: number | null;
  documentState: 'Enough' | 'NoDocument' | 'Missing'; documentReason?: string | null; phone?: string | null; email?: string | null; address?: string | null;
  birthday?: string | null; sex?: number | null; guestClassName?: string | null; consentEmail: boolean; consentSms: boolean; checkInTime: string; checkOutTime?: string | null; noIdDocument: boolean; isAnonymized: boolean;
}
export interface ReservationRoomGuestsDTO { reservationRoomId: number; guests: ReservationGuestDTO[]; hint?: string | null; capacityWarning?: string | null; canWrite: boolean }

export interface ReservationEmptyRoomDTO { roomId: number; code: string; floorName?: string | null; zoneName?: string | null; housekeepingStatus: number; isConnected: boolean }
export interface ReservationEmptyRoomsDTO { reservationRoomId: number; currentRoomId?: number | null; rooms: ReservationEmptyRoomDTO[]; message?: string | null }
export interface ReservationCheckInPrecheckDTO {
  reservationRoomId: number; canCheckIn: boolean; blockCode?: string | null; blockMessage?: string | null; openGuestPanel: boolean; systemDate?: string | null; expectedRoomId?: number | null;
  warnings: string[]; guests: ReservationGuestDTO[]; consentCandidateIds: number[]; vipGuests: ReservationVipGuestDTO[];
}
export interface ReservationRoomSaveResultDTO { reservationRoomId: number; reservationId: number; status: number; roomId?: number | null; systemDate?: string | null; consentMessages: string[]; isDuplicate: boolean; resultCode: string }

/** Lệnh gán phòng (R-06-03-10): gửi ĐỦ expectedStatus / expectedRoomId. */
export interface AssignRoomPayload { reservationRoomId: number; roomId: number; expectedStatus: number; expectedRoomId: number | null; requestId: string }
/** Lệnh Check-in (R-06-05-17/24): acknowledgedWarnings luôn gửi (bool KHÔNG bỏ trường, lessons #13). */
export interface CheckInPayload { reservationRoomId: number; expectedStatus: number; expectedRoomId: number | null; expectedDate: string; acknowledgedWarnings: boolean; consentCustomerIds: number[]; requestId: string }
