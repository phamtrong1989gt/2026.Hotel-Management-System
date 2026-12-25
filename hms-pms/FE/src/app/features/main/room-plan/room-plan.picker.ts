// room-plan.picker.ts — CHỌN trên «Sơ đồ phòng» (một thể hiện cho mỗi trang): (1) NGÀY TRỐNG (thang Ngày, `parts/room-plan-selection.util.ts`) hoặc ĐOẠN GIỜ (thang Giờ) của Lịch để tạo đơn + dải chọn;
// (2) PHÒNG của Bảng phòng để đổi buồng phòng hàng loạt (tích từng phòng · cả tầng · «Chọn tất cả theo bộ lọc» = FE gom GetRooms từng tầng cùng bộ lọc, decisions #24 mục 4).
// Chỉ đổi trạng thái của `RoomPlanStore`; không gọi API trừ phép gom «Chọn tất cả» (GetRooms).
// BẤT BIẾN (review RP2-03 / RP2-05): lô và hộp tạo đơn chỉ gồm phòng / ngày ĐANG HIỂN THỊ — đổi bộ lọc hoặc bộ ngày của lưới ⇒ bỏ chọn kèm câu báo; làm mới cùng bộ lọc ⇒ loại phần không còn hiện.

import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { ROOM_PLAN_BATCH_MAX, ROOM_PLAN_LOAD_CONCURRENCY, ROOM_PLAN_PAGE_SIZE } from './room-plan.model';
import type { RoomPlanRoomDTO } from './room-plan.model';
import { buildRoomsQuery, readPage, shortDate } from './room-plan.util';
import { exceedsBatchMax, selectableOf, visiblePicks } from './room-plan-data.util';
import type { RoomPlanPickedHk } from './room-plan-data.util';
import { gatherRooms } from './room-plan-fetch.util';
import type { GroupSeed } from './room-plan-fetch.util';
import type { SelectionStrip } from './room-plan.host';
import { RoomPlanStore } from './room-plan.store';
import type { RoomPlanCalendarCellClick, RoomPlanCalendarHourSelect, RoomPlanCalendarRangeSelect } from './parts/room-plan-calendar.component';
import { absMinutes, rentalTypeOfSpan, spanTaken, timeTextOf } from './parts/room-plan-hours.util';
import type { HourPick } from './parts/room-plan-hours.util';
import { canEditHousekeeping } from './parts/room-plan-hk.util';
import { addPicks, canPickFor, createBlock, removePicks, runsOf, shiftPick, stayOfPick, summarize, togglePick } from './parts/room-plan-selection.util';
import type { DaySelection, PickResult, Run } from './parts/room-plan-selection.util';
import { filterRoomsByStatus } from './parts/room-plan-status-filter.util';

/** Số trong CÂU báo kiểu Việt Nam («1.000», «12.000») bằng bộ định dạng số của lõi (dev 2026-12-24 chốt review UX S2). */
export const sentenceNumber = (n: number): string => formatNumberText(n, resolveNumberLocale('vi'), { min: 0, max: 0 });

/** Một phòng của hộp tạo đơn + khoảng ngày CHUNG của cả đơn (mọi phòng cùng một đoạn liền — R-05-04-7). */
export interface CreatePlan { rooms: RoomPlanRoomDTO[]; firstDay: string; lastDay: string; stay?: { checkIn: string; checkOut: string; rentalType: 0 | 1 }; }

@Injectable()
export class RoomPlanPicker {
  private readonly st = inject(RoomPlanStore);
  /** Đang gom «Chọn tất cả» (chặn bấm lặp). */
  private gathering = false;

  // ── Ngày trống của Lịch ──────────────────────────────────────────────────────

  /**
   * Hàm làm gì: bấm ô trống của Lịch ⇒ TÍCH / BỎ TÍCH ngày đó của phòng; Shift+bấm ⇒ chọn đoạn từ ô đã tích gần nhất CÙNG phòng (dừng trước thanh đơn / khoá). Bấm ô của phòng khác ⇒ thêm phòng (≤ CF-10).
   * @param e phòng + chỉ số ngày + Shift. Tác dụng phụ: đổi lựa chọn + câu báo + dải chọn.
   */
  onCellClick(e: RoomPlanCalendarCellClick): void {
    const st = this.st;
    if (!st.host.canCreate) return;
    const can = canPickFor(e.room, st.days, st.systemDate);
    const r = e.shift ? shiftPick(st.selection, e.room.id, e.day, can, st.maxRooms) : togglePick(st.selection, e.room.id, e.day, can(e.day), st.maxRooms);
    this.applyPick(r, e.room, r.stoppedAt);
  }

