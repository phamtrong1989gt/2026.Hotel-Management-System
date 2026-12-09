// reservation-d3.sample-data.ts — DỮ LIỆU GIẢ của đợt 3 (khách trong phòng · nhập khách · sửa đơn · thêm / sửa phòng · đổi đối tác / loại phòng). Hình = DTO THẬT (`main/reservation/*.model.ts`)
// — chỉ trường API đang trả; tên / số chỉ minh hoạ. Câu của máy chủ (chặn, từ chối) viết sẵn bằng lời lễ tân, không mã kỹ thuật.
import type { ReservationDetailDTO, ReservationGuestDTO, ReservationRoomDTO } from '../../main/reservation/reservation.model';
import type { BatchResultDTO, ImportPreviewDTO, ImportRowDTO } from '../../main/reservation/reservation.batch.model';
import { SYSTEM_DATE, detailCase } from './reservation.sample-data';
import type { SampleRoom } from './reservation.sample-data';

export interface Choice { id: number; name: string }
export interface Note { tone: 'warn' | 'error'; text: string }

const roomOf = (id: number): SampleRoom => detailCase('default').rooms.find((r) => r.room.id === id)!;

// ───────────────────────────── KHÁCH TRONG PHÒNG ─────────────────────────────

export const SEXES: Choice[] = [{ id: 0, name: 'Nam' }, { id: 1, name: 'Nữ' }, { id: 2, name: 'Khác' }];
export const NATIONALITIES: Choice[] = [{ id: 1, name: 'Việt Nam' }, { id: 2, name: 'Hàn Quốc' }, { id: 3, name: 'Pháp' }, { id: 4, name: 'Hoa Kỳ' }];
export const ID_TYPES: Choice[] = [{ id: 1, name: 'Căn cước công dân' }, { id: 2, name: 'Hộ chiếu' }, { id: 3, name: 'Chứng minh nhân dân' }];
export const GUEST_CLASSES: Choice[] = [{ id: 1, name: 'Khách thường' }, { id: 2, name: 'VIP' }];
/** Dòng gợi ý của ô «Chọn khách» (máy chủ trả «Họ tên · số giấy tờ · SĐT»). */
export const GUEST_SEARCH: Choice[] = [
  { id: 21, name: 'Nguyễn Thị Hồng · 079190005555 · 0905 111 333' },
  { id: 22, name: 'Nguyễn Văn An · 079085001111 · 0912 345 678' },
  { id: 23, name: 'Kim Min Seo · M82115566 · +82 10 2233 4455' },
  { id: 24, name: 'Công chúa Nguyễn Phúc Hoàng Thị Mỹ Linh Đan · 046195000123 · +84 912 345 678' },
];

export interface GuestHit { id: number; label: string }
export interface GuestCase {
  room: ReservationRoomDTO; guest: ReservationGuestDTO | null; staying: number; prefill: boolean;
  values: Record<string, unknown>; hits: GuestHit[]; step: 'form' | 'duplicate'; outcome: 'Existing' | 'Duplicate' | 'Hit'; nameMismatch: boolean; candidates: Choice[];
  note: Note | null; touched: boolean;
}

