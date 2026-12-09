// reservation-ops.sample-data.ts — DỮ LIỆU GIẢ của 9 màn VẬN HÀNH PHÒNG (đợt 2 — ui-design.md «v3-Đ2»). Hình = DTO THẬT; tên / số chỉ minh hoạ; câu chữ «máy chủ trả» viết theo thông điệp của SRS.
// Mỗi hàm `…Case(state, source)` dựng một ca `?state=`; `source` = phòng đang chọn ở bản mẫu Chi tiết đơn (bấm từ bảng phòng thì hộp mang đúng mã phòng đó).
import type { ReservationCheckInPrecheckDTO, ReservationEmptyRoomDTO, ReservationGuestDTO, ReservationRoomDTO } from '../../main/reservation/reservation.model';
import type { ReservationBillDTO, ReservationCancelPrecheckDTO, ReservationCheckOutPrecheckDTO } from '../../main/reservation/reservation.edit.model';
import type { ReservationUndoPrecheckDTO } from '../../main/reservation/reservation.undo.model';
import { BATCH_LEVEL, BATCH_OP, BATCH_RESULT, BATCH_STATUS } from '../../main/reservation/reservation.batch.model';
import type { BatchOp, BatchPreviewDTO, BatchPreviewRowDTO, BatchResultDTO, SuggestionDTO } from '../../main/reservation/reservation.batch.model';
import { SYSTEM_DATE, addDays, detailCase } from './reservation.sample-data';
import type { SampleRoom } from './reservation.sample-data';

export const BOOKING_REF = 'BK-2026-00004';
export const ORDERER = 'Trần Thị Bích';

const at = (day: string, time: string): string => `${day}T${time}:00`;

/** Phòng mẫu của đơn BK-2026-00004 theo mã phòng-đơn (11 = P.101 đang ở · 12 = P.205 đã đặt · 13 = chưa xếp · 14 = P.302 đang ở). */
export function opRoom(id: number): ReservationRoomDTO { return { ...detailCase('default').rooms.find((r) => r.room.id === id)!.room }; }
export function opGuests(id: number): ReservationGuestDTO[] { return detailCase('default').rooms.find((r) => r.room.id === id)!.guests.map((g) => ({ ...g })); }

// ───────────── 1. XẾP PHÒNG ─────────────

const free = (roomId: number, code: string, floorName: string, zoneName: string, housekeepingStatus: number, isConnected = false, roomTypeId = 2, roomTypeName = 'Standard đôi'): ReservationEmptyRoomDTO =>
  ({ roomId, code, floorName, zoneName, housekeepingStatus, isConnected, roomTypeId, roomTypeName });

export interface AssignCase { room: ReservationRoomDTO; reassign: boolean; rooms: ReservationEmptyRoomDTO[]; available: number; pick: number | null; note: string | null }

export function assignCase(state: string, source?: SampleRoom | null): AssignCase {
  const wantReassign = state === 'doi';
  const room = source?.room.status === 1 ? { ...source.room } : opRoom(wantReassign ? 12 : 13);
  const reassign = !!room.roomCode;
  const type = room.roomTypeName ?? '';
  let rooms = [free(104, '104', 'Tầng 1', 'Khu A', 3, true, room.roomTypeId, type), free(106, '106', 'Tầng 1', 'Khu A', 2, false, room.roomTypeId, type), free(210, '210', 'Tầng 2', 'Khu B', 0, false, room.roomTypeId, type), free(305, '305', 'Tầng 3', 'Khu B', 1, false, room.roomTypeId, type)];
  if (state === 'het-phong') rooms = [];
  if (reassign && state !== 'het-phong') rooms = [free(room.roomId!, room.roomCode!, 'Tầng 2', 'Khu A', 2, false, room.roomTypeId, type), ...rooms];
  return {
    room, reassign, rooms, available: state === 'vuot-ton' ? -1 : state === 'het-phong' ? 0 : rooms.length, pick: reassign && rooms.length ? room.roomId! : null,
    note: state === 'loi-may-chu' ? 'Phòng 104 vừa được đơn BK-2026-00019 giữ. Bấm «Làm mới» rồi chọn phòng khác.' : null,
  };
}

