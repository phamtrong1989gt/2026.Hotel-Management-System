// room-plan.util.ts — HÀM THUẦN của Sơ đồ phòng (không Angular / DOM; test node `scripts/tests/room-plan-util.test.mjs`): dải ngày của Lịch, trạng thái MỘT ô (phòng × ngày), ô đếm kiêm bộ lọc → truy vấn GetRooms, khung giờ nhận / trả từ khoảng ô đã chọn, dựng lệnh K02, phân loại phản hồi.
// Mọi luật cite mã nguồn (R-05-01-… / R-05-02-… / R-05-04-…). Chỉ `import type` + import tương đối (bộ nạp test).

import type {
  CreateReservationByRoomCommand, RoomPlanBarDTO, RoomPlanBlockSpanDTO, RoomPlanContextDTO, RoomPlanCountsDTO, RoomPlanFilterQuery, RoomPlanGroupDTO,
  RoomPlanRoomCheckDTO, RoomPlanRoomDTO, RoomPlanRoomsQuery,
} from './room-plan.model';
import { buildCreatePayload, cleaned } from '../reservation/reservation.form.util';

const DAY_MS = 86_400_000;

// ── Ngày ─────────────────────────────────────────────────────────────────────

/** Mốc UTC của 'yyyy-MM-dd' (cộng trừ ngày không lệch múi giờ). */
function utcOf(iso: string): number {
  const [y, m, d] = iso.split('-').map(Number);
  return Date.UTC(y, m - 1, d);
}