export function guestCase(mode: 'pick' | 'new' | 'time' | 'remove', state: string, source?: SampleRoom | null, guestId?: number): GuestCase {
  const sample = source ?? roomOf(state === 'dat-truoc' || state === 'dien-san' ? 12 : state === 'khach-cuoi' ? 14 : 11);
  const present = sample.guests.filter((g) => !g.checkOutTime);
  const guest = mode === 'time' || mode === 'remove' ? (present.find((g) => g.id === guestId) ?? (state === 'khach-cuoi' ? present[0] : present[present.length - 1]) ?? null) : null;
  const inAt = guest?.checkInTime ?? `${SYSTEM_DATE}T13:05:00`;
  const prefill = mode === 'new' && state === 'dien-san';
  const typed = state === 'co-ho-so' || state === 'trung' || state === 'trung-chac' || state === 'loi-may-chu';
  const c: GuestCase = {
    room: sample.room, guest, staying: present.length, prefill,
    values: {
      customerId: state === 'loi-may-chu' && mode === 'pick' ? 22 : null, sex: typed ? 1 : null, nationalityId: 1,
      fullName: prefill ? 'Trần Thị Bích' : typed ? 'Nguyễn Thị Hồng' : '', identificationCard: typed ? '079190005555' : '', identificationType: typed ? 1 : null,
      birthday: typed ? '1990-03-14' : null, phone: prefill ? '0987 111 222' : typed ? '0905 111 333' : '', email: prefill ? 'bich.tran@vidu.vn' : '', address: '', guestClassId: null, note: '', grantConsent: false,
      inDate: inAt.slice(0, 10), inTime: inAt.slice(11, 16),
      outDate: mode === 'remove' ? SYSTEM_DATE : state === 'loi-gio' ? SYSTEM_DATE : null, outTime: mode === 'remove' ? '15:30' : state === 'loi-gio' ? '11:00' : null,
    },
    hits: typed && state !== 'trung' ? [{ id: 21, label: 'Nguyễn Thị Hồng · 079190005555 · 0905 111 333' }, { id: 25, label: 'Nguyễn Thị Hồng Nhung · 079193002222' }] : [],
    step: state === 'trung' || state === 'trung-chac' ? 'duplicate' : 'form', outcome: state === 'trung-chac' ? 'Existing' : 'Duplicate', nameMismatch: state === 'trung-chac',
    candidates: state === 'trung-chac'
      ? [{ id: 21, name: 'Nguyễn Thị Hồng Hà · 079190005555 · Việt Nam · 0905 111 333' }]
      : [{ id: 21, name: 'Nguyễn Thị Hồng · 079190005555 · Việt Nam · 0905 111 333' }, { id: 25, name: 'Nguyễn Thị Hồng · Việt Nam · 0905 111 333 · hong.nguyen@vidu.vn' }],
    note: state !== 'loi-may-chu' ? null
      : mode === 'pick' ? { tone: 'error', text: 'Khách này đang ở phòng P.302. Gỡ khách khỏi phòng đó trước khi thêm.' }
      : mode === 'new' ? { tone: 'error', text: 'Phòng vừa Check-out ở máy khác nên không thêm được khách. Đóng hộp rồi tải lại đơn.' }
      : mode === 'time' ? { tone: 'warn', text: 'Dòng khách vừa được người khác sửa. Đóng hộp rồi mở lại để xem giờ mới.' }
      : { tone: 'error', text: 'Phòng vừa Check-out ở máy khác nên không gỡ được khách.' },
    touched: state === 'bat-buoc' || state === 'loi-gio' || state === 'khach-cuoi',
  };
  return c;
}

// ───────────────────────────── SỬA ĐƠN ─────────────────────────────

export interface EditCase {
  head: ReservationDetailDTO; bookingStatusId: number | null; paymentId: number | null; colorVisitors: string | null; linked: string | null; hits: GuestHit[]; note: Note | null; touched: boolean;
}

export function editCase(state: string): EditCase {
  const base = detailCase(state === 'doan' ? 'group' : state === 'chi-xem' ? 'locked' : state === 'tam-giu' ? 'debt' : 'default').head;
  const head: ReservationDetailDTO = { ...base, bookingName: base.bookingName ?? '' };
  if (state === 'bat-buoc') { head.ordererFullName = ''; head.ordererPhone = ''; head.ordererEmail = ''; }
  if (state === 'tam-giu') { head.status = 1; head.holdUntil = '2026-11-30T18:00:00'; head.isHoldOverdue = true; }   // đơn tạm giữ chưa Check-in ⇒ «Đã đặt»
  if (state === 'canh-bao') { head.ordererEmail = ''; head.note = 'Khách xin phòng tầng cao, đến muộn sau 20:00.\nXuất hoá đơn cho công ty, gửi bản mềm trước khi trả phòng.'; }
  return {
    head, bookingStatusId: 3, paymentId: state === 'bat-buoc' ? null : 2, colorVisitors: state === 'doan' ? '#2e7d32' : null,
    linked: state === 'gan-ho-so' ? 'Trần Thị Bích' : null,
    hits: state === 'co-ho-so' ? [{ id: 21, label: 'Trần Thị Bích · 0987 111 222' }, { id: 22, label: 'Trần Thị Bích Ngọc · 0987 111 299' }] : [],
    note: state === 'loi-may-chu' ? { tone: 'warn', text: 'Đơn vừa được người khác sửa. Bấm «Tải lại» để lấy bản mới rồi sửa tiếp.' } : null,
    touched: state === 'bat-buoc',
  };
}

// ───────────────────────────── THÊM / SỬA PHÒNG ─────────────────────────────