// ───────────── 2. CHECK-IN ─────────────

export interface CheckInCase { room: ReservationRoomDTO; pre: ReservationCheckInPrecheckDTO }

export function checkInCase(state: string, source?: SampleRoom | null): CheckInCase {
  const room = source?.room.status === 1 && source.room.roomCode ? { ...source.room } : opRoom(12);
  const warn = state === 'canh-bao';
  const base = opGuests(12).map((g) => ({ ...g, reservationRoomId: room.id, documentState: 'Enough' as const, documentReason: null, identificationCard: g.identificationCard ?? '079190002211' }));
  const guests: ReservationGuestDTO[] = state === 'dong-khach'
    ? [...base, ...['Lê Gia Hân', 'Lê Gia Khang', 'Nguyễn Thị Phương Thảo Quỳnh Anh'].map((fullName, i) => ({ ...base[0], id: 90 + i, customerId: 90 + i, fullName }))]
    : warn ? [base[0]] : base;
  const blocked = state === 'thieu-giay-to' || state === 'tam-giu';
  const pre: ReservationCheckInPrecheckDTO = {
    reservationRoomId: room.id, canCheckIn: !blocked, systemDate: SYSTEM_DATE, expectedRoomId: room.roomId, openGuestPanel: state === 'thieu-giay-to',
    blockCode: blocked ? (state === 'tam-giu' ? 'DON_TAM_GIU' : 'THIEU_GIAY_TO') : null,
    blockMessage: state === 'thieu-giay-to'
      ? 'Khách thiếu giấy tờ: Lê Minh Quân (thiếu số giấy tờ). Hãy bổ sung giấy tờ của khách hoặc tick Không có giấy tờ rồi Check-in lại.'
      : state === 'tam-giu' ? 'Đơn đang tạm giữ, hãy xác nhận đặt phòng trước khi Check-in' : null,
    warnings: warn ? [
      `Phòng ${room.roomCode} chưa sạch (trạng thái buồng phòng: Đang dọn)`,
      `Phòng ${room.roomCode} có 1 khách đã gán, ít hơn số khách đặt (3 người lớn, 0 trẻ em)`,
      'Ngày hệ thống 01/12/2026 trễ 2 ngày so với ngày đồng hồ 03/12/2026. Hãy Đóng ngày; Check-in vẫn ghi theo ngày hệ thống',
    ] : [],
    guests, consentCandidateIds: [guests[0].customerId],
    vipGuests: warn || state === 'vip' ? [{ customerId: guests[0].customerId, fullName: guests[0].fullName, guestClassName: 'VIP', isOrderer: false }] : [],
    defaultActualCheckInTime: at(SYSTEM_DATE, warn ? '10:40' : '14:10'), checkInTimeStandard: '14:00',
  };
  return { room, pre };
}

// ───────────── 3. CHECK-OUT ─────────────

export interface CheckOutCase { room: ReservationRoomDTO; pre: ReservationCheckOutPrecheckDTO; canShorten: boolean }

const bill = (folioName: string, page: number, balance: number, hasDeposit = false): ReservationBillDTO => ({ folioReservationRoomId: 11, folioName, page, balance, hasDeposit });