/** Giá trị ngày (Date địa phương của ct-date / chuỗi bắt đầu 'yyyy-MM-dd') ⇒ 'yyyy-MM-dd'; trống / hỏng ⇒ null. */
export function isoDate(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const p = (n: number) => String(n).padStart(2, '0');
    return `${String(value.getFullYear()).padStart(4, '0')}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  const match = typeof value === 'string' ? /^(\d{4}-\d{2}-\d{2})/.exec(value) : null;
  return match ? match[1] : null;
}

/** Cộng số ngày vào 'yyyy-MM-dd'. */
export function addDays(iso: string, days: number): string {
  return new Date(utcOf(iso) + days * DAY_MS).toISOString().slice(0, 10);
}

/** Số ngày từ `a` tới `b` (b − a). */
export function daysBetween(a: string, b: string): number {
  return Math.round((utcOf(b) - utcOf(a)) / DAY_MS);
}

/** Dải ngày của Lịch: `days` ngày bắt đầu từ `fromIso` (R-05-01-18 — 7 / 15 / 31). */
export function dayRange(fromIso: string, days: number): string[] {
  const n = Number.isInteger(days) && days > 0 ? days : 0;
  return Array.from({ length: n }, (_, i) => addDays(fromIso, i));
}

/** 0 = Chủ nhật … 6 = Thứ bảy. */
export function weekdayOf(iso: string): number {
  return new Date(utcOf(iso)).getUTCDay();
}

/** Thứ Bảy / Chủ nhật (tiêu đề ngày nền khác — F-05-01 M1). */
export function isWeekend(iso: string): boolean {
  const d = weekdayOf(iso);
  return d === 0 || d === 6;
}

/** 'dd/MM'. */
export function shortDate(iso: string | null | undefined): string {
  return iso ? `${iso.slice(8, 10)}/${iso.slice(5, 7)}` : '';
}

/** 'dd/MM/yyyy' (trống ⇒ ''). */
export function displayDate(iso: string | null | undefined): string {
  return iso ? `${iso.slice(8, 10)}/${iso.slice(5, 7)}/${iso.slice(0, 4)}` : '';
}

/** 'dd/MM/yyyy HH:mm' từ chuỗi ISO máy chủ (không đổi múi giờ). */
export function displayDateTime(iso: string | null | undefined): string {
  if (!iso) return '';
  const time = /T(\d{2}:\d{2})/.exec(iso)?.[1] ?? '';
  return `${displayDate(iso)}${time ? ' ' + time : ''}`;
}

/** Kẹp ngày đầu vào cận D ± 366 do máy chủ trả (R-05-01-18); thiếu cận ⇒ giữ nguyên. */
export function clampFrom(fromIso: string, minIso: string | null | undefined, maxIso: string | null | undefined): string {
  const min = isoDate(minIso);
  const max = isoDate(maxIso);
  if (min && fromIso < min) return min;
  if (max && fromIso > max) return max;
  return fromIso;
}

/** Nút ‹ › của Ngày đầu: lùi / tiến MỘT khoảng xem rồi kẹp cận [AI-PROPOSED: bước = khoảng xem đang chọn — SRS chỉ nói «nút ‹ ›»]. */
export function shiftFrom(fromIso: string, days: number, direction: -1 | 1, ctx: Pick<RoomPlanContextDTO, 'minFromDate' | 'maxFromDate'> | null): string {
  return clampFrom(addDays(fromIso, direction * days), ctx?.minFromDate, ctx?.maxFromDate);
}

/** Khoảng xem hợp lệ (7 / 15 / 31 — RANGE_INVALID ở máy chủ). */
export function isAllowedDays(days: unknown, allowed: readonly number[] = [7, 15, 31]): days is number {
  return typeof days === 'number' && allowed.includes(days);
}

// ── Ô đếm kiêm bộ lọc (R-05-01-25, 26 · R-05-02-17, 18) ───────────────────────

/** Năm ô NỀN (ERoomPlanStatus) — thứ tự ô đếm. */
export const BASE_TILES = [
  { key: 'vacant', status: 0 }, { key: 'occupied', status: 1 }, { key: 'reserved', status: 2 }, { key: 'outOfOrder', status: 3 }, { key: 'dueOut', status: 4 },
] as const;
/** Năm ô BUỒNG PHÒNG (EHousekeepingStatus) — Bảng phòng; Lịch chỉ dùng «Bẩn». */
export const HOUSEKEEPING_TILES = [
  { key: 'dirty', status: 0 }, { key: 'cleaning', status: 1 }, { key: 'clean', status: 2 }, { key: 'inspected', status: 3 }, { key: 'doNotDisturb', status: 4 },
] as const;
/** Khoá ô «Cần dọn gấp» (giao — R-05-02-18). */
export const URGENT_TILE = 'urgentClean';

export type TileKey = (typeof BASE_TILES)[number]['key'] | (typeof HOUSEKEEPING_TILES)[number]['key'] | typeof URGENT_TILE;
export type TileState = Record<TileKey, boolean>;

/** Mặc định: năm ô nền BẬT, ô buồng phòng + Cần dọn gấp TẮT (F-05-01 M1, F-05-02 M1). */
export function defaultTiles(): TileState {
  return {
    vacant: true, occupied: true, reserved: true, outOfOrder: true, dueOut: true,
    dirty: false, cleaning: false, clean: false, inspected: false, doNotDisturb: false, urgentClean: false,
  };
}

/** Mở từ đường dẫn của NA-35: hộp chọn nền chỉ bật Hỏng, các ô còn lại tắt (F-05-02 M1). */
export function outOfOrderOnlyTiles(): TileState {
  const t = defaultTiles();
  for (const b of BASE_TILES) t[b.key] = b.key === 'outOfOrder';
  return t;
}

/**
 * Tham số hộp chọn cho GetRooms: nhóm nền lấy HỢP (đủ năm ⇒ vắng = không hạn chế) · nhóm buồng phòng lấy hợp (rỗng = không hạn chế) · Cần dọn gấp ⇒ giao.
 * Lịch (`calendar`) chỉ có ô «Bẩn» trong nhóm buồng phòng (R-05-01-26). Không ô nền nào bật ⇒ `null` = KHÔNG gọi máy chủ, lưới rỗng (máy chủ coi danh sách rỗng là «không hạn chế»).
 */
export function tileParams(tiles: TileState, calendar: boolean): Pick<RoomPlanRoomsQuery, 'baseStatuses' | 'housekeepingStatuses' | 'urgentOnly'> | null {
  const base = BASE_TILES.filter((b) => tiles[b.key]).map((b) => b.status);
  if (base.length === 0) return null;
  const hk = HOUSEKEEPING_TILES.filter((h) => (calendar ? h.key === 'dirty' : true) && tiles[h.key]).map((h) => h.status);
  return {
    baseStatuses: base.length === BASE_TILES.length ? null : base,
    housekeepingStatuses: hk,
    urgentOnly: !calendar && tiles.urgentClean,
  };
}

/** Bật / tắt một ô (Tổng không bấm được — không có khoá). Trả bản MỚI. */
export function toggleTile(tiles: TileState, key: TileKey): TileState {
  return { ...tiles, [key]: !tiles[key] };
}

/** Số của một ô đếm (0 khi chưa tải — vẽ đủ ô, không skeleton). */
export function tileCount(counts: RoomPlanCountsDTO | null | undefined, key: TileKey | 'total'): number {
  return Number(counts?.[key as keyof RoomPlanCountsDTO] ?? 0) || 0;
}

/** Bộ lọc chung đã chuẩn hoá (mảng số, mã đặt phòng cắt khoảng trắng; trống ⇒ null). */
export function filterQuery(value: { roomTypeIds?: unknown; zoneIds?: unknown; floorIds?: unknown; bookingReference?: unknown }, calendar: boolean): RoomPlanFilterQuery {
  const ids = (v: unknown) => (Array.isArray(v) ? v.map(Number).filter((n) => Number.isInteger(n) && n > 0) : []);
  const ref = typeof value.bookingReference === 'string' ? value.bookingReference.trim() : '';
  return {
    roomTypeIds: ids(value.roomTypeIds),
    zoneIds: calendar ? [] : ids(value.zoneIds),
    floorIds: calendar ? [] : ids(value.floorIds),
    bookingReference: !calendar && ref ? ref : null,
  };
}

/** Mã đặt phòng của ô lọc: trống hợp lệ; có chữ thì 2–20 ký tự (R-05-02-29). Trả khoá lỗi hoặc null. */
export function bookingRefError(value: unknown): string | null {
  const ref = typeof value === 'string' ? value.trim() : '';
  if (!ref) return null;
  return ref.length < 2 ? 'bookingRefShort' : ref.length > 20 ? 'bookingRefLong' : null;
}

/** Truy vấn GetRooms của MỘT nhóm (tầng hoặc nhóm ngoài tập cho thuê) — `null` khi hộp chọn nền trống (không gọi). Lịch gửi FromDate + Days để nhận thanh đơn. */
export function buildRoomsQuery(
  filter: RoomPlanFilterQuery, tiles: TileState, group: { floorId: number | null; outOfSet: boolean }, pageIndex: number, pageSize: number,
  calendar: { fromDate: string; days: number } | null,
): RoomPlanRoomsQuery | null {
  const p = tileParams(tiles, calendar !== null);
  if (!p) return null;
  return {
    ...filter,
    floorId: group.outOfSet ? null : group.floorId,
    outOfSet: group.outOfSet,
    baseStatuses: p.baseStatuses,
    housekeepingStatuses: p.housekeepingStatuses,
    urgentOnly: p.urgentOnly,
    fromDate: calendar?.fromDate ?? null,
    days: calendar?.days ?? null,
    pageIndex: Math.max(1, Math.trunc(pageIndex) || 1),
    pageSize: Math.min(Math.max(1, Math.trunc(pageSize) || 50), 50),
  };
}

/** Tham số query string cho HttpClient (mảng ⇒ khoá lặp; null / rỗng bỏ). */
export function toHttpParams(query: object): Record<string, string | number | boolean | (string | number)[]> {
  const out: Record<string, string | number | boolean | (string | number)[]> = {};
  for (const [k, v] of Object.entries(query)) {
    if (v === null || v === undefined || v === '') continue;
    if (Array.isArray(v)) { if (v.length) out[k] = v as (string | number)[]; continue; }
    out[k] = v as string | number | boolean;
  }
  return out;
}

// ── Nhóm khu ▸ tầng (R-05-01-38, UI-05-01-6) ─────────────────────────────────

export interface RoomPlanZoneView { zoneId: number; zoneName: string; roomCount: number; floors: RoomPlanGroupDTO[]; }

/** Gom nhóm tầng theo khu (giữ thứ tự máy chủ: Zone.Code, Floor.Order). */
export function zonesOf(groups: readonly RoomPlanGroupDTO[] | null | undefined): RoomPlanZoneView[] {
  const out: RoomPlanZoneView[] = [];
  for (const g of groups ?? []) {
    let z = out.find((x) => x.zoneId === g.zoneId);
    if (!z) { z = { zoneId: g.zoneId, zoneName: g.zoneName, roomCount: 0, floors: [] }; out.push(z); }
    z.floors.push(g);
    z.roomCount += g.roomCount;
  }
  return out;
}


/** Đọc trang phân trang từ phong bì Gradus `{ data, totalRecord }`. */
export function readPage<T>(res: unknown): { items: T[]; total: number } {
  const env = (res !== null && typeof res === 'object' ? res : {}) as { data?: unknown; totalRecord?: unknown };
  const items = Array.isArray(env.data) ? (env.data as T[]) : [];
  const total = typeof env.totalRecord === 'number' ? env.totalRecord : items.length;
  return { items, total };
}

// ── Ô của Lịch (phòng × ngày) — R-05-01-19…22, 32; R-05-04-4 ─────────────────

export type CellKind = 'bar' | 'block' | 'past' | 'free';

export interface RoomPlanCell {
  kind: CellKind;
  /** Thanh đơn phủ ô (ưu tiên Checkin > Booked > Checkout). */
  bar: RoomPlanBarDTO | null;
  block: RoomPlanBlockSpanDTO | null;
  /** Ô bấm được để chọn tạo đơn (trống, không khoá, ngày ≥ D, phòng trong tập cho thuê). */
  bookable: boolean;
  /** Ô đầu của thanh đơn (hiện nhãn), ô sau chỉ tô nền. */
  barStart: boolean;
}

/** Ngày `day` có thuộc thanh đơn không: thuê ngày phủ các ĐÊM [ngày nhận, ngày trả); thuê giờ phủ ngày nhận (R-05-01-19, 20). */
export function barCovers(bar: Pick<RoomPlanBarDTO, 'rentalType' | 'checkInTime' | 'checkOutTime'>, day: string): boolean {
  const from = bar.checkInTime.slice(0, 10);
  const to = bar.checkOutTime.slice(0, 10);
  if (bar.rentalType === 1 || to <= from) return day === from;
  return day >= from && day < to;
}

/** Ngày `day` có nằm trong khoá hiệu lực không (VW-07 nửa mở [EffectiveFrom, EffectiveTo); EffectiveTo trống = chưa kết thúc). */
export function blockCovers(block: Pick<RoomPlanBlockSpanDTO, 'effectiveFrom' | 'effectiveTo'>, day: string): boolean {
  const from = block.effectiveFrom.slice(0, 10);
  const to = block.effectiveTo ? block.effectiveTo.slice(0, 10) : null;
  return day >= from && (to === null || day < to);
}

const BAR_RANK: Record<number, number> = { 3: 0, 1: 1, 4: 2 };

/** Trạng thái MỘT ô của Lịch. Phòng ngoài tập cho thuê không bao giờ bấm chọn được (R-05-04-36). */
export function cellOf(room: Pick<RoomPlanRoomDTO, 'bars' | 'blockSpans' | 'outOfSetReason'>, day: string, systemDate: string | null | undefined): RoomPlanCell {
  const bars = (room.bars ?? []).filter((b) => barCovers(b, day)).sort((a, b) => (BAR_RANK[a.status] ?? 9) - (BAR_RANK[b.status] ?? 9));
  const bar = bars[0] ?? null;
  if (bar) return { kind: 'bar', bar, block: null, bookable: false, barStart: day === bar.checkInTime.slice(0, 10) };
  const block = (room.blockSpans ?? []).find((s) => blockCovers(s, day)) ?? null;
  if (block) return { kind: 'block', bar: null, block, bookable: false, barStart: false };
  const d = isoDate(systemDate);
  if (!d || day < d) return { kind: 'past', bar: null, block: null, bookable: false, barStart: false };
  return { kind: 'free', bar: null, block: null, bookable: room.outOfSetReason === null || room.outOfSetReason === undefined, barStart: false };
}


/**
 * Nhãn thanh đơn: Theo đoàn = tên đặt phòng (đoàn) → tên người đặt → tên đối tác → mã đặt phòng (lễ tân nhận ra khách trước, công ty sau, mã cuối cùng);
 * Theo trạng thái = mã đặt phòng (R-05-01-28, 30; dev 2026-12-24 chốt review UX D6a). Tooltip của thanh đơn giữ nguyên tám mục.
 */
export function barLabel(bar: RoomPlanBarDTO, colorMode: 'group' | 'status'): string {
  if (colorMode === 'status') return bar.bookingReference;
  return bar.bookingName?.trim() || bar.ordererFullName?.trim() || bar.partnerName?.trim() || bar.bookingReference;
}

/** Giờ «HH:mm» hợp lệ ⇒ giữ; còn lại ⇒ mặc định. */
function hhmm(value: string | null | undefined, fallback: string): string {
  return typeof value === 'string' && /^\d{2}:\d{2}/.test(value) ? value.slice(0, 5) : fallback;
}

/**
 * Khung giờ của hộp M5 từ vùng chọn (F-05-04 luồng bước 3; OQ-M05-038):
 *  - Theo ngày: nhận = ngày ô đầu + giờ chuẩn nhận; trả = ngày SAU ô cuối + giờ chuẩn trả (mỗi ô = một đêm);
 *  - Theo giờ: ô đầu là D ⇒ giờ hiện tại cắt giây, sau D ⇒ giờ chuẩn nhận; trả = nhận + 1 giờ.
 * Trả 'yyyy-MM-ddTHH:mm'.
 */
export function stayOf(
  days: readonly string[], sel: { start: number; end: number }, rentalType: number, systemDate: string | null | undefined,
  standardIn: string | null | undefined, standardOut: string | null | undefined, now: Date | null,
): { checkIn: string; checkOut: string } | null {
  const first = days[sel.start];
  const last = days[sel.end];
  if (!first || !last) return null;
  const inTime = hhmm(standardIn, '14:00');
  if (rentalType === 1) {
    const p = (n: number) => String(n).padStart(2, '0');
    const clock = now ? `${p(now.getHours())}:${p(now.getMinutes())}` : null;   // chưa có giờ máy chủ ⇒ giờ chuẩn
    const start = `${first}T${clock && first === isoDate(systemDate) ? clock : inTime}`;
    return { checkIn: start, checkOut: addHour(start) };
  }
  return { checkIn: `${first}T${inTime}`, checkOut: `${addDays(last, 1)}T${hhmm(standardOut, '12:00')}` };
}

/**
 * Giờ SẼ LƯU của đoạn đã quét ở thang Giờ: thuê Theo ngày mà phần giờ là 00:00 thì máy chủ coi là «chưa nhập giờ» và lấy giờ chuẩn của khách sạn (`ReservationRules.StayStamp`, CF-07)
 * ⇒ đổi ngay ở hộp để người dùng thấy đúng giờ đó. `changed` = có mốc bị đổi. Thuê Theo giờ giữ nguyên.
 */
export function storedStay(
  stay: { checkIn: string; checkOut: string }, rentalType: number, standardIn: string | null | undefined, standardOut: string | null | undefined,
): { checkIn: string; checkOut: string; changed: boolean } {
  const at = (stamp: string, standard: string): string => (rentalType === 0 && stamp.endsWith('T00:00') ? `${stamp.slice(0, 10)}T${standard}` : stamp);
  const checkIn = at(stay.checkIn, hhmm(standardIn, '14:00'));
  const checkOut = at(stay.checkOut, hhmm(standardOut, '12:00'));
  return { checkIn, checkOut, changed: checkIn !== stay.checkIn || checkOut !== stay.checkOut };
}

/** 'yyyy-MM-ddTHH:mm' cộng một giờ (qua nửa đêm sang ngày sau). */
export function addHour(stamp: string): string {
  const [d, t] = stamp.split('T');
  const [h, m] = t.split(':').map(Number);
  const total = h * 60 + m + 60;
  const day = total >= 1440 ? addDays(d, 1) : d;
  const mm = total % 1440;
  return `${day}T${String(Math.floor(mm / 60)).padStart(2, '0')}:${String(mm % 60).padStart(2, '0')}`;
}

/** Date (ct-datetime) hoặc chuỗi ⇒ 'yyyy-MM-ddTHH:mm'; trống / hỏng ⇒ null. */
export function toStamp(value: unknown): string | null {
  if (value instanceof Date && !Number.isNaN(value.getTime())) {
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}T${p(value.getHours())}:${p(value.getMinutes())}`;
  }
  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}/.test(value)) return value.slice(0, 16).replace(' ', 'T');
  return null;
}

