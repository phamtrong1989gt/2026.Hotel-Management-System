// room-plan-calendar.util.ts — HÀM THUẦN của thân «Lịch phòng» MỘT bảng (ui-design.md 2.2 «Thân ⑤»; lượt 2 bản mẫu — dev góp ý #6 / #7): dựng dòng theo KIỂU
// (Công suất · Chưa gán GỘP · dòng phân tầng · Phòng · Xem thêm · Khung xương · Lỗi · Rỗng · Ngoài tập), ô trải (`cellSpan`) của thanh đơn / khoá, cột ngày (nhóm tháng,
// tông «ngày hệ thống» / cuối tuần). Không Angular / DOM: chỉ `import type` + import tương đối (bộ nạp test node `scripts/tests`).
// Chuyển từ bản mẫu sang màn thật khi dev «chốt UI» (2026-12-06); được canh gián tiếp bởi scripts/tests/room-plan-status-filter.util.test.mjs.

import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import type { RoomPlanCalendarDTO, RoomPlanDayDTO, RoomPlanGroupDTO, RoomPlanRoomDTO, RoomPlanUnassignedRowDTO } from '../room-plan.model';
import { cellOf, isWeekend, isoDate, unassignedText } from '../room-plan.util';
import type { RoomPlanCell, RoomPlanZoneView } from '../room-plan.util';
import { hourPickView, hourViewOf, overlapsInRange } from './room-plan-hours.util';
import type { HourPick, HourPickView, RoomHourView } from './room-plan-hours.util';
import { marksOf } from './room-plan-selection.util';
import { filterRoomsByStatus } from './room-plan-status-filter.util';
import type { CellMark, DaySelection, DragPreview } from './room-plan-selection.util';

/** Tông nền của bảng lõi (`g-simple-table__tone--*`) mà Lịch dùng. */
export type CalendarTone = 'success' | 'warn' | 'error' | 'info' | 'primary' | 'muted';

/** Khoá nhóm tầng (`f{floorId}`) và nhóm «ngoài tập cho thuê» — cùng quy ước với màn thật (`room-plan.component.ts`). */
export const OUT_GROUP_KEY = 'out';

/**
 * Hàm làm gì: khoá nhóm của một tầng.
 * @param floorId Id tầng.
 * @returns `f{floorId}`. Tác dụng phụ: không.
 */
export function floorKey(floorId: number): string {
  return `f${floorId}`;
}

/** Trạng thái MỘT nhóm (tầng hoặc «ngoài tập cho thuê») mà thân Lịch / Bảng phòng cần — khớp hình `RoomPlanGroupState` của màn thật (thiếu `seq`). */
export interface RoomPlanGroupView {
  key: string;
  floorId: number | null;
  outOfSet: boolean;
  open: boolean;
  rooms: RoomPlanRoomDTO[];
  total: number;
  pageIndex: number;
  /** Đang nạp (lần đầu ⇒ khung xương; đã có phòng ⇒ giữ phòng, trang mờ nhẹ). */
  loading: boolean;
  /** Câu lỗi nạp nhóm ('' = không lỗi). */
  error: string;
  /** Lượt nạp mới nhất của nhóm LỖI nhưng còn phòng của lượt trước ⇒ giữ phòng cũ (review RP-01); lượt sau thành công thì bỏ cờ. */
  stale?: boolean;
}

/** Kiểu dòng của bảng Lịch (lượt 2, dev góp ý #6: MỘT lưới — mỗi tầng chỉ MỘT dòng phân tầng, không thu / mở). */
export type CalendarRowKind = 'occupancy' | 'unassigned' | 'floor' | 'room' | 'more' | 'skeleton' | 'error' | 'empty';

/** Chữ của một ô ngày ở dòng Công suất / Chưa gán: chữ trong ô + chú thích khi rê (title) — '' = không có. */
export interface CalendarDayText { main: string; tip: string; }