export function checkOutCase(state: string, source?: SampleRoom | null): CheckOutCase {
  const fromDetail = source?.room.status === 3 ? source.room : null;
  const early = state === 'roi-som' || state === 'khong-quyen';
  const sameDay = state === 'trong-ngay';
  const hourly = state === 'theo-gio';
  const owe = state === 'con-no';
  const base = { ...(fromDetail ?? opRoom(11)) };
  const checkIn = hourly || sameDay ? at(SYSTEM_DATE, '09:00') : at(addDays(SYSTEM_DATE, -2), '14:00');
  const checkOut = hourly ? at(SYSTEM_DATE, '12:00') : at(addDays(SYSTEM_DATE, early ? 3 : sameDay ? 1 : 0), '12:00');
  const room: ReservationRoomDTO = {
    ...base, rentalType: hourly ? 1 : 0, checkInTime: checkIn, checkOutTime: checkOut, actualCheckInTime: hourly || sameDay ? at(SYSTEM_DATE, '09:05') : at(addDays(SYSTEM_DATE, -2), '13:40'),
    nights: hourly ? 0 : early ? 5 : sameDay ? 1 : 2,
  };
  const code = room.roomCode ?? '101';
  const pre: ReservationCheckOutPrecheckDTO = {
    reservationRoomId: room.id, reservationId: 4, bookingReference: BOOKING_REF, expectedRoomId: room.roomId, roomCode: code, roomTypeName: room.roomTypeName, rentalType: room.rentalType,
    systemDate: SYSTEM_DATE, checkInTime: room.checkInTime, checkOutTime: room.checkOutTime, checkOutTimeStandard: '12:00', defaultCheckOutTime: at(SYSTEM_DATE, hourly ? '12:20' : '11:35'),
    actualTimeLocked: hourly, isEarlyDeparture: early, earlyCheckOutDate: early ? addDays(SYSTEM_DATE, 1) : null, earlyCutNights: early ? 2 : 0, canSameDayCheckout: sameDay,
    bills: owe ? [bill(`P.${code}`, 1, 850000), bill(`P.${code}`, 2, 120000)] : [],
    blocks: owe ? ['Còn 2 bill có số dư khác 0 (tổng 970.000). Thu hoặc hoàn tiền ở Folio rồi tải lại.', 'Chưa ghi tiền phòng đêm 30/11/2026.'] : [],
    warnings: owe ? ['Buồng phòng đã đánh dấu Đã kiểm lúc 11:20'] : [],
    blockCode: state === 'chan' ? 'ERR-STATE' : null,
    blockMessage: state === 'chan' ? 'Phòng-đơn không còn ở trạng thái Đang ở (đã Check-out lúc 10:15). Đóng hộp rồi tải lại đơn.' : null,
    roomFeeEnough: hourly ? null : !owe, chargedNightCount: owe ? 1 : sameDay ? 0 : 2, missingNights: owe ? [addDays(SYSTEM_DATE, -1)] : [], roomHourTotal: hourly ? 360000 : null,
  };
  return { room, pre, canShorten: state !== 'khong-quyen' };
}

// ───────────── 4. ĐỔI PHÒNG ─────────────

export interface MoveCase { room: ReservationRoomDTO; rooms: ReservationEmptyRoomDTO[]; pick: number | null; note: string | null }

export function moveCase(state: string, source?: SampleRoom | null): MoveCase {
  const room = source?.room.status === 3 ? { ...source.room } : opRoom(11);
  const rooms = state === 'het-phong' ? [] : [
    free(304, '304', 'Tầng 3', 'Khu A', 3, true, room.roomTypeId, room.roomTypeName ?? ''), free(103, '103', 'Tầng 1', 'Khu A', 2, false, room.roomTypeId, room.roomTypeName ?? ''),
    free(405, '405', 'Tầng 4', 'Khu B', 0, false, 99, 'Suite gia đình'), free(206, '206', 'Tầng 2', 'Khu B', 2, false, 98, 'Superior'),
  ];
  return {
    room, rooms, pick: state === 'khac-loai' || state === 'loi-may-chu' ? 405 : state === 'cung-loai' ? 304 : null,
    note: state === 'loi-may-chu' ? 'Phòng 405 đang có khách (đơn BK-2026-00019). Bấm «Làm mới» rồi chọn phòng khác.' : null,
  };
}

// ───────────── 5. HUỶ / KHÁCH KHÔNG ĐẾN ─────────────

export interface CancelCase { room: ReservationRoomDTO; mode: 'cancel' | 'noShow'; pre: ReservationCancelPrecheckDTO; feePosted: { amount: number; tx: string } | null }