/** 'yyyy-MM-ddTHH:mm' ⇒ Date địa phương (nạp vào ct-datetime). */
export function stampToDate(stamp: string): Date {
  const [d, t] = stamp.split('T');
  const [y, m, day] = d.split('-').map(Number);
  const [h, mi] = (t ?? '00:00').split(':').map(Number);
  return new Date(y, m - 1, day, h, mi);
}

/** Giá trị năm ô thời gian của hộp tạo đơn (cùng tên ô với «Thêm mới») từ một khung 'yyyy-MM-ddTHH:mm'; Số giờ = số giờ tròn lên, tối thiểu 1. */
export function stayParts(stay: { checkIn: string; checkOut: string }): { stayFrom: Date; timeIn: string; stayTo: Date; timeOut: string; stayHours: number } {
  const hours = Math.ceil((Date.parse(stay.checkOut + ':00Z') - Date.parse(stay.checkIn + ':00Z')) / 3_600_000);
  return {
    stayFrom: stampToDate(stay.checkIn.slice(0, 10) + 'T00:00'), timeIn: stay.checkIn.slice(11, 16),
    stayTo: stampToDate(stay.checkOut.slice(0, 10) + 'T00:00'), timeOut: stay.checkOut.slice(11, 16),
    stayHours: hours > 0 ? hours : 1,
  };
}

