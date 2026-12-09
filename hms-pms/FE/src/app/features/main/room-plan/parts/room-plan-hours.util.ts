// room-plan-hours.util.ts — HÀM THUẦN của thang «GIỜ» của Lịch phòng (lượt 3 bản mẫu — dev góp ý #11, ui-design.md 0b #11): thanh đơn đặt theo GIỜ THẬT trong lưới phòng × ngày
// (bắt đầu tại giờ nhận, kết thúc tại giờ trả — `RoomPlanBarDTO.checkInTime / checkOutTime` 'yyyy-MM-ddTHH:mm:ss' không múi giờ, KHÔNG cần trường mới) + phát hiện ĐÈ GIỜ
// hai đơn nối tiếp cùng phòng. Không Angular / DOM: chỉ `import type` + import tương đối (bộ nạp test node).
// Vị trí tính theo NGÀY (số thực): 0 = 00:00 của ngày đầu khoảng xem, n = hết ngày cuối; thanh = [bắt đầu, kết thúc) cắt ở mép khoảng xem.
// Test node: scripts/tests/room-plan-hours.util.test.mjs.

import type { RoomPlanBarDTO, RoomPlanBlockSpanDTO, RoomPlanRoomDTO } from '../room-plan.model';

/** Trạng thái phòng-đơn tính đè giờ: 1 Đã đặt (Booked) · 3 Đang ở (Checkin). Đã trả (4) / huỷ / vắng không còn chiếm phòng nên không xét. */
export const OVERLAP_STATUSES: readonly number[] = [1, 3];

/** Hình học MỘT thanh trong khung [0, n) ngày: vị trí trái / bề rộng theo % bề rộng khung, cờ bị cắt ở mép. */
export interface BarGeometry {
  /** Vị trí trái (% khung). */
  left: number;
  /** Bề rộng (% khung). */
  width: number;
  /** Đơn bắt đầu TRƯỚC khoảng xem (cắt mép trái). */
  startsBefore: boolean;
  /** Đơn kết thúc SAU khoảng xem (cắt mép phải). */
  endsAfter: boolean;
  /** Bắt đầu / kết thúc theo ngày (số thực, chưa cắt) — để xét bề rộng. */
  start: number;
  end: number;
}

/** Một cặp đơn nối tiếp cùng phòng mà trả của đơn trước SAU nhận của đơn sau (đè giờ); trả == nhận là sát giờ, KHÔNG đè. */
export interface TimeOverlap {
  first: RoomPlanBarDTO;
  second: RoomPlanBarDTO;
  /** Số phút đè: đầu đoạn đè = nhận của đơn sau; cuối đoạn đè = trả sớm hơn trong hai đơn. */
  minutes: number;
  /** Đầu / cuối đoạn đè ('yyyy-MM-ddTHH:mm'). */
  from: string;
  to: string;
}

/** Thanh đã tính vị trí của một dòng phòng ở thang Giờ. */
export interface HourBarView extends BarGeometry {
  key: string;
  bar: RoomPlanBarDTO;
  /** Thuộc một cặp đè giờ. */
  overlap: boolean;
  /** Đủ rộng (≥ 1,2 ngày) để ghi thêm «HH:mm → HH:mm» sau tên. */
  wide: boolean;
  /** «HH:mm → HH:mm» (giờ nhận → giờ trả; ngày khác ngày của khung thì kèm «dd/MM»). */
  timeText: string;
}

/** Đoạn đè giờ đã tính vị trí. */
export interface HourOverlapView { key: string; left: number; width: number; overlap: TimeOverlap; }

/** Khoá phòng đã tính vị trí (theo ngày nguyên). */
export interface HourBlockView extends BarGeometry { key: string; block: RoomPlanBlockSpanDTO; }

/** Mọi thứ vẽ ở MỘT dòng phòng của thang Giờ. */
export interface RoomHourView { bars: HourBarView[]; overlaps: HourOverlapView[]; blocks: HourBlockView[]; }

/** Số ngày từ gốc lịch tới 'yyyy-MM-dd' (UTC — không dính múi giờ máy). */
function dayNumber(iso: string): number {
  return Math.floor(Date.UTC(Number(iso.slice(0, 4)), Number(iso.slice(5, 7)) - 1, Number(iso.slice(8, 10))) / 86400000);
}

/**
 * Hàm làm gì: phút trong ngày của 'yyyy-MM-ddTHH:mm…' (thiếu giờ ⇒ 0).
 * @param iso chuỗi ngày giờ.
 * @returns 0 … 1439. Tác dụng phụ: không.
 */