export function cancelCase(state: string, source?: SampleRoom | null): CancelCase {
  const room = source?.room.status === 1 ? { ...source.room } : opRoom(12);
  const mode = state === 'khong-den' || state === 'khong-den-som' ? 'noShow' as const : 'cancel' as const;
  const deposit = state === 'co-coc' || state === 'da-ghi-phi';
  const posted = state === 'da-ghi-phi';
  const code = room.roomCode ?? '';
  const label = code ? `P.${code}` : 'Chưa xếp';
  const pre: ReservationCancelPrecheckDTO = {
    reservationRoomId: room.id, reservationId: 4, bookingReference: BOOKING_REF, roomCode: room.roomCode, systemDate: SYSTEM_DATE,
    checkInTime: state === 'khong-den-som' ? at(addDays(SYSTEM_DATE, 3), '14:00') : room.checkInTime,
    bills: deposit ? (posted ? [bill(label, 1, -700000, true)] : [bill(label, 1, -1000000, true)]) : [],
    hasCancelFeeBinding: state !== 'chua-cau-hinh-phi', isHold: state === 'tam-giu', isCreator: state !== 'tam-giu', reasonRequired: state === 'tam-giu', noShowAllowed: state !== 'khong-den-som',
    defaultFolioReservationRoomId: room.id, defaultPage: 1, suggestedFee: deposit && !posted ? 1000000 : 0, blocks: [], blockCode: null, blockMessage: null,
  };
  return { room, mode, pre, feePosted: posted ? { amount: 300000, tx: 'GD-2012' } : null };
}

// ───────────── 6. HOÀN TÁC ─────────────

export interface UndoCase { room: ReservationRoomDTO; pre: ReservationUndoPrecheckDTO; noShow: boolean }

/** Ca theo loại hoàn tác; bấm từ bảng phòng thì loại suy từ trạng thái phòng đang chọn. */
export function undoCase(state: string, source?: SampleRoom | null): UndoCase {
  const kind = state === 'check-out' ? 'UndoCheckOut' as const : state === 'huy' || state === 'khong-den' || state === 'canh-bao' ? 'UndoCancel' as const : 'UndoCheckIn' as const;
  const status = kind === 'UndoCheckIn' ? 3 : kind === 'UndoCheckOut' ? 4 : state === 'khong-den' ? 0 : 2;
  const room = { ...(source && source.room.status === status ? source.room : opRoom(kind === 'UndoCancel' ? 12 : 11)), status };
  const code = room.roomCode ?? '';
  const pre: ReservationUndoPrecheckDTO = {
    reservationRoomId: room.id, reservationId: 4, bookingReference: BOOKING_REF, kind, status, expectedRoomId: room.roomId, roomCode: room.roomCode,
    checkInTime: room.checkInTime, checkOutTime: room.checkOutTime,
    actualCheckInTime: kind === 'UndoCancel' ? null : at(SYSTEM_DATE, '13:05'), actualCheckOutTime: kind === 'UndoCheckOut' ? at(SYSTEM_DATE, '11:40') : null,
    statusChangedAt: at(SYSTEM_DATE, '13:05'), undoWithinMinutes: 30, systemDate: SYSTEM_DATE, available: state !== 'chan',
    blockCode: state === 'chan' ? 'CON_GIAO_DICH' : null,
    blockMessage: state === 'chan' ? 'Còn giao dịch tiền phòng và dịch vụ đã ghi của phòng này (2 giao dịch, 1.450.000). Huỷ các giao dịch ở Folio rồi bấm «Tải lại».' : null,
    warnings: state === 'canh-bao' ? [`Phòng ${code} đã có đơn BK-2026-00019 giữ: hoàn tác sẽ bỏ gán phòng để xếp lại.`] : [],
  };
  return { room, pre, noShow: state === 'khong-den' };
}

// ───────────── 7. THAO TÁC HÀNG LOẠT ─────────────

export interface BatchRoom { id: number; room: string; type: string; stay: ReservationRoomDTO; status: number; guest: string }
export interface BatchCase {
  op: BatchOp; step: 'params' | 'preview' | 'result'; rooms: BatchRoom[]; preview: BatchPreviewDTO | null; result: BatchResultDTO | null; maxBatch: number; roomCount: number;
}

const TYPES = ['Standard đôi', 'Superior', 'Deluxe', 'Suite gia đình'];
const NAMES = ['Lê Minh Quân', 'Phạm Thu Trang', 'Đặng Minh Tuấn', 'Võ Ngọc Hà', 'Nguyễn Quốc Khánh', 'Trần Thị Bích'];