/** Kết quả CheckRooms: phòng đạt (mã tăng dần) + câu lỗi phòng không đạt (nguyên văn máy chủ). */
export function splitChecks(rows: readonly RoomPlanRoomCheckDTO[] | null | undefined): { ok: RoomPlanRoomCheckDTO[]; rejected: string[] } {
  const list = rows ?? [];
  return {
    ok: list.filter((r) => r.bookable).sort((a, b) => a.code.localeCompare(b.code, 'vi', { numeric: true })),
    rejected: list.filter((r) => !r.bookable).map((r) => r.message || r.code),
  };
}

/** Kết quả CheckRooms có phòng bị loại vì LỊCH đổi (đã có đơn / khoá / trước D / ngoài tập) ⇒ nạp lại Lịch ở nền; chỉ ROOM_LIMIT (vượt CF-10) thì Lịch không đổi ⇒ không nạp (review #29). */
export function needsCalendarReload(rows: readonly RoomPlanRoomCheckDTO[] | null | undefined): boolean {
  return (rows ?? []).some((r) => !r.bookable && r.reasonCode !== 'ROOM_LIMIT');
}

// ── Hộp tạo đơn (M5) ─────────────────────────────────────────────────────────

/**
 * Vướng KHÔNG thuộc ô của hộp tạo đơn (khoá nút lưu — Validate = CHỈ lõi, UL31): chưa có ngày hệ thống · chưa chọn phòng · vượt CF-10.
 * Lỗi thuộc ô = validator của ô (hàm lỗi của «Thêm mới» — reservation.create.util).
 */