  /**
   * Hàm làm gì: thả chuột sau khi KÉO qua các ô trống của một phòng ⇒ thêm (hoặc bỏ, nếu nhấn đầu trên ô đã tích) cả đoạn; kéo dừng ở thanh đơn / khoá ⇒ câu «Dừng trước …».
   * @param e phòng + ngày + chế độ + ngày bị chặn. Tác dụng phụ: đổi lựa chọn + câu báo + dải chọn.
   */
  onRangeSelect(e: RoomPlanCalendarRangeSelect): void {
    const st = this.st;
    if (!st.host.canCreate) return;
    const r: PickResult = e.mode === 'add'
      ? addPicks(st.selection, e.room.id, e.days, st.maxRooms)
      : { selection: removePicks(st.selection, e.room.id, e.days), error: null, stoppedAt: null };
    this.applyPick(r, e.room, e.stoppedAt);
  }

  /**
   * Hàm làm gì: chọn xong một đoạn giờ ở thang Giờ ⇒ giữ đoạn (thay đoạn cũ) + chữ dải chọn; giờ đã bị giữ / phòng vừa bị ẩn ⇒ chỉ báo, giữ đoạn đang có.
   * @param e phòng + đoạn giờ + mốc bị chặn. Tác dụng phụ: đổi `hourPick`, `hourSummary`, câu báo.
   */
  onHourSelect(e: RoomPlanCalendarHourSelect): void {
    const st = this.st;
    if (!st.host.canCreate) return;
    const t = (k: string, p?: Record<string, unknown>) => st.host.translate.instant(k, p);
    if (!e.checkIn || !e.checkOut) { st.selectionNote = t('room-plan.err.hourBusy', { room: e.room.code }); return; }
    const pick = { roomId: e.room.id, checkIn: e.checkIn, checkOut: e.checkOut };
    const problem = this.hourProblem(pick);   // lưới có thể đã làm mới ngầm giữa lúc kéo
    if (problem) { st.selectionNote = problem; return; }
    st.hourPick = pick;
    st.hourSummary = t('room-plan.hour.summary', {
      room: e.room.code, date: shortDate(e.checkIn.slice(0, 10)), range: timeTextOf({ checkInTime: e.checkIn, checkOutTime: e.checkOut }),
      hours: (absMinutes(e.checkOut) - absMinutes(e.checkIn)) / 60,
    });
    st.selectionNote = e.stoppedAt ? t('room-plan.hour.stopped', { time: `${e.stoppedAt.slice(11, 16)} ${shortDate(e.stoppedAt.slice(0, 10))}` }) : '';
  }

  /** Đoạn giờ còn dùng được trên dữ liệu ĐANG HIỆN không: phòng còn hiển thị và chưa giờ nào bị giữ. @returns câu báo lý do, '' = còn dùng được. */
  private hourProblem(pick: HourPick): string {
    const st = this.st;
    const room = filterRoomsByStatus(st.allRooms(), st.statuses).find((r) => r.id === pick.roomId);
    if (!room) return st.host.translate.instant('room-plan.selection.dropped');
    const first = st.days[0];
    return first && spanTaken(pick, room, first, st.days.length) ? st.host.translate.instant('room-plan.err.hourBusy', { room: room.code }) : '';
  }

  /** Ghi kết quả một thao tác chọn: lựa chọn mới + câu báo (ô không đặt được · vượt số phòng · dừng trước ô bị chặn). */
  private applyPick(r: PickResult, room: RoomPlanRoomDTO, stoppedAt: number | null): void {
    const st = this.st;
    const t = (k: string, p?: Record<string, unknown>) => st.host.translate.instant(k, p);
    let note = '';
    if (r.error === 'notBookable') note = t('room-plan.err.cellNotBookable', { room: room.code });
    else if (r.error === 'roomLimit') note = t('room-plan.err.roomLimit', { max: st.maxRooms });
    else if (stoppedAt !== null && st.days[stoppedAt]) note = t('room-plan.selection.stopped', { date: shortDate(st.days[stoppedAt]) });
    this.setSelection(r.selection, note);
  }