function batchRooms(n: number, status: number): BatchRoom[] {
  const seed = opRoom(12);
  return Array.from({ length: n }, (_, i) => {
    const code = i < n - 1 || n < 3 ? `${2 + Math.floor(i / 8)}${String((i % 8) + 1).padStart(2, '0')}` : '';
    return { id: 300 + i, room: code, type: TYPES[i % TYPES.length], stay: { ...seed, id: 300 + i }, status, guest: i % 5 === 4 ? '' : NAMES[i % NAMES.length] };
  });
}

function previewRows(op: BatchOp, rooms: readonly BatchRoom[]): BatchPreviewRowDTO[] {
  const money = op === BATCH_OP.Cancel || op === BATCH_OP.NoShow;
  return rooms.map((r, i) => {
    const level = i === 1 ? BATCH_LEVEL.Warning : i === 2 ? BATCH_LEVEL.Block : BATCH_LEVEL.Valid;
    const message = level === BATCH_LEVEL.Warning
      ? (money ? 'Phòng cuối của đơn: huỷ xong đơn chuyển sang Huỷ.' : `Phòng ${r.room} chưa sạch (trạng thái buồng phòng: Bẩn)`)
      : level === BATCH_LEVEL.Block ? (money ? 'Còn số dư bill P.' + r.room + ' trang 1: -500.000' : 'Khách thiếu giấy tờ: Đặng Minh Tuấn (thiếu số giấy tờ).') : '';
    return {
      itemNo: i + 1, reservationRoomId: r.id, roomCode: r.room || null, roomTypeId: i % TYPES.length + 1, level, warnings: [], message,
      code: level === BATCH_LEVEL.Block ? (money ? 'SO_DU_BILL' : 'THIEU_GIAY_TO') : null, balance: money ? (level === BATCH_LEVEL.Block ? -500000 : 0) : null, feeAmount: null,
    };
  });
}

function preview(op: BatchOp, rooms: readonly BatchRoom[]): BatchPreviewDTO {
  const rows = previewRows(op, rooms);
  const money = op === BATCH_OP.Cancel || op === BATCH_OP.NoShow;
  return {
    reservationId: 4, bookingReference: BOOKING_REF, operationType: op, systemDate: SYSTEM_DATE, hasCancelFeeBinding: true, reasonRequired: money && rows.length > 1,
    rows, warnings: rows.length > 1 ? [money ? 'Phòng cuối của đơn (1 dòng)' : 'Phòng chưa sạch (1 dòng)'] : [], runnableCount: rows.filter((r) => r.level < BATCH_LEVEL.Block).length,
  };
}

function result(op: BatchOp, rooms: readonly BatchRoom[], status: number): BatchResultDTO {
  const bad = status !== BATCH_STATUS.Completed;
  const stopped = status === BATCH_STATUS.StoppedByDayError;
  const items = rooms.map((r, i) => {
    const res = !bad ? BATCH_RESULT.Processed : stopped ? (i < 2 ? BATCH_RESULT.Processed : BATCH_RESULT.NotProcessed) : i === 2 ? BATCH_RESULT.Error : BATCH_RESULT.Processed;
    return {
      batchId: 7, itemNo: i + 1, reservationRoomId: r.id, roomCode: r.room || null, result: res,
      resultCode: res === BATCH_RESULT.Error ? 'THIEU_GIAY_TO' : res === BATCH_RESULT.NotProcessed ? 'ERR-DAY' : null,
      message: res === BATCH_RESULT.Error ? 'Khách thiếu giấy tờ: Đặng Minh Tuấn (thiếu số giấy tờ).' : null, feeAmount: op === BATCH_OP.Cancel && res === BATCH_RESULT.Processed ? 200000 : null,
    };
  });
  const count = (x: number): number => items.filter((i) => i.result === x).length;
  return {
    batchIds: [7], operationType: op, reservationId: 4, status, expectedDate: SYSTEM_DATE, currentSystemDate: stopped ? addDays(SYSTEM_DATE, 1) : SYSTEM_DATE,
    processed: count(BATCH_RESULT.Processed), skipped: 0, held: 0, errors: count(BATCH_RESULT.Error), notProcessed: count(BATCH_RESULT.NotProcessed),
    runningElsewhere: false, items, isDuplicate: false, resultCode: 'OK',
  };
}