export function createBlockKey(roomIds: readonly number[], maxRooms: number, systemDate: string | null | undefined): 'noSystemDate' | 'noRooms' | 'roomLimit' | null {
  if (!isoDate(systemDate)) return 'noSystemDate';
  if (!roomIds.length) return 'noRooms';
  if (roomIds.length > Math.max(1, maxRooms)) return 'roomLimit';
  return null;
}

/** Một phòng của hộp: số khách + giá tay (null = theo bảng giá). */
export interface CreateDraftRoom {
  roomId: number;
  guests: unknown;
  manual: { price: number; reason: string } | null;
}

/** Bản nháp của hộp: giá trị ô (cùng tên với form «Thêm mới»; `checkInTime` / `checkOutTime` / `holdUntil` đã là chuỗi 'yyyy-MM-ddTHH:mm') + từng phòng. */
export interface CreateDraft {
  values: Record<string, unknown>;
  rooms: CreateDraftRoom[];
}

/**
 * Lệnh K02 (R-05-04-21). Phần đơn dựng bằng CHÍNH hàm của «Thêm mới» (`buildCreatePayload`: cắt khoảng trắng, trống ⇒ null, không tạm giữ ⇒ không hạn, không tiền cọc ⇒ bỏ phương thức / mã);
 * bỏ ba trường K02 không có (`lines`, `colorVisitors`, `autoMoveToMain`) và thêm phòng theo Id tăng dần, mỗi phòng số khách + giá tay riêng (thuê giờ ⇒ không giá tay — R-05-04-19).
 */