export interface RoomTypeStock { id: number; name: string; available: number; total: number; capacity: number; night: number | null }
export const ADD_TYPES: RoomTypeStock[] = [
  { id: 1, name: 'Standard đơn', available: 6, total: 8, capacity: 1, night: 450000 },
  { id: 2, name: 'Standard đôi', available: 9, total: 12, capacity: 2, night: 650000 },
  { id: 3, name: 'Superior', available: 0, total: 8, capacity: 2, night: 900000 },
  { id: 4, name: 'Deluxe', available: 4, total: 6, capacity: 3, night: 1200000 },
  { id: 5, name: 'Suite gia đình', available: 2, total: 2, capacity: 4, night: null },
];

export interface RoomCase {
  room: ReservationRoomDTO | null; hour: boolean; stayFrom: string; timeIn: string; stayTo: string; timeOut: string; stayHours: number; typeId: number | null; manual: number | null;
  adults: number; childrens: number; babies: number; breakfast: boolean; note: string; conflict: 'assign' | 'move' | null; topNote: Note | null; touched: boolean;
}

export function roomCase(mode: 'add' | 'edit', state: string, source?: SampleRoom | null): RoomCase {
  if (mode === 'add') {
    return {
      room: null, hour: state === 'theo-gio', stayFrom: SYSTEM_DATE, timeIn: '14:00', stayTo: '2026-12-04', timeOut: '12:00', stayHours: 3,
      typeId: state === 'bat-buoc' || state === 'moi' ? null : state === 'het-phong' ? 3 : state === 'thieu-gia' ? 5 : 4,
      manual: state === 'gia-tay' ? 1000000 : null, adults: state === 'vuot-suc-chua' ? 4 : 2, childrens: state === 'vuot-suc-chua' ? 1 : 0, babies: 0, breakfast: true, note: '', conflict: null,
      topNote: state === 'loi-may-chu' ? { tone: 'error', text: 'Deluxe vừa hết phòng trống trong khoảng ngày đã chọn. Chọn loại phòng khác hoặc đổi ngày.' } : null,
      touched: state === 'bat-buoc',
    };
  }
  const sample = source ?? roomOf(state === 'dat-truoc' ? 12 : 11);
  const r = sample.room;
  const out = state === 'keo-dai' || state === 'trung-lich' || state === 'dat-truoc' ? '2026-12-06' : state === 'rut-ngay' || state === 'popup-rut' || state === 'da-ghi-tien' ? (state === 'da-ghi-tien' ? '2026-12-01' : '2026-12-02') : r.checkOutTime.slice(0, 10);
  return {
    room: r, hour: r.rentalType === 1, stayFrom: r.checkInTime.slice(0, 10), timeIn: r.checkInTime.slice(11, 16), stayTo: out, timeOut: r.checkOutTime.slice(11, 16), stayHours: 3, typeId: r.roomTypeId, manual: null,
    adults: r.adults, childrens: r.childrens, babies: r.babies, breakfast: r.isBreakfast, note: state === 'default' ? 'Thêm một gối, phòng yên tĩnh.' : '',
    conflict: state === 'trung-lich' ? 'move' : state === 'dat-truoc' ? 'assign' : null,
    topNote: state === 'loi-may-chu' ? { tone: 'warn', text: 'Phòng này vừa được người khác sửa. Bấm «Tải lại» để lấy bản mới rồi sửa tiếp.' } : null,
    touched: false,
  };
}

// ───────────────────────────── ĐỔI ĐỐI TÁC / LOẠI PHÒNG ─────────────────────────────

export const SENSITIVE_GROUPS: Choice[] = [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'Đại lý trực tuyến (OTA)' }, { id: 3, name: 'Công ty lữ hành' }];
export const SENSITIVE_PARTNERS: Record<number, Choice[]> = {
  1: [{ id: 1, name: 'Khách lẻ' }],
  2: [{ id: 2, name: 'Booking.com' }, { id: 3, name: 'Agoda' }, { id: 5, name: 'Traveloka' }],
  3: [{ id: 4, name: 'Biển Xanh Travel' }, { id: 6, name: 'Công ty Cổ phần Thương mại Dịch vụ Du lịch Biển Xanh Việt Nam' }],
};

// ───────────────────────────── NHẬP KHÁCH TỪ TỆP ─────────────────────────────