/** MỘT dòng của bảng Lịch — một hình cho mọi kiểu (trường không dùng giữ giá trị mặc định). */
export interface CalendarRow {
  /** Khoá ổn định cho `trackBy` (kiểu + id). */
  key: string;
  kind: CalendarRowKind;
  /** Nền cả dòng (`rowTone`) — null = không tô. */
  rowTone: CalendarTone | null;
  /** Nền từng ô ngày (`cellTone` của cột ngày) — rỗng ⇒ không tô. */
  dayTones: readonly (CalendarTone | null)[];
  /** Dấu từng ô ngày của dòng phòng (đã tích / đang kéo) — rỗng ⇒ không dấu. */
  marks: readonly CellMark[];
  /** Thang Giờ: thanh theo giờ thật + đoạn đè giờ + khoá của dòng phòng (null = thang Ngày). */
  hour: RoomHourView | null;
  /** Thang Giờ: đoạn giờ đang chọn của dòng này (null = không có). */
  pick: HourPickView | null;
  /** Số cặp đơn ĐÈ GIỜ của phòng có đoạn đè chạm khoảng xem (cờ ở cột Phòng — cả hai thang). */
  overlapCount: number;
  /** Số cột mỗi ô ngày trải (`cellSpan`): ≥ 2 = ô đầu thanh / khoá / dòng trải; 1 = ô thường; 0 = bị ô trước phủ. Rỗng ⇒ mọi ô 1. */
  spans: readonly number[];
  /** Tên dòng phân tầng («Khối A · Tầng 1» — tiền tố khu chỉ khi có từ hai khu). */
  label: string;
  /** Số phòng của tầng / nhóm ngoài tập cho thuê. */
  count: number;
  /** Dòng phân tầng khi LỌC THEO TRẠNG THÁI đang bật: số phòng khớp (trong số phòng ĐÃ NẠP `loaded`); null = không lọc / nhóm chưa có phòng. */
  shown: number | null;
  /** Số phòng đã nạp của nhóm (mẫu số «khớp / đã nạp» của dòng phân tầng khi lọc). */
  loaded: number;
  /** Dòng rỗng do bộ lọc trạng thái (không phòng nào khớp) — nút «Bỏ lọc» chỉ xoá lọc trạng thái. */
  emptyBy: 'status' | '';
  /** Dòng phân tầng của nhóm «ngoài tập cho thuê» (tông warn + câu gợi ý). */
  outOfSet: boolean;
  /** Khoá nhóm tầng của dòng (tầng, phòng, xem thêm, lỗi, khung xương của nhóm). */
  groupKey: string;
  /** «n phòng khớp mã đặt phòng» của tầng; null = không lọc mã. */
  bookingMatch: number | null;
  room: RoomPlanRoomDTO | null;
  /** Ô của dòng phòng theo thứ tự ngày. */
  cells: readonly RoomPlanCell[];
  /** Chữ ô ngày của dòng Công suất / Chưa gán. */
  texts: readonly CalendarDayText[];
  /** Dòng «Xem thêm n phòng»: số phòng còn lại của tầng. */
  more: number;
  /** Câu lỗi của dòng lỗi nhóm. */
  error: string;
}

/** Đầu vào dựng dòng — cùng các trạng thái màn đã giữ (màn thật: `zones`, `groups`, `calendar`, `cellSelection`…). */
export interface CalendarRowsInput {
  days: readonly string[];
  systemDate: string | null;
  calendar: RoomPlanCalendarDTO | null;
  zones: readonly RoomPlanZoneView[];
  groups: Readonly<Record<string, RoomPlanGroupView>>;
  /** Nhóm «ngoài tập cho thuê» (null = không có). */
  outGroup: RoomPlanGroupView | null;
  outOfSetCount: number;
  /** Lựa chọn ngày trống theo từng phòng (mô hình riêng của bản mẫu — `room-plan-selection.util.ts`). */
  selection: DaySelection | null;
  /** Xem trước lúc kéo chuột chọn đoạn (null = không kéo). */
  preview: DragPreview | null;
  /** Thang thời gian: Ngày (mỗi ô một đêm) · Giờ (thanh theo giờ thật). */
  scale: 'day' | 'hour';
  /** Thang Giờ: đoạn giờ đang chọn / đang kéo. */
  hourPick?: HourPick | null;
  /** Lọc theo TRẠNG THÁI HIỂN THỊ của phòng, phía màn, trên phòng ĐÃ NẠP (rỗng = không lọc) — `room-plan-status-filter.util.ts`. */
  statuses: readonly number[];
  /** Phòng vừa tìm thấy — tô dòng `primary` tới lần tìm / lọc kế tiếp (ui-design 2.4). */
  highlightRoomId: number | null;
  /** Lần nạp ĐẦU chưa có tóm tắt ⇒ khung xương đúng chỗ (không thay cả bảng). */
  loading: boolean;
}