export function buildCreateCommand(d: CreateDraft, requestId: string): CreateReservationByRoomCommand {
  const { lines: _lines, colorVisitors: _color, autoMoveToMain: _auto, ...order } = buildCreatePayload(d.values, [], requestId);
  const hour = order.rentalType === 1;
  const rooms = [...d.rooms].sort((a, b) => a.roomId - b.roomId).map((r) => {
    const manual = hour ? null : r.manual;
    return {
      roomId: r.roomId,
      adults: r.guests === null || r.guests === undefined || r.guests === '' ? null : Number(r.guests),
      useManualPrice: !!manual,
      manualPrice: manual ? manual.price : null,
      manualPriceReason: manual ? cleaned(manual.reason) : null,
    };
  });
  return { ...order, roomIds: rooms.map((r) => r.roomId), rooms };
}

/** Lỗi máy chủ «Rooms[j].Adults / *ManualPrice*» ⇒ ô của ĐÚNG phòng đã gửi ở mục j (`sent` = `rooms` của lệnh); thuộc tính khác / sai dạng ⇒ null (câu lên chân hộp). */
export function roomErrorTarget(field: string | null | undefined, sent: readonly { roomId: number }[]): { roomId: number; control: 'guests' | 'manualPrice' } | null {
  const m = /^Rooms\[(\d+)\]\.(Adults|UseManualPrice|ManualPrice|ManualPrices|ManualPriceReason)$/.exec(field ?? '');
  const room = m ? sent[Number(m[1])] : undefined;
  return m && room ? { roomId: room.roomId, control: m[2] === 'Adults' ? 'guests' : 'manualPrice' } : null;
}