/** `picked` = phòng đã tick ở lưới bản mẫu (mở từ «Thao tác lô»). */
export function batchCase(state: string, picked?: readonly SampleRoom[] | null, wanted?: BatchOp): BatchCase {
  const byState: Record<string, BatchOp> = { 'check-out': BATCH_OP.CheckOut, 'doi-ngay-tra': BATCH_OP.ChangeCheckOutDate, 'them-phong': BATCH_OP.AddRooms, 'xem-truoc-huy': BATCH_OP.Cancel, 'huy': BATCH_OP.Cancel };
  const op = wanted ?? byState[state] ?? BATCH_OP.CheckIn;
  const count = state === 'dong-phong' ? 34 : 4;
  const status = op === BATCH_OP.CheckOut ? 3 : 1;
  const rooms = picked?.length
    ? picked.map((p) => ({ id: p.room.id, room: p.room.roomCode ?? '', type: p.room.roomTypeName ?? '', stay: p.room, status: p.room.status, guest: p.room.representativeGuestName ?? '' }))
    : batchRooms(count, status);
  const step = state === 'xem-truoc' || state === 'xem-truoc-huy' ? 'preview' as const : state === 'ket-qua' || state === 'ket-qua-loi' || state === 'dung-do-doi-ngay' ? 'result' as const : 'params' as const;
  const resultStatus = state === 'ket-qua' ? BATCH_STATUS.Completed : state === 'dung-do-doi-ngay' ? BATCH_STATUS.StoppedByDayError : BATCH_STATUS.CompletedWithErrors;
  return {
    op, step, rooms, maxBatch: 100, roomCount: 4,
    preview: step === 'preview' ? preview(op, rooms) : null, result: step === 'result' ? result(op, rooms, resultStatus) : null,
  };
}

export function batchPreview(op: BatchOp, rooms: readonly BatchRoom[]): BatchPreviewDTO { return preview(op, rooms); }
export function batchResult(op: BatchOp, rooms: readonly BatchRoom[], status: number = BATCH_STATUS.Completed): BatchResultDTO { return result(op, rooms, status); }

export const ADD_ROOM_TYPES = TYPES.map((name, i) => ({ id: i + 1, name }));

// ───────────── 9. GỢI Ý XẾP PHÒNG ─────────────

export interface SuggestLine { no: number; id: number; type: string; stay: ReservationRoomDTO; roomId: number | null; roomCode: string; isConnected: boolean; missing: boolean; checked: boolean; options: { id: number; name: string }[] | null }
export interface SuggestCase { lines: SuggestLine[]; unassigned: number; suggestion: SuggestionDTO | null }

export function suggestCase(state: string): SuggestCase {
  const count = state === 'dong-phong' ? 26 : state === 'het-phong' ? 0 : 6;
  const missingFrom = state === 'du-phong' ? count : count - 1;
  const seed = opRoom(13);
  const lines: SuggestLine[] = Array.from({ length: count }, (_, i) => {
    const missing = i >= missingFrom;
    const code = `${3 + Math.floor(i / 8)}${String((i % 8) + 1).padStart(2, '0')}`;
    return {
      no: i + 1, id: 400 + i, type: TYPES[i < 3 ? 0 : i < 5 ? 1 : 2], stay: { ...seed, id: 400 + i }, roomId: missing ? null : 1000 + i, roomCode: missing ? '' : code,
      isConnected: i === 0 || i === 1, missing, checked: !missing, options: null,
    };
  });
  if (state === 'trung-phong' && lines.length > 1) lines[1] = { ...lines[1], roomId: lines[0].roomId, roomCode: lines[0].roomCode, isConnected: false, options: roomChoices(lines) };
  return { lines, unassigned: count, suggestion: null };
}

export function roomChoices(lines: readonly SuggestLine[]): { id: number; name: string }[] {
  return [...lines.filter((l) => !!l.roomId).map((l) => ({ id: l.roomId!, name: l.roomCode })), { id: 2001, name: '501' }, { id: 2002, name: '502' }];
}