/** Số dòng khung xương khi nạp lần đầu cả bảng / một tầng. */
const SKELETON_ROWS_PAGE = 12;
const SKELETON_ROWS_GROUP = 3;
/** Số phòng tối đa của MỘT đợt «Xem thêm» (cỡ trang 50 của máy chủ) — số dòng khung xương chừa chỗ. */
const MORE_PAGE_ROWS = 50;

/**
 * Hàm làm gì: dòng rỗng mặc định của một kiểu (mọi trường đủ giá trị) để các hàm dựng chỉ ghi trường cần.
 * @param key khoá ổn định; @param kind kiểu dòng.
 * @returns dòng mới. Tác dụng phụ: không.
 */
function blankRow(key: string, kind: CalendarRowKind): CalendarRow {
  return {
    key, kind, rowTone: null, dayTones: [], marks: [], hour: null, pick: null, overlapCount: 0, spans: [], label: '', count: 0, shown: null, loaded: 0, emptyBy: '', outOfSet: false, groupKey: '', bookingMatch: null,
    room: null, cells: [], texts: [], more: 0, error: '',
  };
}

/**
 * Hàm làm gì: mảng `spans` cho dòng TRẢI hết cột ngày (phân tầng, xem thêm, lỗi, rỗng…): ô ngày đầu trải `n`, các ô sau bị phủ.
 * @param n số cột ngày.
 * @returns `[n, 0, 0, …]` (n = 0 ⇒ rỗng). Tác dụng phụ: không.
 */
export function fullSpan(n: number): number[] {
  return n > 0 ? [n, ...Array.from({ length: n - 1 }, () => 0)] : [];
}

/**
 * Hàm làm gì: khoá «một mạch» của ô — các ô liền nhau cùng thanh đơn (cùng `reservationRoomId`) hoặc cùng khoá phòng (`blockId`) gộp thành MỘT ô trải.
 * @param cell ô của Lịch.
 * @returns khoá mạch hoặc null (ô trống / quá khứ không gộp). Tác dụng phụ: không.
 */
function runKey(cell: RoomPlanCell): string | null {
  if (cell.kind === 'bar' && cell.bar) return `b${cell.bar.reservationRoomId}`;
  if (cell.kind === 'block' && cell.block) return `k${cell.block.blockId}`;
  return null;
}

/**
 * Hàm làm gì: số cột mỗi ô ngày của MỘT dòng phòng trải: ô ĐẦU một mạch thanh đơn / khoá (hoặc cột đầu khi thanh bắt đầu trước khoảng xem)
 * trải số đêm còn trong khoảng xem; hai đơn nối tiếp cùng phòng là hai mạch (khác `reservationRoomId`); ô trống / quá khứ = 1.
 * @param cells ô của dòng theo thứ tự ngày.
 * @returns mảng cùng độ dài: ≥ 1 ở ô bắt đầu, 0 ở ô bị phủ. Tác dụng phụ: không.
 */
