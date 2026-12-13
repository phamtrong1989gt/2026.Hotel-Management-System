// early-late-fee.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Phụ phí đến sớm và về muộn» (hộp Check-in + Check-out). Hình theo DTO có thật (kiểm trước Check-in / Check-out).
// Giá giả và cách tính giả CHỈ để bấm thử đổi giờ thấy số đổi; màn thật lấy số tiền MÁY CHỦ tính (RoomChargePreview), giao diện không tự tính.
import type { ReservationBillDTO, ReservationCheckOutPrecheckDTO } from '../../main/reservation/reservation.edit.model';
import type { ReservationCheckInPrecheckDTO, ReservationGuestDTO, ReservationRoomDTO } from '../../main/reservation/reservation.model';

export type SampleBox = 'checkout' | 'checkin';
export type CheckOutCase = 'late' | 'posted' | 'grace' | 'ontime' | 'overmax' | 'noprice' | 'noconfig' | 'norole' | 'loading' | 'error' | 'early';
export type CheckInCase = 'early' | 'posterror' | 'grace' | 'ontime' | 'noprice' | 'noconfig' | 'norole';

export const CHECK_OUT_LABELS: Record<CheckOutCase, string> = {
  late: 'Về muộn, có giá', posted: 'Đã ghi phụ phí', grace: 'Trong ân hạn', ontime: 'Đúng giờ', overmax: 'Vượt mốc cao nhất, chữ dài',
  noprice: 'Chưa khai giá', noconfig: 'Chưa cấu hình dịch vụ (ẩn)', norole: 'Không có quyền ghi', loading: 'Đang tính', error: 'Tính lỗi', early: 'Rời sớm trước ngày trả',
};
export const CHECK_IN_LABELS: Record<CheckInCase, string> = {
  early: 'Đến sớm, có giá', posterror: 'Ghi phụ phí lỗi', grace: 'Trong ân hạn', ontime: 'Đúng giờ', noprice: 'Chưa khai giá', noconfig: 'Chưa cấu hình dịch vụ (ẩn)', norole: 'Không có quyền ghi',
};

export const SYSTEM_DATE = '2026-12-13';
export const STD_CHECK_IN = '14:00';
export const STD_CHECK_OUT = '12:00';
export const GRACE_MINUTES = 10;

/** Mốc giá giả: `hour` = số giờ tính, `price` = đồng. */
const LADDER: Record<'in' | 'out', { hour: number; price: number }[]> = {
  in: [{ hour: 2, price: 100_000 }, { hour: 3, price: 150_000 }, { hour: 5, price: 250_000 }],
  out: [{ hour: 2, price: 150_000 }, { hour: 3, price: 200_000 }, { hour: 6, price: 350_000 }],
};

export interface FakeFee { hours: number; amount: number; overMax: boolean }

/** «Máy chủ giả» tính phụ phí: trong ân hạn ⇒ null; còn lại trừ ân hạn, làm tròn lên theo giờ, lấy mốc đầu tiên không nhỏ hơn (vượt ⇒ mốc cao nhất). */
export function fakeFee(kind: 'in' | 'out', minutes: number): FakeFee | null {
  if (minutes <= GRACE_MINUTES) return null;
  const hours = Math.ceil((minutes - GRACE_MINUTES) / 60);
  const ladder = LADDER[kind];
  const hit = ladder.find((step) => step.hour >= hours);
  return { hours, amount: (hit ?? ladder[ladder.length - 1]).price, overMax: !hit };
}

export interface SampleRoomNames { roomCode: string; roomType: string; group: string; orderer: string }

export function namesOf(long: boolean): SampleRoomNames {
  return long
    ? { roomCode: '1201', roomType: 'Deluxe Hướng Biển Ban Công Rộng Tầng Cao', group: 'Đại lý du lịch trực tuyến quốc tế', orderer: 'Công Tằng Tôn Nữ Nguyễn Thị Minh Phương Anh' }
    : { roomCode: '301', roomType: 'Deluxe', group: 'Khách lẻ', orderer: 'Nguyễn Minh Anh' };
}