export function minuteOfDay(iso: string): number {
  const h = Number(iso.slice(11, 13));
  const m = Number(iso.slice(14, 16));
  return (Number.isFinite(h) ? h : 0) * 60 + (Number.isFinite(m) ? m : 0);
}

/**
 * Hàm làm gì: số phút tuyệt đối của một mốc 'yyyy-MM-ddTHH:mm…' (để so sánh / trừ).
 * @param iso chuỗi ngày giờ.
 * @returns số phút kể từ gốc lịch. Tác dụng phụ: không.
 */
export function absMinutes(iso: string): number {
  return dayNumber(iso.slice(0, 10)) * 1440 + minuteOfDay(iso);
}

/**
 * Hàm làm gì: vị trí (theo ngày, số thực) của một mốc so với 00:00 của ngày đầu khoảng xem.
 * @param iso mốc 'yyyy-MM-ddTHH:mm…'; @param fromDay ngày đầu khoảng xem 'yyyy-MM-dd'.
 * @returns số ngày (có thể âm / vượt n). Tác dụng phụ: không.
 */
export function positionOf(iso: string, fromDay: string): number {
  return dayNumber(iso.slice(0, 10)) - dayNumber(fromDay) + minuteOfDay(iso) / 1440;
}

/**
 * Hàm làm gì: cắt đoạn [start, end) theo ngày vào khung [0, n) rồi đổi sang % khung.
 * @param start bắt đầu (ngày, số thực); @param end kết thúc; @param n số ngày của khung.
 * @returns hình học hoặc null (đoạn nằm hoàn toàn ngoài khung / khung rỗng). Tác dụng phụ: không.
 */
export function geometryOf(start: number, end: number, n: number): BarGeometry | null {
  if (n <= 0 || end <= 0 || start >= n) return null;
  const s = Math.max(start, 0);
  const e = Math.min(end, n);
  return { left: (s / n) * 100, width: ((e - s) / n) * 100, startsBefore: start < 0, endsAfter: end > n, start, end };
}

/**
 * Hàm làm gì: hình học một thanh đơn ở thang Giờ — bắt đầu tại giờ nhận, kết thúc tại giờ trả; đơn có trả ≤ nhận (dữ liệu xấu) ⇒ kéo dài 1 giờ.
 * @param bar thanh đơn; @param fromDay ngày đầu khoảng xem; @param n số ngày của khung.
 * @returns hình học hoặc null (ngoài khoảng xem). Tác dụng phụ: không.
 */
export function barGeometry(bar: Pick<RoomPlanBarDTO, 'checkInTime' | 'checkOutTime'>, fromDay: string, n: number): BarGeometry | null {
  const start = positionOf(bar.checkInTime, fromDay);
  let end = positionOf(bar.checkOutTime, fromDay);
  if (end <= start) end = start + 1 / 24;
  return geometryOf(start, end, n);
}

/**
 * Hàm làm gì: hình học khoá phòng theo NGÀY NGUYÊN: [ngày hiệu lực từ, ngày hiệu lực đến) — chưa kết thúc ⇒ tới hết khung.
 * @param block khoá; @param fromDay ngày đầu khoảng xem; @param n số ngày của khung.
 * @returns hình học hoặc null. Tác dụng phụ: không.
 */
export function blockGeometry(block: Pick<RoomPlanBlockSpanDTO, 'effectiveFrom' | 'effectiveTo'>, fromDay: string, n: number): BarGeometry | null {
  const start = dayNumber(block.effectiveFrom.slice(0, 10)) - dayNumber(fromDay);
  const end = block.effectiveTo ? dayNumber(block.effectiveTo.slice(0, 10)) - dayNumber(fromDay) : Number.POSITIVE_INFINITY;
  return geometryOf(start, end, n);
}

/**
 * Hàm làm gì: tìm các cặp ĐÈ GIỜ trong MỘT phòng: chỉ xét đơn Đã đặt / Đang ở, sắp theo giờ nhận; cặp LIỀN KỀ mà TRẢ của đơn trước > NHẬN của đơn sau ⇒ đè.
 * Trả == nhận (sát giờ) KHÔNG đè.
 * @param bars các thanh đơn của phòng (mọi trạng thái — hàm tự lọc).
 * @returns các cặp đè giờ theo thứ tự nhận. Tác dụng phụ: không.
 */