export function spanOfCells(cells: readonly RoomPlanCell[]): number[] {
  const out: number[] = [];
  for (let i = 0; i < cells.length;) {
    const key = runKey(cells[i]);
    let j = i + 1;
    if (key) while (j < cells.length && runKey(cells[j]) === key) j++;
    out.push(j - i);
    for (let k = i + 1; k < j; k++) out.push(0);
    i = j;
  }
  return out;
}

/**
 * Hàm làm gì: chữ MỘT ô của dòng Công suất (lượt 2: MỘT dòng): «37%» trong ô, «11/30» cho chú thích (component ghép câu «11/30 phòng»); ngày đã qua / Tổng 0 ⇒ «–».
 * @param day ô công suất của ngày (vắng ⇒ «–»).
 * @returns `{ main, tip }` — `tip` dạng «held/total» ('' khi «–»). Tác dụng phụ: không.
 */
export function occupancyDayText(day: RoomPlanDayDTO | undefined): CalendarDayText {
  if (!day || day.isPast || !day.totalRooms) return { main: '–', tip: '' };
  const pct = day.percent === null || day.percent === undefined ? Math.round((day.heldRooms / day.totalRooms) * 100) : Math.round(Number(day.percent));
  return { main: `${pct}%`, tip: `${day.heldRooms}/${day.totalRooms}` };
}

/**
 * Hàm làm gì: MỘT ô «Chưa gán phòng» GỘP mọi loại (lượt 2): tổng theo ngày («3», «2 + 1g»; 0 ⇒ trống) + chú thích liệt kê từng loại có số («Standard đôi: 2»), mỗi loại một dòng.
 * @param rows dải chưa gán của máy chủ (mỗi loại một dòng); @param day ngày 'yyyy-MM-dd'.
 * @returns `{ main, tip }`. Tác dụng phụ: không.
 */
export function unassignedDayText(rows: readonly RoomPlanUnassignedRowDTO[] | null | undefined, day: string): CalendarDayText {
  let days = 0;
  let hours = 0;
  const lines: string[] = [];
  for (const r of rows ?? []) {
    const c = r.cells.find((x) => isoDate(x.date) === day);
    if (!c || (c.dayCount <= 0 && c.hourCount <= 0)) continue;
    days += Math.max(0, c.dayCount);
    hours += Math.max(0, c.hourCount);
    lines.push(`${r.name}: ${unassignedText(c.dayCount, c.hourCount)}`);
  }
  return { main: unassignedText(days, hours), tip: lines.join('\n') };
}

/**
 * Hàm làm gì: dòng Công suất (luôn có — lần đầu chưa có số thì toàn «–», giữ chỗ).
 * @param days ngày đang xem; @param calendar dữ liệu Lịch (null = chưa có).
 * @returns dòng `occupancy`. Tác dụng phụ: không.
 */
function occupancyRow(days: readonly string[], calendar: RoomPlanCalendarDTO | null): CalendarRow {
  const byDay = new Map((calendar?.occupancy ?? []).map((o) => [isoDate(o.date) ?? '', o] as const));
  return { ...blankRow('occupancy', 'occupancy'), texts: days.map((d) => occupancyDayText(byDay.get(d))) };
}

/**
 * Hàm làm gì: MỘT dòng «Chưa gán phòng» (gộp mọi loại): ô có số tô `warn`, ô 0 để trống.
 * @param days ngày đang xem; @param calendar dữ liệu Lịch.
 * @returns dòng `unassigned`. Tác dụng phụ: không.
 */
function unassignedRow(days: readonly string[], calendar: RoomPlanCalendarDTO | null): CalendarRow {
  const texts = days.map((d) => unassignedDayText(calendar?.unassigned, d));
  return { ...blankRow('unassigned', 'unassigned'), texts, dayTones: texts.map((x) => (x.main ? 'warn' : null)) };
}

/**
 * Hàm làm gì: một dòng PHÒNG: ô từng ngày (`cellOf`), mạch trải, nền ô CHỈ cho ngày đã qua (muted) và ô đang chọn (primary) — thanh đơn / khoá tự tô màu bằng lớp tông
 * (chế độ màu), không dùng nền ô; tô cả dòng khi là phòng vừa tìm thấy.
 * @param room phòng; @param groupKey nhóm chứa; @param input đầu vào dựng dòng.
 * @returns dòng `room`. Tác dụng phụ: không.
 */