/** Phòng-đơn giả cho dải ngữ cảnh. */
export function sampleRoom(box: SampleBox, names: SampleRoomNames): ReservationRoomDTO {
  const checkOut = box === 'checkout';
  return {
    id: 9001, reservationId: 8001, roomTypeId: 1, roomTypeName: names.roomType, roomId: 301, roomCode: names.roomCode, status: checkOut ? 3 : 1, rentalType: 0,
    checkInTime: checkOut ? '2026-12-11T14:00:00' : '2026-12-13T14:00:00', checkOutTime: checkOut ? '2026-12-13T12:00:00' : '2026-12-15T12:00:00', nights: 2,
    adults: 2, childrens: 0, babies: 0, isBreakfast: true, isDefaultPrice: true, price: 900_000, actualCheckInTime: checkOut ? '2026-12-11T14:05:00' : null,
    guestCount: 2, representativeGuestName: names.orderer, needsReassign: false,
  };
}

export const BOOKING_REFERENCE = 'DP-261213-0007';

/** Giờ mặc định (giờ «máy chủ») của từng ca. */
export const CHECK_OUT_TIME: Record<CheckOutCase, string> = {
  late: '14:20', posted: '14:20', grace: '12:08', ontime: '11:40', overmax: '19:40', noprice: '14:20', noconfig: '14:20', norole: '14:20', loading: '14:20', error: '14:20', early: '14:20',
};
export const CHECK_IN_TIME: Record<CheckInCase, string> = {
  early: '10:50', posterror: '10:50', grace: '13:52', ontime: '14:30', noprice: '10:50', noconfig: '10:50', norole: '10:50',
};

export function checkOutPrecheck(state: CheckOutCase, names: SampleRoomNames): ReservationCheckOutPrecheckDTO {
  const early = state === 'early';
  return {
    reservationRoomId: 9001, reservationId: 8001, bookingReference: BOOKING_REFERENCE, expectedRoomId: 301, roomCode: names.roomCode, rentalType: 0, systemDate: `${SYSTEM_DATE}T00:00:00`,
    checkInTime: '2026-12-11T14:00:00', checkOutTime: early ? '2026-12-15T12:00:00' : `${SYSTEM_DATE}T12:00:00`, defaultCheckOutTime: `${SYSTEM_DATE}T${CHECK_OUT_TIME[state]}:00`,
    actualTimeLocked: false, isEarlyDeparture: early, earlyCheckOutDate: early ? `${SYSTEM_DATE}T12:00:00` : null, earlyCutNights: early ? 2 : 0, canSameDayCheckout: false,
    bills: [], blocks: [], warnings: [], roomTypeName: names.roomType, checkOutTimeStandard: STD_CHECK_OUT, roomFeeEnough: true, chargedNightCount: 2, missingNights: [],
  };
}

/** Bill còn số dư sau khi ghi phụ phí. */
export function feeBill(names: SampleRoomNames, amount: number): ReservationBillDTO {
  return { folioReservationRoomId: 9001, folioName: `P.${names.roomCode}`, page: 1, balance: amount, hasDeposit: false };
}

function guest(id: number, fullName: string, documentState: ReservationGuestDTO['documentState']): ReservationGuestDTO {
  return { id, reservationRoomId: 9001, customerId: id, fullName, documentState, consentEmail: false, consentSms: false, checkInTime: `${SYSTEM_DATE}T14:00:00`, noIdDocument: false, isAnonymized: false };
}

export function checkInPrecheck(state: CheckInCase, names: SampleRoomNames): ReservationCheckInPrecheckDTO {
  return {
    reservationRoomId: 9001, canCheckIn: true, openGuestPanel: false, systemDate: `${SYSTEM_DATE}T00:00:00`, expectedRoomId: 301, warnings: [], vipGuests: [],
    guests: [guest(1, names.orderer, 'Enough'), guest(2, 'Trần Gia Bảo', 'Enough')], consentCandidateIds: [1, 2],
    defaultActualCheckInTime: `${SYSTEM_DATE}T${CHECK_IN_TIME[state]}:00`, checkInTimeStandard: STD_CHECK_IN,
  };
}