export function findTimeOverlaps(bars: readonly RoomPlanBarDTO[]): TimeOverlap[] {
  const live = bars.filter((b) => OVERLAP_STATUSES.includes(b.status))
    .sort((a, b) => absMinutes(a.checkInTime) - absMinutes(b.checkInTime) || absMinutes(a.checkOutTime) - absMinutes(b.checkOutTime));
  const out: TimeOverlap[] = [];
  for (let i = 0; i + 1 < live.length; i++) {
    const a = live[i];
    const b = live[i + 1];
    const aOut = absMinutes(a.checkOutTime);
    const bIn = absMinutes(b.checkInTime);
    if (aOut <= bIn) continue;
    const end = Math.min(aOut, absMinutes(b.checkOutTime));
    const to = aOut <= absMinutes(b.checkOutTime) ? a.checkOutTime : b.checkOutTime;
    out.push({ first: a, second: b, minutes: Math.max(0, end - bIn), from: b.checkInTime.slice(0, 16), to: to.slice(0, 16) });
  }
  return out;
}

/**
 * Hàm làm gì: các cặp đè giờ có đoạn đè CHẠM khoảng xem [0, n) ngày (để đếm «n cặp đè giờ trong khoảng xem» ở cột Phòng).
 * @param bars thanh đơn của phòng; @param fromDay ngày đầu khoảng xem; @param n số ngày.
 * @returns các cặp. Tác dụng phụ: không.
 */
export function overlapsInRange(bars: readonly RoomPlanBarDTO[], fromDay: string, n: number): TimeOverlap[] {
  return findTimeOverlaps(bars).filter((o) => geometryOf(positionOf(o.from, fromDay), positionOf(o.to, fromDay), n) !== null);
}

/**
 * Hàm làm gì: «HH:mm» của một mốc.
 * @param iso mốc 'yyyy-MM-ddTHH:mm…'.
 * @returns chữ. Tác dụng phụ: không.
 */
export function hhmm(iso: string): string {
  return iso.slice(11, 16) || '00:00';
}

/**
 * Hàm làm gì: chữ «HH:mm → HH:mm» của thanh (giờ nhận → giờ trả; ngày của giờ trả khác ngày nhận ⇒ giờ trả kèm «dd/MM»).
 * @param bar thanh đơn.
 * @returns chữ. Tác dụng phụ: không.
 */
export function timeTextOf(bar: Pick<RoomPlanBarDTO, 'checkInTime' | 'checkOutTime'>): string {
  const sameDay = bar.checkInTime.slice(0, 10) === bar.checkOutTime.slice(0, 10);
  const outDay = `${bar.checkOutTime.slice(8, 10)}/${bar.checkOutTime.slice(5, 7)}`;
  return `${hhmm(bar.checkInTime)} → ${sameDay ? '' : `${outDay} `}${hhmm(bar.checkOutTime)}`;
}

/** Bề rộng tối thiểu (ngày) để ghi thêm «HH:mm → HH:mm» sau tên trên thanh. */
export const WIDE_BAR_DAYS = 1.2;

/**
 * Hàm làm gì: dựng MỌI THỨ cần vẽ ở một dòng phòng thang Giờ: thanh (mọi trạng thái, đã cắt mép), đoạn đè giờ, khoá phòng.
 * @param room phòng; @param fromDay ngày đầu khoảng xem; @param n số ngày.
 * @returns dữ liệu vẽ. Tác dụng phụ: không.
 */
export function hourViewOf(room: Pick<RoomPlanRoomDTO, 'bars' | 'blockSpans'>, fromDay: string, n: number): RoomHourView {
  const overlaps = findTimeOverlaps(room.bars ?? []);
  const inOverlap = new Set(overlaps.flatMap((o) => [o.first.reservationRoomId, o.second.reservationRoomId]));
  const bars: HourBarView[] = [];
  for (const bar of room.bars ?? []) {
    const g = barGeometry(bar, fromDay, n);
    if (g) bars.push({ ...g, key: `b${bar.reservationRoomId}`, bar, overlap: inOverlap.has(bar.reservationRoomId), wide: (g.end - g.start) >= WIDE_BAR_DAYS, timeText: timeTextOf(bar) });
  }
  bars.sort((a, b) => a.start - b.start);
  const ov: HourOverlapView[] = [];
  for (const o of overlaps) {
    const g = geometryOf(positionOf(o.from, fromDay), positionOf(o.to, fromDay), n);
    if (g) ov.push({ key: `o${o.first.reservationRoomId}-${o.second.reservationRoomId}`, left: g.left, width: g.width, overlap: o });
  }
  const blocks: HourBlockView[] = [];
  for (const block of room.blockSpans ?? []) {
    const g = blockGeometry(block, fromDay, n);
    if (g) blocks.push({ ...g, key: `k${block.blockId}`, block });
  }
  return { bars, overlaps: ov, blocks };
}