function roomRow(room: RoomPlanRoomDTO, groupKey: string, input: CalendarRowsInput): CalendarRow {
  const n = input.days.length;
  const overlapCount = n ? overlapsInRange(room.bars ?? [], input.days[0], n).length : 0;
  const base = { ...blankRow(`room-${groupKey}-${room.id}`, 'room'), room, groupKey, overlapCount, rowTone: input.highlightRoomId === room.id ? 'primary' as const : null };
  if (input.scale === 'hour' && n) {
    const pick = input.hourPick?.roomId === room.id ? hourPickView(input.hourPick, input.days[0], n) : null;
    return { ...base, hour: hourViewOf(room, input.days[0], n), pick, spans: fullSpan(n) };
  }
  const cells = input.days.map((d) => cellOf(room, d, input.systemDate));
  const marks = marksOf(input.selection, input.preview, room.id, cells.length);
  const dayTones = cells.map((c, i): CalendarTone | null => (c.kind === 'free' && (marks[i] === 'on' || marks[i] === 'drag') ? 'primary' : c.kind === 'past' ? 'muted' : null));
  return { ...base, cells, spans: spanOfCells(cells), dayTones, marks };
}

/**
 * Hàm làm gì: các dòng THÂN của một nhóm: lần đầu ⇒ 3 dòng khung xương; lỗi (chưa có phòng) ⇒ dòng lỗi + Thử lại; không phòng ⇒ dòng rỗng của nhóm;
 * có phòng ⇒ mỗi phòng một dòng + dòng «Xem thêm n phòng» khi tầng còn phòng chưa nạp (tầng quá 50 phòng — cỡ trang giữ nguyên, chỉ đổi cách xem tiếp).
 * @param group nhóm; @param input đầu vào dựng dòng.
 * @returns các dòng. Tác dụng phụ: không.
 */
function groupBodyRows(group: RoomPlanGroupView, input: CalendarRowsInput): CalendarRow[] {
  const n = input.days.length;
  if (group.loading && !group.rooms.length) {
    return Array.from({ length: SKELETON_ROWS_GROUP }, (_, i) => ({ ...blankRow(`skel-${group.key}-${i}`, 'skeleton'), groupKey: group.key, spans: fullSpan(n) }));
  }
  if (group.error && !group.rooms.length) return [{ ...blankRow(`error-${group.key}`, 'error'), groupKey: group.key, error: group.error, spans: fullSpan(n) }];
  if (!group.rooms.length) return [{ ...blankRow(`none-${group.key}`, 'empty'), groupKey: group.key, spans: fullSpan(n) }];
  const rows = filterRoomsByStatus(group.rooms, input.statuses).map((r) => roomRow(r, group.key, input));
  const more = Math.max(0, group.total - group.rooms.length);
  if (more) rows.push({ ...blankRow(`more-${group.key}`, 'more'), groupKey: group.key, more, spans: fullSpan(n) });
  // «Xem thêm» đang nạp (dev góp ý #16g): CHỪA SẴN chỗ cho đợt mới bằng dòng khung xương dưới dòng «Xem thêm» (đủ số dòng của đợt — tối đa MỘT trang) ⇒ dòng bên dưới bị đẩy ngay lúc bấm (người dùng đã chờ đợi),
  // dữ liệu về chỉ thay khung xương bằng phòng thật: không đẩy giật thêm lần nữa. Đợt vừa hết tầng thì dòng «Xem thêm» biến mất ⇒ bớt một dòng khung xương để tổng số dòng không đổi.
  if (more && group.loading) {
    const batch = Math.min(more, MORE_PAGE_ROWS);
    const skeletons = more > MORE_PAGE_ROWS ? batch : batch - 1;
    for (let i = 0; i < skeletons; i++) rows.push({ ...blankRow(`skel-more-${group.key}-${i}`, 'skeleton'), groupKey: group.key, spans: fullSpan(n) });
  }
  return rows;
}