const importRow = (rowNo: number, roomCode: string | null, fullName: string, card: string | null, level: number, message: string | null, roomOrder: string | null = null): ImportRowDTO =>
  ({ rowNo, roomCode, roomOrder, fullName, identificationCard: card, level, message });

export const IMPORT_FILE = 'doan-hoa-sen-thang-12.xlsx';

/** Dòng đệm của đoàn: để số trên chip khớp số dòng trong bảng. */
const FILL_NAMES = ['Nguyễn Văn Phúc', 'Trần Thị Lan', 'Lê Minh Quân', 'Phạm Thu Hà', 'Hoàng Đức Long', 'Vũ Ngọc Mai'];
const FILL_ROOMS = ['101', '205', '302', '401'];

export function importPreview(state: string): ImportPreviewDTO {
  const rows: ImportRowDTO[] = [
    importRow(2, '101', 'Nguyễn Thị Hồng', '079190005555', 1, 'Trùng hồ sơ khách đã có (cùng số giấy tờ và quốc tịch) — sẽ dùng hồ sơ đó'),
    importRow(3, '101', 'Trần Văn Bình', '079088004567', 0, null),
    importRow(4, '205', 'Lê Thu Cúc', '079195006789', 0, null),
    importRow(5, null, 'Phạm Quốc Đạt', null, 1, 'Chưa có số giấy tờ — bổ sung trước khi Check-in', '4'),
    importRow(6, '999', 'Võ Minh Em', '079099001357', 2, 'Không có phòng 999 trong đơn'),
    importRow(7, '302', 'Đỗ Gia Hân', '079201002468', 0, null),
    importRow(8, '302', '', '079202003579', 2, 'Thiếu họ tên'),
    importRow(9, '101', 'Bùi Anh Khoa', 'B1234567', 0, null),
  ];
  for (let i = 0; i < 34; i++) {
    const warn = i < 4;
    rows.push(importRow(10 + i, FILL_ROOMS[i % FILL_ROOMS.length], FILL_NAMES[i % FILL_NAMES.length], `0790900${10000 + i}`, warn ? 1 : 0, warn ? 'Chưa có ngày sinh — nên bổ sung trước khi Check-in' : null));
  }
  const clean = state === 'xem-truoc-het-loi';
  const list = clean ? rows.filter((r) => r.level !== 2) : rows;
  return {
    fileKey: 'mau', totalRows: clean ? 40 : 42, validCount: 34, warningCount: 6, errorCount: clean ? 0 : 2, pageIndex: 1, pageSize: 100, filteredRows: clean ? 40 : 42, rows: list,
  };
}

export function importResult(state: string): BatchResultDTO {
  const failed = state === 'ket-qua-loi';
  const done = (itemNo: number, roomCode: string, customerName: string, message = 'Đã thêm vào phòng') => ({ batchId: 31, itemNo, roomCode, result: 1, customerName, message });
  const skip = (itemNo: number, roomCode: string, message: string, resultCode?: string) => ({ batchId: 31, itemNo, roomCode, result: 2, resultCode, message, customerName: null });
  const lost = (itemNo: number, roomCode: string, name: string, message: string) => (failed ? { batchId: 31, itemNo, roomCode, result: 3, message, customerName: null } : done(itemNo, roomCode, name));
  const items = [
    done(1, '101', 'Nguyễn Thị Hồng', 'Đã dùng hồ sơ có sẵn'),
    done(2, '101', 'Trần Văn Bình'),
    skip(3, '205', 'Chờ quyết định: trùng họ tên và số điện thoại với một hồ sơ khác', 'HOLD'),
    skip(4, '999', 'Dòng lỗi ở bước xem trước nên không nhập'),
    lost(5, '302', 'Đỗ Gia Hân', 'Phòng vừa Check-out nên không thêm được khách'),
    skip(6, '302', 'Dòng lỗi ở bước xem trước nên không nhập'),
    lost(7, '302', 'Bùi Anh Khoa', 'Phòng vừa Check-out nên không thêm được khách'),
    ...Array.from({ length: 35 }, (_, i) => done(8 + i, FILL_ROOMS[i % FILL_ROOMS.length], FILL_NAMES[i % FILL_NAMES.length])),
  ];
  return {
    batchIds: [31], operationType: 7, reservationId: 4, status: failed ? 3 : 2, processed: failed ? 37 : 39, skipped: 2, held: 1, errors: failed ? 2 : 0, notProcessed: 0, runningElsewhere: false, isDuplicate: false, resultCode: '',
    items,
  };
}