  /** Đặt lựa chọn NGÀY + câu báo rồi dựng lại dải chọn. Đoạn giờ của thang Giờ là lựa chọn riêng, không đụng. */
  setSelection(selection: DaySelection | null, note: string): void {
    const st = this.st;
    st.selection = selection;
    st.selectionNote = note;
    st.strip = this.buildStrip(selection);
  }

  /** Bỏ chọn của thang ĐANG XEM (nút «Bỏ chọn» / Esc) — lựa chọn đang ẩn của thang kia giữ nguyên. */
  clearSelection(): void {
    const st = this.st;
    if (st.scale !== 'hour') { this.setSelection(null, ''); return; }
    st.hourPick = null;
    st.selectionNote = '';
  }

  /** Bỏ CẢ hai lựa chọn (đổi khách sạn · khoảng xem · bộ lọc · chế độ xem). @param announce true = kèm câu «đã bỏ chọn» khi đang có lựa chọn. */
  dropPicks(announce: boolean): void {
    const st = this.st;
    const had = !!st.selection || !!st.hourPick;
    st.hourPick = null;
    this.setSelection(null, announce && had ? st.host.translate.instant('room-plan.selection.cleared') : '');
  }

  /** Đổi thang: đoạn giờ chỉ sống trong thang Giờ (ngày đã tích của thang Ngày giữ nguyên); câu báo không theo sang thang kia. */
  onScaleChanged(): void {
    this.st.hourPick = null;
    this.st.selectionNote = '';
  }

  /**
   * Hàm làm gì: chữ dải chọn: «N phòng · M đêm» (mọi phòng cùng MỘT đoạn ⇒ kèm «từ → đến»), chú thích từng phòng, câu lỗi (ngày không liền nhau · các phòng KHÁC khoảng ngày), cờ tạo được.
   * Tạo đơn chỉ được khi ngày tích của MỖI phòng là một đoạn liền VÀ mọi phòng cùng đoạn (một đơn có MỘT khoảng nhận / trả — R-05-04-7).
   * @param sel lựa chọn. @returns dữ liệu dải. Tác dụng phụ: không.
   */
  buildStrip(sel: DaySelection | null): SelectionStrip {
    if (!sel) return { summary: '', tip: '', error: '', canCreate: false };
    const st = this.st;
    const t = (k: string, p?: Record<string, unknown>) => st.host.translate.instant(k, p);
    const sum = summarize(sel);
    const rooms = st.allRooms();
    const code = (id: number): string => rooms.find((r) => r.id === id)?.code ?? String(id);
    const day = (i: number): string => shortDate(st.days[i] ?? '');
    const runText = (runs: Run[]): string => runs.map((x) => (x.from === x.to ? day(x.from) : `${day(x.from)}–${day(x.to)}`)).join(', ');
    const stayEnd = (to: number): string => { const stay = stayOfPick({ roomId: 0, days: [to] }, st.days); return stay ? shortDate(stay.checkOut) : day(to); };
    const summary = sum.common
      ? t('room-plan.selection.summaryRange', { rooms: sum.rooms, from: day(sum.common.from), to: stayEnd(sum.common.to), nights: sum.common.to - sum.common.from + 1 })
      : t('room-plan.selection.summary', { rooms: sum.rooms, nights: sum.nights });
    const tip = sel.picks.map((p) => {
      const runs = runsOf(p.days);
      return runs.length === 1
        ? t('room-plan.selection.line', { room: code(p.roomId), from: day(runs[0].from), to: stayEnd(runs[0].to), n: p.days.length })
        : t('room-plan.selection.lineRuns', { room: code(p.roomId), runs: runText(runs), n: p.days.length });
    }).join('\n');
    const gap = sum.gaps[0];
    const block = createBlock(sel);
    const error = gap ? t('room-plan.selection.gap', { room: code(gap.roomId), days: runText(gap.runs) }) : (block === 'differ' ? t('room-plan.selection.differ') : '');
    return { summary, tip, error, canCreate: block === '' };
  }