/** Băm 53 bit (cyrb53) — dấu nội dung lệnh trong lần chờ; KHÔNG dùng cho bảo mật. */
export function hash53(value: string): string {
  let h1 = 0xdeadbeef;
  let h2 = 0x41c6ce57;
  for (let i = 0; i < value.length; i++) {
    const ch = value.charCodeAt(i);
    h1 = Math.imul(h1 ^ ch, 2654435761);
    h2 = Math.imul(h2 ^ ch, 1597334677);
  }
  h1 = Math.imul(h1 ^ (h1 >>> 16), 2246822507) ^ Math.imul(h2 ^ (h2 >>> 13), 3266489909);
  h2 = Math.imul(h2 ^ (h2 >>> 16), 2246822507) ^ Math.imul(h1 ^ (h1 >>> 13), 3266489909);
  return (4294967296 * (2097151 & h2) + (h1 >>> 0)).toString(36);
}

/** Dấu nội dung lệnh (bỏ `requestId`; lệnh mang họ tên / điện thoại / email người đặt ⇒ chỉ lưu BĂM vào kho phiên — A-109). */
export function fingerprintOf(command: CreateReservationByRoomCommand): string {
  const copy: Record<string, unknown> = { ...command };
  delete copy['requestId'];
  return 'fp:' + hash53(JSON.stringify(Object.keys(copy).sort().map((k) => [k, copy[k] ?? null])));
}