/** Một vạch / nhãn giờ của thước: vị trí trái (% khung) và số giờ («6» · «12» · «18»). */
export interface RulerTick { left: number; label: string; }

/**
 * Hàm làm gì: các mốc 6 · 12 · 18 giờ của MỌI ngày trong khung (thước giờ trên dòng phân tầng).
 * @param n số ngày.
 * @returns mốc theo thứ tự. Tác dụng phụ: không.
 */
export function rulerTicks(n: number): RulerTick[] {
  const out: RulerTick[] = [];
  for (let d = 0; d < n; d++) for (const h of [6, 12, 18]) out.push({ left: ((d + h / 24) / n) * 100, label: String(h) });
  return out;
}

/**
 * Hàm làm gì: số ngày trước ngày hệ thống trong khung (tô nền «quá khứ» của thang Giờ), kẹp 0 … n.
 * @param days dải ngày; @param systemDate ngày hệ thống.
 * @returns số ngày quá khứ. Tác dụng phụ: không.
 */
export function pastDayCount(days: readonly string[], systemDate: string | null): number {
  if (!systemDate) return 0;
  return days.filter((d) => d < systemDate).length;
}

// ── CHỌN GIỜ ĐỂ TẠO ĐƠN (R-05-01-53) ─────────────────────────────────────────
// Giờ đánh số từ 00:00 của ngày đầu khoảng xem: 0, 1, … 24·n; một đoạn là [from, to).

/** Một đoạn giờ [from, to) theo số giờ kể từ đầu khoảng xem (đoạn bị giữ có thể lẻ phút). */
export interface HourSpan { from: number; to: number; }

/** Đoạn giờ đang chọn của MỘT phòng ('yyyy-MM-ddTHH:mm'). */
export interface HourPick { roomId: number; checkIn: string; checkOut: string; }

/** Đoạn giờ đang chọn đã tính vị trí: % khung + nhãn «HH:mm → HH:mm»; `flip` = sát mép phải, nhãn đặt bên trái. */
export interface HourPickView { left: number; width: number; label: string; flip: boolean; }

/** Quá tỉ lệ này (%) thì nhãn giờ đặt bên TRÁI đoạn chọn (khỏi bị cắt ở mép phải). */
const LABEL_FLIP_AT = 85;

/**
 * Hàm làm gì: mốc 'yyyy-MM-ddTHH:00' của giờ thứ `hour`.
 * @param fromDay ngày đầu khoảng xem; @param hour số giờ kể từ đầu khoảng xem.
 * @returns chuỗi ngày giờ. Tác dụng phụ: không.
 */
export function stampOfHour(fromDay: string, hour: number): string {
  const day = new Date((dayNumber(fromDay) + Math.floor(hour / 24)) * 86400000).toISOString().slice(0, 10);
  return `${day}T${String(hour % 24).padStart(2, '0')}:00`;
}

/**
 * Hàm làm gì: giờ tròn nằm dưới con trỏ.
 * @param ratio vị trí con trỏ so với bề rộng khung (0 = mép trái); @param n số ngày của khung.
 * @returns 0 … 24·n − 1. Tác dụng phụ: không.
 */
export function hourAtRatio(ratio: number, n: number): number {
  return Math.min(Math.max(Math.floor(ratio * n * 24), 0), n * 24 - 1);
}

/**
 * Hàm làm gì: các đoạn giờ phòng đã bị giữ trong khung: thanh đơn theo giờ thật, khoá phòng trọn ngày.
 * @param room phòng; @param fromDay ngày đầu khoảng xem; @param n số ngày.
 * @returns đoạn bị giữ. Tác dụng phụ: không.
 */
export function busyHours(room: Pick<RoomPlanRoomDTO, 'bars' | 'blockSpans'>, fromDay: string, n: number): HourSpan[] {
  const spans = [
    ...(room.bars ?? []).map((b) => barGeometry(b, fromDay, n)),
    ...(room.blockSpans ?? []).map((b) => blockGeometry(b, fromDay, n)),
  ];
  const hour = (days: number): number => Math.round(days * 24 * 60) / 60;
  return spans.filter((g): g is BarGeometry => !!g).map((g) => ({ from: hour(Math.max(g.start, 0)), to: hour(Math.min(g.end, n)) }));
}