/**
 * Hàm làm gì: nhãn dòng phân tầng — «Tầng 1»; dữ liệu có từ hai khu ⇒ «Khối A · Tầng 1».
 * @param floor nhóm tầng của tóm tắt; @param showZone có tiền tố khu không.
 * @returns chữ. Tác dụng phụ: không.
 */
export function floorLabel(floor: RoomPlanGroupDTO, showZone: boolean): string {
  return showZone ? `${floor.zoneName} · ${floor.floorName}` : floor.floorName;
}

/**
 * Hàm làm gì: kết quả lọc trạng thái của MỘT nhóm (tầng / ngoài tập cho thuê) cho dòng phân tầng: số phòng khớp / đã nạp; nhóm bị ẩn khi đã nạp HẾT mà không phòng nào khớp.
 * Nhóm còn phòng chưa nạp («Xem thêm») KHÔNG bị ẩn — nút nạp tiếp phải còn để người dùng tìm trạng thái đó (lọc chỉ áp cho phòng đã nạp).
 * @param group nhóm (undefined / chưa có phòng ⇒ chưa lọc được); @param statuses tập trạng thái (rỗng = không lọc).
 * @returns `{ hidden, shown (null = không lọc), loaded }`. Tác dụng phụ: không.
 */
export function statusMatch(group: RoomPlanGroupView | null | undefined, statuses: readonly number[]): { hidden: boolean; shown: number | null; loaded: number } {
  const loaded = group?.rooms.length ?? 0;
  if (!statuses.length || !group || !loaded) return { hidden: false, shown: null, loaded };
  const shown = filterRoomsByStatus(group.rooms, statuses).length;
  return { hidden: shown === 0 && group.total <= loaded, shown, loaded };
}

/**
 * Hàm làm gì: DỰNG MỌI DÒNG của bảng Lịch (lượt 2 — MỘT lưới): Công suất → Chưa gán (MỘT dòng gộp) → [mỗi tầng: MỘT dòng phân tầng mảnh trải cả hàng + phòng / khung xương /
 * lỗi / «Xem thêm»] → Ngoài tập cho thuê. KHÔNG dòng khu, KHÔNG thu / mở: mọi tầng hiện liền. Lần nạp đầu ⇒ khung xương; không khu nào ⇒ MỘT dòng rỗng.
 * @param input trạng thái của màn.
 * @returns mảng dòng MỚI (bảng OnPush vẽ lại theo tham chiếu). Tác dụng phụ: không.
 */
export function buildCalendarRows(input: CalendarRowsInput): CalendarRow[] {
  const n = input.days.length;
  const rows: CalendarRow[] = [occupancyRow(input.days, input.calendar), unassignedRow(input.days, input.calendar)];
  if (input.loading) {
    for (let i = 0; i < SKELETON_ROWS_PAGE; i++) rows.push({ ...blankRow(`skel-page-${i}`, 'skeleton'), spans: fullSpan(n) });
    return rows;
  }
  if (!input.zones.length && !input.outOfSetCount) {
    rows.push({ ...blankRow('empty', 'empty'), spans: fullSpan(n) });
    return rows;
  }
  const showZone = input.zones.length > 1;
  const head = rows.length;
  for (const zone of input.zones) {
    for (const floor of zone.floors) {
      const key = floorKey(floor.floorId);
      const group = input.groups[key];
      const match = statusMatch(group, input.statuses);
      if (match.hidden) continue;
      rows.push({
        ...blankRow(`floor-${floor.floorId}`, 'floor'), label: floorLabel(floor, showZone), count: floor.roomCount, groupKey: key, shown: match.shown, loaded: match.loaded,
        bookingMatch: floor.bookingMatchCount ?? null, rowTone: 'muted', spans: fullSpan(n),
      });
      if (group) rows.push(...groupBodyRows(group, input));
    }
  }
  if (input.outOfSetCount) {
    const match = statusMatch(input.outGroup, input.statuses);
    if (!match.hidden) {
      rows.push({
        ...blankRow('out-head', 'floor'), outOfSet: true, count: input.outOfSetCount, groupKey: OUT_GROUP_KEY, shown: match.shown, loaded: match.loaded, rowTone: 'warn', spans: fullSpan(n),
      });
      if (input.outGroup) rows.push(...groupBodyRows(input.outGroup, input));
    }
  }
  // Lọc trạng thái mà MỌI nhóm đã nạp hết đều không còn phòng ⇒ MỘT dòng rỗng (không để bảng trơ chỉ còn Công suất / Chưa gán).
  if (input.statuses.length && rows.length === head) rows.push({ ...blankRow('none-status', 'empty'), emptyBy: 'status', spans: fullSpan(n) });
  return rows;
}