export type OutcomeKind = 'ok' | 'dup' | 'busy' | 'room' | 'field' | 'manualForbidden' | 'blocked' | 'other';

/** Mã lỗi máy chủ khi lệnh mang giá tay mà người gọi thiếu quyền `Reservation/SetManualPrice` (= `ReservationRules.CodeManualPriceForbidden` — Reservation decisions #106 mục 4). */
export const MANUAL_PRICE_FORBIDDEN = 'MANUAL_PRICE_FORBIDDEN';

/**
 * Phân loại phản hồi K02 (lỗi CMD-01 hiện NGUYÊN VĂN, giữ hộp + dữ liệu — R-05-04-23, 25, 30, 32): `room` ⇒ nạp lại Lịch ở nền;
 * `manualForbidden` ⇒ câu i18n dưới công tắc giá thủ công (quyền bị thu giữa chừng — decisions #11).
 */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  if (ok) return code === 'ERR-DUP' ? 'dup' : 'ok';
  if (code === 'ERR-BUSY') return 'busy';
  if (code === 'ERR-ROOM' || code === 'ROOM_OUT_OF_SET' || code === 'CELL_NOT_BOOKABLE') return 'room';
  if (code === MANUAL_PRICE_FORBIDDEN) return 'manualForbidden';
  if (field) return 'field';
  return code ? 'blocked' : 'other';
}

/** Dừng sau mỗi await: màn / hộp đã huỷ, hộp «bỏ thay đổi» của lõi đang mở, hoặc khách sạn đổi giữa chừng (lessons #25). */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

/** Lượt đọc đã cũ (đã có lượt mới hơn, màn đã huỷ hoặc khách sạn đổi) ⇒ bỏ phản hồi (lessons #25). */
export function staleRead(destroyed: boolean, seq: number, latest: number, deptBefore: unknown, deptNow: unknown): boolean {
  return destroyed || seq !== latest || deptBefore !== deptNow;
}

/** Tông + icon của chín trạng thái hiển thị — sáu token của khung, hai cặp dùng chung sắc nhưng khác icon + chữ (UI-05-01-4 phương án «chỉ sáu token»). */
export function displayTone(display: number): { tone: 'error' | 'warn' | 'success' | 'info' | 'muted' | 'primary'; icon: string } {
  switch (display) {
    case 0: return { tone: 'error', icon: 'build' };
    case 1: return { tone: 'warn', icon: 'logout' };
    case 2: return { tone: 'success', icon: 'hotel' };
    case 3: return { tone: 'info', icon: 'event_available' };
    case 4: return { tone: 'warn', icon: 'cleaning_services' };
    case 5: return { tone: 'primary', icon: 'autorenew' };
    case 6: return { tone: 'success', icon: 'check_circle' };
    case 7: return { tone: 'info', icon: 'verified' };
    case 8: return { tone: 'muted', icon: 'do_not_disturb_on' };
    default: return { tone: 'muted', icon: 'help' };
  }
}

/** Ô ngày của dải «Chưa gán phòng»: «n», «n + mg» hoặc trống khi 0 (R-05-01-21, 22). */
export function unassignedText(dayCount: number, hourCount: number): string {
  const d = dayCount > 0 ? String(dayCount) : '';
  const h = hourCount > 0 ? `${hourCount}g` : '';
  return d && h ? `${d} + ${h}` : d || h;
}