/**
 * Hàm làm gì: đoạn giờ chọn được khi kéo từ `origin` tới `current`: đi từng giờ, dừng trước giờ bị giữ (báo `stoppedAt`) hoặc ra ngoài [min, max) (im lặng).
 * @param origin giờ nhấn chuột; @param current giờ dưới con trỏ; @param busy đoạn bị giữ; @param min giờ đầu tiên chọn được; @param max hết khung.
 * @returns đoạn + mốc bị chặn, hoặc null khi chính giờ nhấn không chọn được. Tác dụng phụ: không.
 */
export function hourExtent(origin: number, current: number, busy: readonly HourSpan[], min: number, max: number): (HourSpan & { stoppedAt: number | null }) | null {
  const inside = (h: number): boolean => h >= min && h < max;
  const held = (h: number): boolean => busy.some((b) => b.from < h + 1 && b.to > h);
  if (!inside(origin) || held(origin)) return null;
  const step = current < origin ? -1 : 1;
  let last = origin;
  let stoppedAt: number | null = null;
  while (last !== current && inside(last + step)) {
    if (held(last + step)) { stoppedAt = step > 0 ? last + 1 : last; break; }
    last += step;
  }
  return { from: Math.min(origin, last), to: Math.max(origin, last) + 1, stoppedAt };
}

/**
 * Hàm làm gì: đoạn đã quét có đè lên giờ phòng đang bị giữ không (dữ liệu đổi sau lúc quét).
 * @param pick đoạn; @param room phòng theo dữ liệu mới; @param fromDay ngày đầu khoảng xem; @param n số ngày.
 * @returns true khi đè. Tác dụng phụ: không.
 */
export function spanTaken(pick: Pick<HourPick, 'checkIn' | 'checkOut'>, room: Pick<RoomPlanRoomDTO, 'bars' | 'blockSpans'>, fromDay: string, n: number): boolean {
  const hour = (stamp: string): number => (absMinutes(stamp) - absMinutes(`${fromDay}T00:00`)) / 60;
  return busyHours(room, fromDay, n).some((b) => b.from < hour(pick.checkOut) && b.to > hour(pick.checkIn));
}

/**
 * Hàm làm gì: loại thuê điền sẵn cho đoạn đã quét: trong cùng một ngày (kể cả kết thúc đúng 24:00) ⇒ 1 Theo giờ; sang ngày khác ⇒ 0 Theo ngày.
 * @param checkIn, checkOut mốc 'yyyy-MM-ddTHH:mm'.
 * @returns 0 | 1. Tác dụng phụ: không.
 */
export function rentalTypeOfSpan(checkIn: string, checkOut: string): 0 | 1 {
  return Math.floor((absMinutes(checkOut) - 1) / 1440) === Math.floor(absMinutes(checkIn) / 1440) ? 1 : 0;
}

/**
 * Hàm làm gì: đoạn giờ đã quét có dùng được cho loại thuê này không (Theo ngày cần ngày trả sau ngày nhận — R-05-04-14).
 * @param stay đoạn đã quét; @param rentalType 0 ngày · 1 giờ.
 * @returns true khi giữ được. Tác dụng phụ: không.
 */
export function stayFits(stay: Pick<HourPick, 'checkIn' | 'checkOut'>, rentalType: number): boolean {
  return rentalType === 1 || stay.checkOut.slice(0, 10) > stay.checkIn.slice(0, 10);
}

/**
 * Hàm làm gì: vị trí + nhãn của đoạn giờ đang chọn trên dòng phòng.
 * @param pick đoạn; @param fromDay ngày đầu khoảng xem; @param n số ngày.
 * @returns dữ liệu vẽ hoặc null (ngoài khoảng xem). Tác dụng phụ: không.
 */
export function hourPickView(pick: Pick<HourPick, 'checkIn' | 'checkOut'>, fromDay: string, n: number): HourPickView | null {
  const g = geometryOf(positionOf(pick.checkIn, fromDay), positionOf(pick.checkOut, fromDay), n);
  if (!g) return null;
  return { left: g.left, width: g.width, label: timeTextOf({ checkInTime: pick.checkIn, checkOutTime: pick.checkOut }), flip: g.left + g.width > LABEL_FLIP_AT };
}
