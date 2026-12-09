// reservation.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu Đặt phòng (ui-design.md «v3»). Hình = DTO THẬT (`main/reservation/*.model.ts`) — chỉ dùng trường API đang trả; tên / số chỉ minh hoạ.
// Ngày hệ thống của khách sạn mẫu = 01/12/2026 (mọi «hôm nay» theo ngày này, không theo đồng hồ máy).
import type { ReservationDTO, ReservationDetailDTO, ReservationGuestDTO, ReservationRoomCountsDTO, ReservationRoomDTO, ReservationRoomGuestsDTO } from '../../main/reservation/reservation.model';
import type { ReservationHistoryItemDTO, ReservationMoneySummaryDTO, ReservationPaymentDTO } from '../../main/reservation/reservation.detail.model';

export const SYSTEM_DATE = '2026-12-01';

const at = (day: string, time = '14:00'): string => `${day}T${time}:00`;

/** Cộng ngày trên chuỗi `yyyy-MM-dd` (UTC — không lệch múi giờ). */
export function addDays(day: string, n: number): string {
  const d = new Date(`${day}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + n);
  return d.toISOString().slice(0, 10);
}

// ───────────────────────────── DANH SÁCH ─────────────────────────────

type ListSeed = Partial<ReservationDTO> & Pick<ReservationDTO, 'id' | 'bookingReference' | 'status' | 'ordererFullName'>;

function listRow(s: ListSeed): ReservationDTO {
  const service = s.serviceAmount ?? 0;
  const paid = s.paidAmount ?? 0;
  return {
    partnerId: 1, partnerName: 'Khách lẻ', partnerGroupName: 'Khách lẻ', ordererPhone: '0912 345 678', rentalType: 0, isVisitors: false, isHold: false, isHoldOverdue: false,
    createdDate: '2026-11-28T09:12:00', createdUser: 1, roomCount: 1, guestCount: 2, isArrivalToday: false, isDepartureToday: false,
    arrival: at('2026-12-01'), departure: at('2026-12-03', '12:00'), serviceAmount: service, paidAmount: paid, totalAmount: service + paid, folioBalance: service + paid,
    roomPostedAmount: 0, depositAmount: 0, receivableAmount: 0, ...s,
  };
}

export const LIST_ROWS: ReservationDTO[] = [
  listRow({ id: 18, bookingReference: 'BK-2026-00018', status: 1, ordererFullName: 'Nguyễn Văn An', isArrivalToday: true, isHold: true, isHoldOverdue: true, holdUntil: '2026-11-30T18:00:00', paidAmount: -500000, depositAmount: -500000, createdDate: '2026-11-29T16:40:00' }),
  listRow({ id: 17, bookingReference: 'BK-2026-00017', status: 3, ordererFullName: 'Trần Thị Bích', ordererPhone: '0987 111 222', partnerName: 'Booking.com', partnerGroupName: 'Đại lý trực tuyến (OTA)', arrival: at('2026-11-29'), departure: at('2026-12-01', '12:00'), isDepartureToday: true, roomCount: 2, guestCount: 3, serviceAmount: 3450000, roomPostedAmount: 3200000, paidAmount: -2000000 }),
  listRow({ id: 16, bookingReference: 'BK-2026-00016', status: 3, ordererFullName: 'Lê Hoàng Long', ordererPhone: '0903 555 019', bookingName: 'Đoàn Công ty Hoa Sen', isVisitors: true, partnerName: 'Biển Xanh Travel', partnerGroupName: 'Công ty lữ hành', arrival: at('2026-11-30'), departure: at('2026-12-05', '12:00'), roomCount: 34, guestCount: 68, serviceAmount: 48600000, roomPostedAmount: 42000000, paidAmount: -30000000, depositAmount: -20000000 }),
  listRow({ id: 15, bookingReference: 'BK-2026-00015', status: 1, ordererFullName: 'Phạm Minh Châu', partnerName: 'Agoda', partnerGroupName: 'Đại lý trực tuyến (OTA)', arrival: at('2026-12-05'), departure: at('2026-12-07', '12:00'), isHold: true, holdUntil: '2026-12-03T18:00:00', createdDate: '2026-12-01T08:05:00' }),
  listRow({ id: 14, bookingReference: 'BK-2026-00014', status: 3, ordererFullName: 'Đỗ Quang Huy', arrival: at('2026-11-28'), departure: at('2026-12-02', '12:00'), serviceAmount: 5200000, roomPostedAmount: 4800000 }),
  listRow({ id: 13, bookingReference: 'BK-2026-00013', status: 3, ordererFullName: 'Vũ Thu Hà', ordererPhone: '0968 202 303', arrival: at('2026-11-30'), departure: at('2026-12-04', '12:00'), serviceAmount: 900000, paidAmount: -1200000, depositAmount: -1200000 }),
  listRow({ id: 12, bookingReference: 'BK-2026-00012', status: 1, ordererFullName: 'Hoàng Gia Bảo', rentalType: 1, arrival: at('2026-12-01', '14:00'), departure: at('2026-12-01', '17:00'), isArrivalToday: true, guestCount: 1 }),
  listRow({ id: 11, bookingReference: 'BK-2026-00011', status: 4, ordererFullName: 'Ngô Đức Anh', arrival: at('2026-11-27'), departure: at('2026-11-30', '12:00'), serviceAmount: 2700000, roomPostedAmount: 2700000, paidAmount: -2700000 }),
  listRow({ id: 10, bookingReference: 'BK-2026-00010', status: 2, ordererFullName: 'Bùi Lan Phương', partnerName: 'Traveloka', partnerGroupName: 'Đại lý trực tuyến (OTA)', arrival: at('2026-12-08'), departure: at('2026-12-09', '12:00'), guestCount: 0 }),
  listRow({ id: 9, bookingReference: 'BK-2026-00009', status: 0, ordererFullName: 'Đặng Tiến Dũng', arrival: at('2026-11-30'), departure: at('2026-12-02', '12:00'), serviceAmount: 600000, paidAmount: 0 }),
  listRow({ id: 8, bookingReference: 'BK-2026-00008', status: 1, ordererFullName: 'Mai Xuân Trường', partnerName: 'Công ty ABC', partnerGroupName: 'Doanh nghiệp', arrival: at('2026-12-02'), departure: at('2026-12-06', '12:00'), roomCount: 4, guestCount: 7 }),
  listRow({ id: 7, bookingReference: 'BK-2026-00007', status: 1, ordererFullName: 'Trịnh Khánh Linh', arrival: at('2026-12-03'), departure: at('2026-12-04', '12:00'), paidAmount: -800000, depositAmount: -800000 }),
];

export const LIST_LONG: ReservationDTO[] = [
  listRow({ id: 30, bookingReference: 'BK-2026-00030', status: 3, ordererFullName: 'Công chúa Nguyễn Phúc Hoàng Thị Mỹ Linh Đan', ordererPhone: '+84 912 345 678 901', bookingName: 'Đoàn hội nghị khách hàng thường niên khu vực miền Trung – Tây Nguyên 2026', isVisitors: true, partnerName: 'Công ty Cổ phần Thương mại Dịch vụ Du lịch và Tổ chức Sự kiện Biển Xanh Việt Nam', partnerGroupName: 'Công ty lữ hành và tổ chức sự kiện trong nước', roomCount: 120, guestCount: 240, serviceAmount: 1284600000, paidAmount: -900000000 }),
  listRow({ id: 29, bookingReference: 'BK-2026-00029', status: 1, ordererFullName: 'Alexander Maximilian von Hohenberg-Schwarzenberg', ordererPhone: '+49 151 2345 67890', partnerName: 'Expedia Group Lodging Partner Services', partnerGroupName: 'Đại lý trực tuyến (OTA)', isHold: true, isHoldOverdue: true, holdUntil: '2026-11-28T12:00:00' }),
  ...LIST_ROWS.slice(0, 4),
];

/** Trang 50 dòng của danh sách dài (tổng 124 đơn) — lặp bộ mẫu, đổi mã. */
export const LIST_MANY: ReservationDTO[] = Array.from({ length: 50 }, (_, i) => {
  const base = LIST_ROWS[i % LIST_ROWS.length];
  const code = 124 - i;
  return i < LIST_ROWS.length ? base : { ...base, id: 100 + i, bookingReference: `BK-2026-${String(code).padStart(5, '0')}`, isArrivalToday: false, isDepartureToday: false, isHoldOverdue: false, isHold: false };
});

/** Số của chip lối tắt (1 Đến hôm nay · 2 Đi hôm nay · 3 Đang ở · 4 Tạm giữ quá hạn · 5 Còn nợ) và luật khớp để bấm chip thấy dòng đổi (máy chủ làm ở màn thật). */
export function shortcutMatch(row: ReservationDTO, id: number): boolean {
  switch (id) {
    case 1: return !!row.isArrivalToday;
    case 2: return !!row.isDepartureToday;
    case 3: return row.status === 3;
    case 4: return row.isHold && row.isHoldOverdue;
    default: return (row.totalAmount ?? 0) > 0;
  }
}

// ───────────────────────────── CHI TIẾT ─────────────────────────────

export interface SamplePrice { price: number; posted?: boolean; manual?: boolean }
export interface SampleRoom { room: ReservationRoomDTO; prices: Record<string, SamplePrice>; guests: ReservationGuestDTO[]; capacity: number; hint?: string | null; moved?: { n: number; at: string; from: string; to: string } }
export interface SampleDetail {
  phase: 'ready' | 'loading' | 'error';
  head: ReservationDetailDTO; money: ReservationMoneySummaryDTO; counts: ReservationRoomCountsDTO; rooms: SampleRoom[]; nights: string[]; vip: string[];
  tab: number; viewAll: boolean; canWrite: boolean;
  /** Ca chụp: phòng được chọn lúc mở · giữ nguyên trạng thái đang nạp khách · phòng đã tick sẵn · ô tiền của dải đầu nạp lỗi. */
  selectId?: number; holdLoading?: boolean; picked?: number[]; moneyFailed?: boolean;
}

/** Sức chứa theo loại phòng của dữ liệu mẫu (màn thật: trường `capacity` của API khách trong phòng). */
const CAPACITY: Record<string, number> = { 'Standard đơn': 1, 'Standard đôi': 2, Superior: 2, Deluxe: 3, 'Suite gia đình': 4 };

/** Hình trả lời của API «khách trong phòng» (`ReservationRoomGuestsDTO`) cho một phòng mẫu. */
export function guestsDtoOf(r: SampleRoom, canWrite: boolean): ReservationRoomGuestsDTO {
  const people = Math.max(r.room.guestCount, r.room.adults + r.room.childrens);
  const capacityWarning = people > r.capacity ? `Số khách vượt sức chứa ${r.capacity} của loại phòng` : null;
  return { reservationRoomId: r.room.id, guests: r.guests, capacity: r.capacity, capacityWarning, hint: r.hint, canWrite };
}

function guest(id: number, roomRef: number, fullName: string, card: string | null, state: ReservationGuestDTO['documentState'], inAt: string): ReservationGuestDTO {
  return { id, reservationRoomId: roomRef, customerId: id, fullName, identificationCard: card, documentState: state, consentEmail: false, consentSms: false, checkInTime: inAt, noIdDocument: state === 'NoDocument', isAnonymized: false };
}

interface RoomSeed { id: number; code: string | null; type: string; status: number; guests?: ReservationGuestDTO[]; nightPrice: number; nights: string[]; postedNights?: number; manualNight?: number; paid?: number; extra?: number; hourly?: boolean; moved?: SampleRoom['moved']; adults?: number }

function sampleRoom(s: RoomSeed): SampleRoom {
  const prices: Record<string, SamplePrice> = {};
  if (!s.hourly) {
    s.nights.forEach((d, i) => { prices[d] = { price: i === s.manualNight ? s.nightPrice - 150000 : s.nightPrice, posted: i < (s.postedNights ?? 0), manual: i === s.manualNight }; });
  }
  const posted = Object.values(prices).filter((p) => p.posted).reduce((a, p) => a + p.price, 0);
  const charges = posted + (s.extra ?? 0);
  const paid = s.paid ?? 0;
  const guests = s.guests ?? [];
  // Như máy chủ: số khách + người đại diện chỉ tính khách ĐANG ở (khách đã ra không tính).
  const present = guests.filter((g) => !g.checkOutTime);
  const missing = present.filter((g) => g.documentState === 'Missing').length;
  const hint = s.status === 1 && missing > 0 ? `Có ${missing} khách thiếu giấy tờ. Phòng-đơn chưa Check-in được cho tới khi bổ sung giấy tờ hoặc tick Không có giấy tờ.` : null;
  const arrival = s.nights[0] ?? SYSTEM_DATE;
  const departure = addDays(s.nights[s.nights.length - 1] ?? SYSTEM_DATE, 1);
  return {
    prices, guests, hint, capacity: CAPACITY[s.type] ?? 2, moved: s.moved,
    room: {
      id: s.id, reservationId: 4, roomTypeId: s.type.length, roomTypeName: s.type, roomId: s.code ? s.id : null, roomCode: s.code, floorName: s.code ? s.code.slice(0, -2) : null,
      status: s.status, rentalType: s.hourly ? 1 : 0, checkInTime: s.hourly ? at(SYSTEM_DATE, '14:00') : at(arrival), checkOutTime: s.hourly ? at(SYSTEM_DATE, '17:00') : at(departure, '12:00'),
      nights: s.hourly ? 0 : s.nights.length, adults: s.adults ?? Math.max(present.length, 2), childrens: 0, babies: 0, isBreakfast: true, isDefaultPrice: s.manualNight === undefined, price: s.nightPrice,
      guestCount: present.length, representativeGuestName: present[0]?.fullName ?? null, needsReassign: false,
      folioCharges: charges, folioPaid: paid, folioRoomPosted: posted, folioBalance: charges - paid,
      // Giờ THỰC: phòng đã nhận (đang ở / đã trả) lấy giờ khách đầu vào; đã trả mới có giờ ra.
      actualCheckInTime: s.status === 3 || s.status === 4 ? (guests[0]?.checkInTime ?? at(arrival)) : null,
      actualCheckOutTime: s.status === 4 ? at(departure, '11:40') : null,
    },
  };
}

function countsOf(rooms: SampleRoom[]): ReservationRoomCountsDTO {
  const n = (f: (r: ReservationRoomDTO) => boolean): number => rooms.filter((x) => f(x.room)).length;
  return {
    total: rooms.length, booked: n((r) => r.status === 1), checkin: n((r) => r.status === 3), checkout: n((r) => r.status === 4), cancelOrNoShow: n((r) => r.status === 0 || r.status === 2),
    cancel: n((r) => r.status === 2), noShow: n((r) => r.status === 0), unassigned: n((r) => !r.roomCode), noGuest: n((r) => r.guestCount === 0), adults: rooms.reduce((a, x) => a + x.room.adults, 0), childrens: 0, babies: 0,
  };
}

function moneyOf(rooms: SampleRoom[], paidNet: number, deposit: number): ReservationMoneySummaryDTO {
  const all = rooms.flatMap((r) => Object.values(r.prices));
  const planned = all.reduce((a, p) => a + p.price, 0);
  const posted = all.filter((p) => p.posted).reduce((a, p) => a + p.price, 0);
  const service = rooms.reduce((a, r) => a + (r.room.folioCharges ?? 0), 0);
  const balance = service - paidNet;
  return {
    reservationId: 4, roomPlanned: planned, roomPosted: posted, roomNotPosted: planned - posted, hasHourlyRooms: rooms.some((r) => r.room.rentalType === 1), paidNet, depositTotal: deposit,
    paymentTotal: paidNet - deposit, refundTotal: 0, partnerDebtTotal: 0, balance, expectedToCollect: balance + planned - posted, systemDate: SYSTEM_DATE,
  };
}

function head(patch: Partial<ReservationDetailDTO>): ReservationDetailDTO {
  return {
    id: 4, bookingReference: 'BK-2026-00004', status: 3, partnerId: 2, partnerName: 'Booking.com', partnerGroupId: 2, partnerGroupName: 'Đại lý trực tuyến (OTA)',
    ordererFullName: 'Trần Thị Bích', ordererPhone: '0987 111 222', ordererEmail: 'bich.tran@vidu.vn', rentalType: 0, isVisitors: false, isHold: false, isHoldOverdue: false,
    arrival: at(SYSTEM_DATE), departure: at('2026-12-04', '12:00'), createdDate: '2026-11-26T10:15:00', createdUser: 1, autoMoveToMain: false, isBreakfast: true, readOnly: false, exportLimit: 500,
    paymentName: 'Chuyển khoản', bookingStatusName: 'Đại lý trực tuyến', onlineCode: 'BDC-88213456', note: 'Khách xin phòng tầng cao, đến muộn sau 20:00.', ...patch,
  };
}

const nightsFrom = (day: string, n: number): string[] => Array.from({ length: n }, (_, i) => addDays(day, i));

function baseRooms(): SampleRoom[] {
  const nights = nightsFrom(SYSTEM_DATE, 3);
  return [
    sampleRoom({ id: 11, code: '101', type: 'Deluxe', status: 3, nightPrice: 1200000, nights, postedNights: 1, extra: 250000, paid: 400000,
      guests: [guest(1, 11, 'Trần Thị Bích', '079188001234', 'Enough', '2026-12-01T13:05:00'), guest(2, 11, 'Nguyễn Quốc Khánh', '079085004321', 'Enough', '2026-12-01T13:05:00')],
      moved: { n: 1, at: '01/12/2026 13:40', from: '103', to: '101' } }),
    // 205: đặt trước, 3 người lớn trên phòng sức chứa 2 (cảnh báo) + một khách thiếu giấy tờ (lý do + câu gợi ý của máy chủ).
    sampleRoom({ id: 12, code: '205', type: 'Superior', status: 1, nightPrice: 900000, nights, manualNight: 2, adults: 3,
      guests: [{ ...guest(3, 12, 'Lê Minh Quân', null, 'Missing', '2026-12-01T14:00:00'), documentReason: 'chưa có số giấy tờ' }, guest(4, 12, 'Phạm Thu Trang', '079192007788', 'Enough', '2026-12-01T14:00:00')] }),
    // 302: một khách đã ra (có giờ ra, đứng trước) — người đại diện là khách ĐANG ở, không phải dòng đầu.
    sampleRoom({ id: 14, code: '302', type: 'Deluxe', status: 3, nightPrice: 1200000, nights, postedNights: 1,
      guests: [{ ...guest(5, 14, 'Đặng Minh Tuấn', '079079002468', 'Enough', '2026-12-01T12:10:00'), checkOutTime: '2026-12-01T15:30:00' }, guest(6, 14, 'Võ Ngọc Hà', '079195003579', 'Enough', '2026-12-01T12:10:00')] }),
    sampleRoom({ id: 13, code: null, type: 'Standard đôi', status: 1, nightPrice: 650000, nights }),
  ];
}

function groupRooms(): SampleRoom[] {
  const nights = nightsFrom(SYSTEM_DATE, 3);
  const types = ['Standard đôi', 'Superior', 'Deluxe', 'Suite gia đình'];
  return Array.from({ length: 34 }, (_, i) => {
    const status = i < 18 ? 3 : i < 31 ? 1 : i < 33 ? 2 : 0;
    const code = i < 28 ? `${2 + Math.floor(i / 8)}${String((i % 8) + 1).padStart(2, '0')}` : null;
    return sampleRoom({ id: 200 + i, code, type: types[i % types.length], status, nightPrice: 650000 + (i % 4) * 250000, nights, postedNights: status === 3 ? 1 : 0,
      guests: status === 3 ? [guest(500 + i, 200 + i, `Khách đoàn số ${i + 1}`, `0790900${String(1000 + i)}`, 'Enough', '2026-12-01T11:30:00')] : [] });
  });
}

function detailOf(rooms: SampleRoom[], patch: Partial<ReservationDetailDTO>, nights: string[], paidNet: number, deposit: number, extra: Partial<SampleDetail> = {}): SampleDetail {
  return { phase: 'ready', head: head(patch), rooms, nights, money: moneyOf(rooms, paidNet, deposit), counts: countsOf(rooms), vip: [], tab: 0, viewAll: false, canWrite: true, ...extra };
}

export function detailCase(state: string): SampleDetail {
  const three = nightsFrom(SYSTEM_DATE, 3);
  switch (state) {
    case 'xem-tat-ca': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { viewAll: true });
    case 'dang-doi-phong': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { selectId: 12, holdLoading: true });
    case 'khach-canh-bao': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { selectId: 12 });
    case 'khach-da-ra': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { selectId: 14 });
    case 'chon-mot-phan': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { picked: [11, 12] });
    case 'chon-het': {
      const group = detailCase('group');
      return { ...group, picked: group.rooms.filter((r) => r.room.status === 1 || r.room.status === 3).map((r) => r.room.id) };
    }
    case 'an-danh': return detailOf(baseRooms(), { ordererAnonymized: true, ordererFullName: '', ordererPhone: null, ordererEmail: null }, three, 1400000, 1000000);
    case 'loi-tien': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { moneyFailed: true });
    case 'group': return detailOf(groupRooms(), { bookingReference: 'BK-2026-00016', isVisitors: true, bookingName: 'Đoàn Công ty Hoa Sen', partnerName: 'Biển Xanh Travel', partnerGroupName: 'Công ty lữ hành', ordererFullName: 'Lê Hoàng Long', ordererPhone: '0903 555 019' }, three, 30000000, 20000000, { vip: ['Lê Hoàng Long (VIP)'] });
    case 'long': {
      const nights = nightsFrom('2026-11-29', 35);
      const rooms = [sampleRoom({ id: 31, code: '801', type: 'Suite gia đình', status: 3, nightPrice: 2400000, nights, postedNights: 2, paid: 5000000, guests: [guest(31, 31, 'Marie-Claire Dubois', 'FR09K88213', 'Enough', '2026-11-29T15:10:00')] }),
        sampleRoom({ id: 32, code: '802', type: 'Deluxe', status: 3, nightPrice: 1200000, nights, postedNights: 2, guests: [guest(32, 32, 'Jean Dubois', 'FR09K88214', 'Enough', '2026-11-29T15:10:00')] })];
      return detailOf(rooms, { bookingReference: 'BK-2026-00021', arrival: at('2026-11-29'), departure: at('2027-01-03', '12:00'), partnerName: 'Công ty Cổ phần Thương mại Dịch vụ Du lịch Biển Xanh Việt Nam', partnerGroupName: 'Công ty lữ hành và tổ chức sự kiện', ordererFullName: 'Marie-Claire Dubois', ordererPhone: '+33 6 12 34 56 78' }, nights, 20000000, 15000000, { viewAll: true });
    }
    case 'hourly': {
      const rooms = [sampleRoom({ id: 41, code: '103', type: 'Standard đơn', status: 1, nightPrice: 0, nights: [SYSTEM_DATE], hourly: true, adults: 1, guests: [guest(41, 41, 'Hoàng Gia Bảo', '001200012345', 'Enough', '2026-12-01T14:00:00')] })];
      return detailOf(rooms, { bookingReference: 'BK-2026-00012', status: 1, rentalType: 1, partnerName: 'Khách lẻ', partnerGroupName: 'Khách lẻ', ordererFullName: 'Hoàng Gia Bảo', arrival: at(SYSTEM_DATE, '14:00'), departure: at(SYSTEM_DATE, '17:00'), onlineCode: null, note: null }, [SYSTEM_DATE], 0, 0);
    }
    case 'debt': {
      const rooms = baseRooms();
      rooms[0] = sampleRoom({ id: 11, code: '101', type: 'Deluxe', status: 3, nightPrice: 1200000, nights: three, postedNights: 1, extra: 2650000, paid: 0, guests: rooms[0].guests });
      return detailOf(rooms, { isHold: true, isHoldOverdue: true, holdUntil: '2026-11-30T18:00:00' }, three, 500000, 500000, { vip: ['Trần Thị Bích (VIP)'] });
    }
    case 'locked': {
      const nights = nightsFrom('2026-11-27', 3);
      const rooms = [sampleRoom({ id: 51, code: '302', type: 'Deluxe', status: 4, nightPrice: 900000, nights, postedNights: 3, paid: 2700000, guests: [guest(51, 51, 'Ngô Đức Anh', '001095005678', 'Enough', '2026-11-27T14:20:00')] })];
      return detailOf(rooms, { bookingReference: 'BK-2026-00011', status: 4, readOnly: true, partnerName: 'Khách lẻ', partnerGroupName: 'Khách lẻ', ordererFullName: 'Ngô Đức Anh', arrival: at('2026-11-27'), departure: at('2026-11-30', '12:00') }, nights, 2700000, 0, { canWrite: false });
    }
    case 'empty': return detailOf([], { status: 1 }, [], 0, 0);
    case 'loading': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { phase: 'loading' });
    case 'error': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { phase: 'error' });
    case 'tab-tt': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { tab: 1 });
    case 'tab-tin': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { tab: 2 });
    case 'tab-ls': return detailOf(baseRooms(), {}, three, 1400000, 1000000, { tab: 3 });
    default: return detailOf(baseRooms(), {}, three, 1400000, 1000000);
  }
}

export const PAYMENTS: ReservationPaymentDTO[] = [
  { id: 1, dateSystem: '2026-11-26T00:00:00', createdDate: '2026-11-26T10:18:00', kind: 1, serviceName: 'Đặt cọc chuyển khoản', folioLabel: 'Sổ quỹ chung', page: 1, paymentRef: 'FT26330012', amount: 1000000, total: -1000000, isCancelled: false, createdUser: 1, createdUserObject: { id: 1, displayName: 'Lễ tân Hoa' }, note: null },
  { id: 2, dateSystem: '2026-12-01T00:00:00', createdDate: '2026-12-01T13:12:00', kind: 0, serviceName: 'Tiền mặt', folioLabel: 'P.101', page: 1, paymentRef: null, amount: 400000, total: -400000, isCancelled: false, createdUser: 2, createdUserObject: { id: 2, displayName: 'Lễ tân Minh' }, note: 'Khách đưa trước' },
];

export const HISTORY: ReservationHistoryItemDTO[] = [
  // Mục HÀNG LOẠT = «nhật ký lô» (F-06-11 M4) — nằm trong tab Lịch sử như màn thật (decisions #92); trạng thái lô và ba số đếm là trường API đang trả.
  { key: 'f', at: '2026-12-01T15:20:00', kind: 'BATCH', action: 'M06-BATCH_CHECKIN', title: 'Check-in', roomLabel: null, detail: '', changes: [], createdUser: 2, createdUserObject: { id: 2, displayName: 'Lễ tân Minh' }, batchId: 12, batchStatus: 3, batchTotal: 4, batchProcessed: 3, batchErrors: 1 },
  { key: 'a', at: '2026-12-01T13:40:00', kind: 'MOVE', action: 'Move', title: 'Đổi phòng', roomLabel: 'P.101', detail: '103 → 101', changes: [], reason: 'Điều hoà phòng 103 kêu', createdUser: 2, createdUserObject: { id: 2, displayName: 'Lễ tân Minh' } },
  { key: 'b', at: '2026-12-01T13:05:00', kind: 'LOG', action: 'CheckIn', title: 'Check-in', roomLabel: 'P.101', detail: '2 khách', changes: [], createdUser: 2, createdUserObject: { id: 2, displayName: 'Lễ tân Minh' } },
  { key: 'c', at: '2026-11-28T09:30:00', kind: 'PRICE', action: 'EditRoomPrices', title: 'Sửa giá theo đêm', roomLabel: 'P.205', detail: '1 đêm · −150.000', changes: [], reason: 'Khách quen', createdUser: 3, createdUserObject: { id: 3, displayName: 'Quản lý Lan' } },
  { key: 'g', at: '2026-11-26T10:30:00', kind: 'BATCH', action: 'M06-BATCH_AUTO_ASSIGN', title: 'Xếp phòng tự động', roomLabel: null, detail: '', changes: [], createdUser: 1, createdUserObject: { id: 1, displayName: 'Lễ tân Hoa' }, batchId: 9, batchStatus: 2, batchTotal: 3, batchProcessed: 3, batchErrors: 0 },
  { key: 'd', at: '2026-11-26T10:15:00', kind: 'LOG', action: 'Create', title: 'Tạo đơn', roomLabel: null, detail: '4 phòng · 3 đêm', changes: [], createdUser: 1, createdUserObject: { id: 1, displayName: 'Lễ tân Hoa' } },
];

// ───────────────────────────── TẠO ĐƠN ─────────────────────────────

export interface SampleRoomType { roomTypeId: number; name: string; capacity: number; available: number; total: number; price: number | null; /** true = đêm khác giá ⇒ «từ x». */ from?: boolean; manual?: { price: number; reason: string } }

/** Câu lỗi máy chủ giả (không gắn ô nào) — hộp lỗi ở chân hộp. */
export const SERVER_ERROR = 'Không tạo được đơn: Deluxe vừa hết phòng trống trong khoảng ngày đã chọn. Bấm «Làm mới phòng trống» rồi chọn lại.';

export const PARTNER_GROUPS = [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'Đại lý trực tuyến (OTA)' }, { id: 3, name: 'Công ty lữ hành' }];
export const PARTNERS = [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'Booking.com' }, { id: 3, name: 'Agoda' }, { id: 4, name: 'Biển Xanh Travel' }];
export const BOOKING_SOURCES = [{ id: 1, name: 'Tại quầy' }, { id: 2, name: 'Điện thoại' }, { id: 3, name: 'Đại lý trực tuyến' }];
export const PAYMENT_TYPES = [{ id: 1, name: 'Tiền mặt' }, { id: 2, name: 'Chuyển khoản' }, { id: 3, name: 'Thẻ' }];
export const DEPOSIT_SERVICES = [{ id: 1, name: 'Tiền mặt', requirePaymentRef: false }, { id: 2, name: 'Chuyển khoản', requirePaymentRef: true }];

export const ROOM_TYPES: SampleRoomType[] = [
  { roomTypeId: 1, name: 'Standard đơn', capacity: 1, available: 6, total: 8, price: 450000 },
  { roomTypeId: 2, name: 'Standard đôi', capacity: 2, available: 9, total: 12, price: 650000 },
  { roomTypeId: 3, name: 'Superior', capacity: 2, available: 1, total: 8, price: 900000 },
  { roomTypeId: 4, name: 'Deluxe', capacity: 3, available: 4, total: 6, price: 1200000 },
  { roomTypeId: 5, name: 'Suite gia đình', capacity: 4, available: 2, total: 2, price: 2400000 },
];

export const ROOM_TYPES_WARN: SampleRoomType[] = [ROOM_TYPES[0], { ...ROOM_TYPES[1], price: null }, { ...ROOM_TYPES[2], available: -2 }, { ...ROOM_TYPES[3], from: true }, { ...ROOM_TYPES[4], available: 0 }];

export const ROOM_TYPES_MANY: SampleRoomType[] = [
  ...ROOM_TYPES,
  { roomTypeId: 6, name: 'Deluxe hướng biển có ban công riêng', capacity: 3, available: 3, total: 4, price: 1600000 },
  { roomTypeId: 7, name: 'Phòng thông nhau gia đình', capacity: 6, available: 1, total: 1, price: 3100000 },
  { roomTypeId: 8, name: 'Dorm 6 giường', capacity: 6, available: 5, total: 6, price: 900000 },
  { roomTypeId: 9, name: 'Tổng thống', capacity: 4, available: 1, total: 1, price: 8500000 },
];