  /**
   * Hàm làm gì: kế hoạch cho hộp tạo đơn (M5) từ lựa chọn: các phòng + khoảng ngày chung. Phòng khác khoảng ngày / ngày rời nhau ⇒ null (bị chặn, R-05-04-7).
   * @returns kế hoạch hoặc null. Tác dụng phụ: không.
   */
  createPlan(): CreatePlan | null {
    const st = this.st;
    if (st.scale === 'hour') return this.hourPlan();
    const sel = st.selection;
    if (!sel || createBlock(sel) !== '') return null;
    const common = summarize(sel).common;
    if (!common) return null;
    const rooms = sel.picks.map((p) => st.roomById(p.roomId)).filter((r): r is RoomPlanRoomDTO => !!r);
    const firstDay = st.days[common.from];
    const lastDay = st.days[common.to];
    return rooms.length && firstDay && lastDay ? { rooms, firstDay, lastDay } : null;
  }

  /** Kế hoạch từ đoạn giờ đã quét (một phòng): hộp điền đúng giờ đó; loại thuê theo `rentalTypeOfSpan`. */
  private hourPlan(): CreatePlan | null {
    const pick = this.st.hourPick;
    const room = pick ? this.st.roomById(pick.roomId) : undefined;
    if (!pick || !room) return null;
    const day = pick.checkIn.slice(0, 10);
    return { rooms: [room], firstDay: day, lastDay: day, stay: { checkIn: pick.checkIn, checkOut: pick.checkOut, rentalType: rentalTypeOfSpan(pick.checkIn, pick.checkOut) } };
  }

  // ── Lựa chọn đi theo lưới đang hiển thị ──────────────────────────────────────

  /**
   * Hàm làm gì: dữ liệu mới vừa thay lên lưới ⇒ khớp lại hai lựa chọn.
   * @param switched true = lưới đổi bộ lọc / bộ ngày (chỉ số ngày và tập phòng cũ không còn đúng) ⇒ bỏ cả hai kèm câu báo; false = cùng bộ lọc ⇒ chỉ loại phần không còn hiện.
   * Tác dụng phụ: đổi lựa chọn; có thể hiện thông báo.
   */
  reconcile(switched: boolean): void {
    if (!switched) { this.pruneRooms(); this.unpark(); this.pruneDays(); return; }
    this.dropRooms();
    this.dropPicksIfAny();
  }

  /** Lưới đổi bộ lọc / bộ ngày: chỉ bỏ khi còn lựa chọn — không ghi đè câu báo đã hiện lúc bắt đầu nạp. */
  private dropPicksIfAny(): void {
    if (this.st.selection || this.st.hourPick) this.dropPicks(true);
  }

  /** Bỏ MỌI phòng đã tích ở Bảng phòng vì tập đang hiển thị đổi (không đụng lô đang chạy). Tác dụng phụ: đổi lựa chọn; báo một câu khi đang có phòng tích. */
  dropRooms(): void {
    const st = this.st;
    if (st.batch) return;
    const had = st.selected.size;
    st.clearPicks();
    if (!had) return;
    st.host.gSnack.info({ title: st.host.translate.instant('room-plan.hk.cleared') });
  }

  /** Cùng bộ lọc: loại phòng đã tích không còn hiện (`visiblePicks`) kèm số phòng bị loại; đánh dấu phòng nay đã hiện trên lưới. */
  private pruneRooms(): void {
    const st = this.st;
    if (st.batch || !st.selected.size) return;
    const keep = visiblePicks(st.selected, st.pickInfo, st.groups, st.host.hkAllowed);
    const dropped = st.selected.size - keep.length;
    if (dropped) st.selected = new Set(keep);
    for (const id of [...st.pickInfo.keys()]) if (!st.selected.has(id)) st.pickInfo.delete(id);
    for (const r of st.allRooms()) { const info = st.pickInfo.get(r.id); if (info) info.shown = true; }
    if (dropped) st.host.gSnack.info({ title: st.host.translate.instant('room-plan.hk.dropped', { n: sentenceNumber(dropped) }) });
  }

  /** Lưới vừa thay (cùng bộ lọc): lượt ghi của phòng đang gác đã xong mà LỖI ⇒ phòng hiện lại thì tích lại như cũ; không hiện lại ⇒ quên (không tự tích về sau). Còn đang ghi ⇒ chờ. */
  private unpark(): void {
    const st = this.st;
    if (st.batch) return;
    for (const [id, info] of [...st.parked]) {
      if (st.hkPending.has(id)) continue;
      st.parked.delete(id);
      const room = st.roomById(id);
      if (!room || st.selected.has(id) || !canEditHousekeeping(room, st.host.hkAllowed).ok) continue;
      st.selected = new Set([...st.selected, id]);
      st.pickInfo.set(id, info);
    }
  }