/** Chữ đã dịch mà cột ngày cần (bảng nhận chữ thuần — khoá không dịch thì giữ nguyên). */
export interface CalendarColumnText {
  /** Tiêu đề cột Phòng. */
  room: string;
  /** Tiêu đề nhóm tháng của một ngày («Tháng 11/2026»). */
  month: (iso: string) => string;
  /** Tiêu đề ngắn của ngày («T5 26»). */
  day: (iso: string) => string;
  /** Chú thích đủ của ngày («Thứ năm, 26/11/2026»; ngày hệ thống thêm «Ngày hệ thống · »). */
  tip: (iso: string, isSystemDate: boolean) => string;
}

/**
 * Hàm làm gì: khoá cột của ngày thứ `i` (dùng chung cho cột, `gSimpleCell` và tra chỉ số).
 * @param i chỉ số ngày (0-based).
 * @returns `d{i}`. Tác dụng phụ: không.
 */
export function dayKey(i: number): string {
  return `d${i}`;
}

/**
 * Hàm làm gì: CỘT của bảng Lịch: «Phòng» (dính trái, bề rộng `--rp-w-room`) + mỗi ngày một cột (`--rp-w-day`, căn giữa) — tiêu đề hai dòng (nhóm = tháng),
 * chú thích tiêu đề = ngày đủ, cột NGÀY HỆ THỐNG tông `primary`, cuối tuần tông `muted` (chữ «T7» / «CN» vẫn nói lên cuối tuần — không chỉ màu). Nền ô ngày đọc `row.dayTones`.
 * @param days ngày đang xem; @param systemDate ngày hệ thống; @param text chữ đã dịch; @param dayWidth bề rộng cột ngày (thang Giờ rộng hơn: `var(--rp-w-day-hour)`).
 * @returns mảng cột MỚI. Tác dụng phụ: không.
 */
export function calendarColumns(days: readonly string[], systemDate: string | null, text: CalendarColumnText, dayWidth = 'var(--rp-w-day)'): SimpleTableColumn<CalendarRow>[] {
  const sys = isoDate(systemDate);
  return [
    { key: 'room', label: text.room, width: 'var(--rp-w-room)' },
    ...days.map((day, i): SimpleTableColumn<CalendarRow> => ({
      key: dayKey(i),
      label: text.day(day),
      group: text.month(day),
      align: 'center',
      width: dayWidth,
      headerTooltip: text.tip(day, day === sys),
      headerClass: day === sys ? 'g-simple-table__tone--primary' : isWeekend(day) ? 'g-simple-table__tone--muted' : undefined,
      value: () => null,
      cellTone: (_v, row) => row.dayTones[i] ?? null,
    })),
  ];
}

/**
 * Hàm làm gì: chỉ số ngày của một khoá cột `d{i}` (cột «room» ⇒ -1).
 * @param key khoá cột.
 * @returns chỉ số hoặc -1. Tác dụng phụ: không.
 */
export function dayIndexOf(key: string): number {
  const m = /^d(\d+)$/.exec(key);
  return m ? Number(m[1]) : -1;
}