  /** Bỏ ngày đã tích của phòng không còn hiện, bỏ đoạn giờ của phòng bị ẩn / vừa bị giữ (làm mới · đổi buồng phòng · lọc trạng thái) — dải chọn và hộp tạo đơn luôn đúng dữ liệu đang hiện. Tác dụng phụ: đổi lựa chọn + câu báo. */
  pruneDays(): void {
    const st = this.st;
    if (!st.selection && !st.hourPick) return;
    const shown = new Set(filterRoomsByStatus(st.allRooms(), st.statuses).map((r) => r.id));
    const problem = st.hourPick ? this.hourProblem(st.hourPick) : '';
    if (problem) { st.hourPick = null; st.selectionNote = problem; }
    const sel = st.selection;
    if (!sel) return;
    const picks = sel.picks.filter((p) => shown.has(p.roomId));
    if (picks.length === sel.picks.length) return;
    const note = st.scale === 'hour' ? st.selectionNote : st.host.translate.instant('room-plan.selection.dropped');   // thang Giờ: ngày tích đang ẩn, không đè câu của đoạn giờ
    this.setSelection(picks.length ? { picks } : null, note);
  }

  /** Ô lọc trạng thái của cột Phòng đổi ⇒ giữ tập mới + bỏ ngày đã tích của phòng bị ẩn. @param statuses tập trạng thái hiển thị. */
  onStatusesChanged(statuses: number[]): void {
    this.st.statuses = statuses;
    this.pruneDays();
    this.st.host.notify();
  }

  // ── Phòng của Bảng phòng (đổi buồng phòng hàng loạt) ─────────────────────────

  /** Ghi nhớ một phòng LÚC TÍCH từ lưới (giá trị mong đợi của lô = giá trị đang hiện). */
  private remember(room: RoomPlanRoomDTO): void {
    this.st.pickInfo.set(room.id, { id: room.id, code: room.code, housekeepingStatus: room.housekeepingStatus, floorId: room.floorId, shown: true });
  }

  /** Tích / bỏ tích MỘT phòng ở ô chọn nhiều của Bảng phòng (Hỏng / ngoài tập / thiếu quyền ⇒ không tích được). */
  onSelectToggle(room: RoomPlanRoomDTO): void {
    const st = this.st;
    if (st.batch || !canEditHousekeeping(room, st.host.hkAllowed).ok) return;
    const next = new Set(st.selected);
    st.parked.delete(room.id);
    if (next.has(room.id)) next.delete(room.id); else { next.add(room.id); this.remember(room); }
    st.selected = next;
    st.host.notify();
  }

  /** «Chọn cả tầng» ở dòng gọn — tích / bỏ tích mọi phòng CHỌN ĐƯỢC của tầng (phòng Hỏng / ngoài tập / thiếu quyền bị bỏ qua). */
  onSelectMany(e: { rooms: RoomPlanRoomDTO[]; on: boolean }): void {
    const st = this.st;
    if (st.batch) return;
    const next = new Set(st.selected);
    for (const r of e.rooms) {
      if (!canEditHousekeeping(r, st.host.hkAllowed).ok) continue;
      st.parked.delete(r.id);
      if (!e.on) { next.delete(r.id); continue; }
      if (!next.has(r.id)) this.remember(r);   // phòng đã tích sẵn giữ giá trị lúc tích
      next.add(r.id);
    }
    st.selected = next;
    st.host.notify();
  }

  /**
   * Hàm làm gì: «Chọn tất cả theo bộ lọc» — FE gom GetRooms của TỪNG tầng với CÙNG bộ lọc + chip của lưới đang hiện (đọc hết các trang, tối đa 4 lời gọi cùng lúc), bỏ phòng Hỏng / ngoài tập (không có endpoint mới).
   * Quá {@link ROOM_PLAN_BATCH_MAX} phòng ⇒ báo «thu hẹp bộ lọc» NGAY, không gom, không đổi lựa chọn (máy chủ từ chối lô lớn hơn). Lưới chưa khớp bộ lọc mới ⇒ không gom.
   * Tác dụng phụ: gọi GetRooms; đổi `selected`; báo số phòng chọn + số bị bỏ (lỗi một phần ⇒ báo thêm).
   */
  selectAllByFilter(): void {
    const st = this.st;
    const h = st.host;
    if (st.batch || this.gathering || !h.hkAllowed) return;
    const req = st.lastRequest;
    if (!req || req.sig !== st.loadedSig) { h.gSnack.warn({ title: h.translate.instant('room-plan.load.failStale') }); return; }
    const dept = h.roleContext.currentDepartment;
    const groups = Object.values(st.groups);
    if (exceedsBatchMax(groups.map((g) => g.total), ROOM_PLAN_BATCH_MAX)) { this.tooMany(groups.reduce((n, g) => n + g.total, 0)); return; }
    const seeds: GroupSeed[] = groups.map((g) => ({ key: g.key, floorId: g.floorId, outOfSet: false, total: g.total, pages: Math.max(1, Math.ceil(g.total / ROOM_PLAN_PAGE_SIZE)) }));
    const queryOf = (seed: GroupSeed, page: number) => buildRoomsQuery(req.filter, req.tiles, { floorId: seed.floorId, outOfSet: false }, page, ROOM_PLAN_PAGE_SIZE, null);
    const page$ = (q: Parameters<typeof h.service.getRooms>[0]) => h.service.getRooms(q).pipe(map((res) => {
      const r = h.adapter.mutation(res);
      if (!r.ok) throw new Error(r.message ?? '');
      return readPage<RoomPlanRoomDTO>(res);
    }));
    this.gathering = true;
    gatherRooms(seeds, queryOf, page$, ROOM_PLAN_LOAD_CONCURRENCY).subscribe({
      next: ({ rooms, failed }) => {
        this.gathering = false;
        // Bộ lọc / khách sạn đổi trong lúc gom ⇒ kết quả thuộc tập cũ, bỏ.
        if (h.destroyed || st.loadedSig !== req.sig || h.roleContext.currentDepartment !== dept) return;
        const picked = selectableOf(rooms, h.hkAllowed);
        if (picked.length > ROOM_PLAN_BATCH_MAX) { this.tooMany(picked.length); return; }   // số tầng đổi giữa chừng: kiểm lại sau khi gom
        const floors = new Map(rooms.map((r) => [r.id, r.floorId]));
        const loaded = new Map(st.allRooms().map((r) => [r.id, r]));
        st.clearPicks();
        st.selected = new Set(picked.map((r) => r.id));
        // R-05-03-16: phòng đang hiện ⇒ giá trị đang hiện; phòng chưa nạp ⇒ giá trị máy chủ đọc lúc bấm.
        for (const r of picked) {
          const shown = loaded.get(r.id);
          st.pickInfo.set(r.id, { ...r, housekeepingStatus: shown?.housekeepingStatus ?? r.housekeepingStatus, floorId: floors.get(r.id), shown: !!shown } satisfies RoomPlanPickedHk);
        }
        const skipped = floors.size - picked.length + (st.outGroup?.total ?? 0);
        h.gSnack.info({ title: h.translate.instant(skipped > 0 ? 'room-plan.hk.selectedAllSkipped' : 'room-plan.hk.selectedAll', { n: sentenceNumber(picked.length), m: sentenceNumber(skipped) }) });
        if (failed) h.gSnack.warn({ title: h.translate.instant('room-plan.loadError') });
        h.notify();
      },
      error: () => { this.gathering = false; h.gSnack.error({ title: h.translate.instant('room-plan.loadError') }); },
    });
  }

  /** Báo «Tối đa n phòng một lô; hãy thu hẹp bộ lọc». @param n số phòng theo bộ lọc. Tác dụng phụ: hiện thông báo cảnh báo. */
  private tooMany(n: number): void {
    const h = this.st.host;
    h.gSnack.warn({ title: h.translate.instant('room-plan.hk.selectAllTooMany', { max: sentenceNumber(ROOM_PLAN_BATCH_MAX), n: sentenceNumber(n) }) });
  }

  /** «Bỏ chọn» (hoặc Esc) — xoá mọi phòng đã tích. */
  clearHkSelection(): void {
    const st = this.st;
    if (st.batch) return;
    st.clearPicks();
    st.host.notify();
  }
}
