// room-plan.loader.ts — NẠP dữ liệu «Sơ đồ phòng» từ API THẬT (module RoomPlan, `api/main/RoomPlan`): ngữ cảnh → (tóm tắt ‖ Lịch) → phòng của MỌI tầng (≤ 4 lời gọi GetRooms cùng lúc, mỗi lời ≤ 50 phòng).
// MỘT thể hiện cho mỗi trang. Quy tắc nạp (decisions #22 · #24; lessons #14 · #25):
//   · mỗi lượt có số thứ tự `seq`; kết quả của lượt CŨ / của khách sạn khác bị bỏ (`staleRead`); đổi nhanh liên tiếp không nhảy lùi;
//   · thay dữ liệu MỘT lần khi xong (không nháy), giữ tham chiếu khi nội dung bằng nhau; lần đầu = khung xương ĐÚNG hình qua cổng trễ 250 ms; nạp lại = giữ nội dung cũ + mờ nhẹ;
//   · vào lại trang (cùng người + khách sạn + vai trò, ≤ 15 phút) = vẽ NGAY bản chụp lần trước (`room-plan.snapshot.ts`) rồi nạp như «nạp lại» — dev 2026-12-10;
//   · làm mới NGẦM mỗi 30 giây (tab hiện, không hộp nào mở): không cổng, không mờ, giữ cuộn / focus, KHÔNG thêm nút DOM mới (cùng tham chiếu ⇒ không vẽ lại);
//   · số chip = `Counts` của máy chủ (KHÔNG đổi khi bật / tắt chip); bảng trạng thái hiển thị = `DisplayTotals` (vắng ⇒ null, popover hiện «—»);
//   · lọc Mã đặt phòng: không khớp ⇒ không nhóm nào; có khớp ⇒ tầng không có đơn khớp ẩn (`room-plan-data.util.ts`).

import { Injectable, Injector, afterNextRender, inject } from '@angular/core';
import { Observable, Subscription, forkJoin, from, concatMap, interval, map, of, switchMap, toArray } from 'rxjs';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { ROOM_PLAN_DEFAULT_DAYS, ROOM_PLAN_REFRESH_SECONDS } from './room-plan.model';
import type { RoomPlanCalendarDTO, RoomPlanContextDTO, RoomPlanRoomDTO, RoomPlanRoomsQuery, RoomPlanSummaryDTO } from './room-plan.model';
import { buildRoomsQuery, clampFrom, dayRange, defaultTiles, isoDate, outOfOrderOnlyTiles, readPage, shiftFrom, staleRead, toggleTile, zonesOf } from './room-plan.util';
import type { TileKey } from './room-plan.util';
import { bookingNoMatch, displayTotalsOf, hasStaleGroup, localDate, overlayPending, visibleGroups } from './room-plan-data.util';
import type { RoomPlanViewData } from './room-plan-data.util';
import { fetchGroup, fetchGroups } from './room-plan-fetch.util';
import type { FetchRoomsPage, GroupSeed, RoomsQueryOf } from './room-plan-fetch.util';
import { RoomPlanRestore, clockText } from './room-plan.restore';
import { RoomPlanSnapshot } from './room-plan.snapshot';
import type { RoomPlanSaved } from './room-plan.snapshot';
import type { LoadRequest, RoomPlanView } from './room-plan.host';
import { RoomPlanPicker } from './room-plan.picker';
import { RoomPlanStore } from './room-plan.store';
import type { RoomPlanCalendarComponent, RoomPlanCalendarScale } from './parts/room-plan-calendar.component';
import { OUT_GROUP_KEY, floorKey } from './parts/room-plan-calendar.util';
import type { RoomPlanGroupView } from './parts/room-plan-calendar.util';
import { roomAfterHousekeeping } from './parts/room-plan-hk.util';
import { firstNewRoomId } from './parts/room-plan-load.util';

/** Cách mở trang (đường dẫn `?view` · `?scale` · `?days` · `?filter=outOfOrder` · `?statuses`). */
export interface RoomPlanEntry { view: RoomPlanView; scale: RoomPlanCalendarScale; days: number; outOfOrder: boolean; statuses: number[]; }

@Injectable()
export class RoomPlanLoader {
  private readonly st = inject(RoomPlanStore);
  private readonly picker = inject(RoomPlanPicker);
  private readonly injector = inject(Injector);
  /** Bản chụp để vào lại trang thấy ngay (room-plan.restore.ts). */
  private readonly restorer = new RoomPlanRestore(this.st, inject(RoomPlanSnapshot), {
    boot: (views) => this.boot(views),
    reset: () => this.reset(),
    stop: () => { this.inflight?.unsubscribe(); this.timer?.unsubscribe(); },
    floorsOf: (zoneIds) => this.floorsOf(zoneIds),
  });
  private inflight: Subscription | null = null;
  private timer: Subscription | null = null;
  /** Cách mở trang (trang đặt lúc dựng). */
  entry: RoomPlanEntry = { view: 'board', scale: 'day', days: ROOM_PLAN_DEFAULT_DAYS, outOfOrder: false, statuses: [] };
  /** Lấy thân Lịch (đọc / đặt lại vị trí cuộn khi đổi chế độ xem). */
  calendarRef: () => RoomPlanCalendarComponent | undefined = () => undefined;

  /** Rời trang: ghi lại bản chụp, dừng tự nạp + bỏ lượt đang bay. */
  dispose(): void {
    this.restorer.leave();
    this.timer?.unsubscribe();
    this.inflight?.unsubscribe();
    this.st.gate?.dispose();
  }

  // ── Ngữ cảnh ─────────────────────────────────────────────────────────────────

  /** Nạp ngữ cảnh (D, cận ngày đầu, danh mục lọc); xong ⇒ dựng form + nạp lần đầu. Có bản chụp thì vẽ ngay, không chờ. Chưa có D ⇒ chỉ thông báo, khoá mọi nút (R-05-01-3). */
  loadContext(): void {
    const st = this.st;
    const h = st.host;
    this.inflight?.unsubscribe();
    this.timer?.unsubscribe();
    this.restorer.cancel();
    if (this.restorer.restore()) return;
    const turn = ++st.seq;
    const dept = h.roleContext.currentDepartment;
    st.pageState = 'loading';
    st.errorMessage = '';
    this.inflight = h.service.getContext().subscribe({
      next: (res) => {
        if (staleRead(h.destroyed, turn, st.seq, dept, h.roleContext.currentDepartment)) return;
        const result = h.adapter.mutation(res);
        const ctx = h.adapter.payload<RoomPlanContextDTO>(res) ?? null;
        if (!result.ok || !ctx) { st.pageState = 'error'; st.errorMessage = result.message ?? ''; h.notify(); return; }
        st.context = ctx;
        st.pageState = 'ready';
        this.boot();
        h.notify();
      },
      error: () => {
        if (staleRead(h.destroyed, turn, st.seq, dept, h.roleContext.currentDepartment)) return;
        st.pageState = 'error';
        h.notify();
      },
    });
  }

  /**
   * Hàm làm gì: ngày hệ thống đã đổi (lô dừng ERR-DAY) ⇒ đọc lại ngữ cảnh, GIỮ bộ lọc + lựa chọn, để lô sau gửi đúng ngày (R-05-03-16), rồi nạp ngầm.
   * Đọc hỏng thì giữ ngữ cảnh cũ (máy chủ vẫn chặn ngày sai). Tác dụng phụ: GET GetContext; đổi ngữ cảnh.
   */
  refreshContext(): void {
    const st = this.st;
    const h = st.host;
    const dept = h.roleContext.currentDepartment;
    h.service.getContext().subscribe({
      next: (res) => {
        const ctx = h.adapter.payload<RoomPlanContextDTO>(res) ?? null;
        if (h.destroyed || h.roleContext.currentDepartment !== dept || !st.context || !h.adapter.mutation(res).ok || !ctx) return;
        st.context = ctx;
        st.minFrom = localDate(ctx.minFromDate);
        st.maxFrom = localDate(ctx.maxFromDate);
        h.notify();
        this.refreshSilently();
      },
      error: () => undefined,
    });
  }

  /** Đổi vai trò / khách sạn: dữ liệu cũ thuộc khách sạn khác ⇒ xoá, bỏ lựa chọn, nạp lại ngữ cảnh. */
  reset(): void {
    const st = this.st;
    this.inflight?.unsubscribe();
    this.timer?.unsubscribe();
    this.restorer.forget();
    st.seq++;
    st.context = null;
    st.clearData();
    st.hkPending.clear(); st.syncPending(); st.clearPicks(); st.batch = null; st.resending = null; st.lastRequest = null;
    this.picker.dropPicks(false);
    st.clearSearch();
    st.firstLoading = false; st.firstShell = false; st.loadError = null; st.updatedText = '';
    st.gate.stop();
  }

  /**
   * Hàm làm gì: dựng form + chip theo cách mở trang rồi nạp lần đầu (sau khi có ngữ cảnh); `views` = dữ liệu đã chụp để vẽ trước.
   * Tác dụng phụ: đổi toàn bộ trạng thái trang; bật tự nạp.
   */
  private boot(views?: RoomPlanSaved['views']): void {
    const st = this.st;
    const h = st.host;
    const ctx = st.context!;
    const e = this.entry;
    st.minFrom = localDate(ctx.minFromDate);
    st.maxFrom = localDate(ctx.maxFromDate);
    st.tiles = e.outOfOrder ? outOfOrderOnlyTiles() : defaultTiles();
    st.statuses = e.statuses;
    st.clearSearch(); st.bookingNote = '';
    this.picker.dropPicks(false);
    h.form.reset({
      view: e.view, fromDate: localDate(ctx.defaultFromDate) ?? null, days: e.days, colorMode: 'group', compact: this.preferCompact(), scale: e.scale,
      roomTypeIds: [], zoneIds: [], floorIds: [], bookingReference: '', keyword: '',
    }, { emitEvent: false });
    st.floorChoices = this.floorsOf([]);
    st.cache = {}; st.loadedSig = ''; st.loadedAt = 0; st.calScroll = null;
    st.loadError = null; st.updatedText = ''; st.revealRoomId = null;
    st.firstLoading = !!st.systemDate;
    st.firstShell = st.firstLoading;
    st.days = st.systemDate ? dayRange(st.fromIso, st.dayCount) : [];
    st.buildChips();
    if (!st.systemDate) return;
    this.startTimer();
    this.restorer.show(views);
    this.load(true, false, false);
  }

  /** Màn nhỏ (< 1024px) hoặc cảm ứng ⇒ Chế độ gọn MỞ SẴN (R-05-02-31). */
  private preferCompact(): boolean {
    return typeof matchMedia === 'function' && matchMedia('(max-width: 1023px), (pointer: coarse)').matches;
  }

  /** Tầng cho ô «Tầng» theo khu đang lọc (rỗng ⇒ mọi tầng); nhãn «Mã khu · Tầng». */
  floorsOf(zoneIds: unknown): { id: number; name: string }[] {
    const ids = Array.isArray(zoneIds) ? zoneIds.map(Number) : [];
    const zones = this.st.context?.zones ?? [];
    return (this.st.context?.floors ?? []).filter((f) => !ids.length || ids.includes(f.zoneId))
      .map((f) => ({ id: f.id, name: `${zones.find((z) => z.id === f.zoneId)?.code ?? ''} · ${f.name}` }));
  }

  // ── Nạp một lượt ─────────────────────────────────────────────────────────────

  /**
   * Hàm làm gì: MỘT lượt nạp: chụp yêu cầu NGAY, huỷ lượt đang bay, gọi API, rồi thay dữ liệu MỘT lần (giữ cuộn / lựa chọn).
   * Lần ĐẦU (chưa có dữ liệu): khung xương qua cổng. Nạp lại: giữ nội dung cũ, mờ nhẹ + vạch tiến trình qua cổng. `silent` (làm mới ngầm): KHÔNG cổng, KHÔNG mờ, chỉ thay phần đổi.
   * @param resetOpen true = đổi lọc (mỗi tầng về trang 1); false = giữ số trang đã «Xem thêm»; @param keepSelection giữ các ngày đã tích; @param silent làm mới ngầm.
   * @param after chạy khi CHÍNH lượt này về (xong hoặc hỏng); bị lượt mới thay / đã đổi khách sạn thì không chạy. Tác dụng phụ: gọi GetSummary / GetCalendar / GetRooms; đổi dữ liệu trang khi về; lỗi ⇒ `loadError`.
   */
  load(resetOpen: boolean, keepSelection: boolean, silent: boolean, after?: () => void): void {
    const st = this.st;
    const h = st.host;
    if (!st.systemDate) return;
    const seq = ++st.seq;
    const dept = h.roleContext.currentDepartment;
    this.inflight?.unsubscribe();
    st.revealRoomId = null;
    // Thao tác không đổi tập đang xem («Hôm nay» đang đúng ngày, «Xoá lọc» khi không có gì) giữ số trang và lựa chọn (RP3-02 / 03).
    const req = st.request(resetOpen && st.request(false).sig !== st.loadedSig);
    st.filter = req.filter;
    st.lastRequest = req;
    if (!silent) {
      if (!st.firstLoading) st.firstShell = false;
      st.loadError = null;
      st.gate.start();
      // Đổi khoảng xem / bộ lọc ⇒ bỏ chọn NGAY (chỉ số ngày + tập phòng đã chọn không còn đúng) kèm câu báo; Làm mới / ngầm giữ nguyên.
      if (!keepSelection && req.sig !== st.loadedSig) {
        this.picker.dropPicks(true);
        this.picker.dropRooms();
      }
    }
    this.inflight = this.fetchView(req).subscribe({
      next: (data) => {
        if (staleRead(h.destroyed, seq, st.seq, dept, h.roleContext.currentDepartment)) return;
        if (!silent) st.epoch++;
        this.apply(req, data);
        st.gate.stop();
        h.notify();
        after?.();
      },
      error: () => {
        if (staleRead(h.destroyed, seq, st.seq, dept, h.roleContext.currentDepartment)) return;
        st.gate.stop();
        st.loadError = st.firstLoading ? 'first' : 'stale';
        h.notify();
        after?.();
      },
    });
  }

  /** Nạp lại theo bộ lọc hiện tại (giữ số trang đã «Xem thêm» khi `resetOpen` = false). */
  reload(resetOpen: boolean, keepSelection = false): void {
    this.load(resetOpen, keepSelection, false);
  }

  /**
   * Hàm làm gì: gọi API cho MỘT yêu cầu: GetSummary ‖ GetCalendar (Lịch) rồi GetRooms của từng tầng (≤ 4 cùng lúc).
   * @param req yêu cầu đã chụp. @returns dữ liệu một lần phát (lỗi tóm tắt / Lịch ⇒ ném lỗi; lỗi MỘT tầng ⇒ tầng đó mang `error`). Tác dụng phụ: gọi mạng.
   */
  private fetchView(req: LoadRequest): Observable<RoomPlanViewData> {
    const h = this.st.host;
    const summary$ = h.service.getSummary(req.filter).pipe(map((res) => this.read<RoomPlanSummaryDTO>(res)));
    const calendar$: Observable<RoomPlanCalendarDTO | null> = req.cal
      ? h.service.getCalendar({ fromDate: req.from, days: req.dayCount, roomTypeIds: req.filter.roomTypeIds }).pipe(map((res) => this.read<RoomPlanCalendarDTO>(res)))
      : of(null);
    return forkJoin([summary$, calendar$]).pipe(switchMap(([summary, calendar]) => {
      const floors = visibleGroups(summary);
      const seeds: GroupSeed[] = floors.map((g) => { const key = floorKey(g.floorId); return { key, floorId: g.floorId, outOfSet: false, total: g.roomCount, pages: req.pages[key] ?? 1 }; });
      if (!bookingNoMatch(summary.bookingResultCode) && summary.outOfSetCount > 0) {
        seeds.push({ key: OUT_GROUP_KEY, floorId: null, outOfSet: true, total: summary.outOfSetCount, pages: req.outPage });
      }
      // Lượt lỗi mà tầng đã có phòng CÙNG bộ lọc (sig không đổi) ⇒ giữ phòng cũ + cờ stale (RP-01); khác bộ lọc ⇒ phòng cũ sai nghĩa, không giữ.
      const previousOf = (key: string): RoomPlanGroupView | null => (req.sig === this.st.loadedSig ? this.st.groupByKey(key) ?? null : null);
      return fetchGroups(seeds, this.queryOf(req), this.page$, h.translate.instant('room-plan.loadError'), undefined, previousOf).pipe(map((list): RoomPlanViewData => {
        const groups: Record<string, RoomPlanGroupView> = {};
        let outGroup: RoomPlanGroupView | null = null;
        for (const g of list) { if (g.key === OUT_GROUP_KEY) outGroup = g; else groups[g.key] = g; }
        return { summary, displayTotals: displayTotalsOf(summary.displayTotals), zones: zonesOf(floors), groups, outGroup, days: req.cal ? dayRange(req.from, req.dayCount) : [], calendar };
      }));
    }));
  }

  /** Bóc phong bì: lỗi ⇒ ném (câu của máy chủ). */
  private read<T>(res: unknown): T {
    const h = this.st.host;
    const result = h.adapter.mutation(res);
    const dto = h.adapter.payload<T>(res);
    if (!result.ok || !dto) throw new Error(result.message ?? '');
    return dto;
  }

  /** Câu truy vấn GetRooms của một nhóm ở trang `page` theo yêu cầu đã chụp (Lịch gửi FromDate + Days để nhận thanh đơn). */
  private queryOf(req: LoadRequest): RoomsQueryOf {
    const range = req.cal ? { fromDate: req.from, days: req.dayCount } : null;
    return (seed, page) => buildRoomsQuery(req.filter, req.tiles, { floorId: seed.floorId, outOfSet: seed.outOfSet }, page, this.st.pageSize, range);
  }

  /** Một trang GetRooms đã bóc (lỗi ⇒ ném). */
  private readonly page$: FetchRoomsPage = (query: RoomPlanRoomsQuery) => this.st.host.service.getRooms(query).pipe(map((res) => {
    const r = this.st.host.adapter.mutation(res);
    if (!r.ok) throw new Error(r.message ?? '');
    return readPage<RoomPlanRoomDTO>(res);
  }));

  /**
   * Hàm làm gì: dữ liệu về ⇒ phủ lại buồng phòng ĐANG CHỜ GHI, thay MỘT lần giữ đối tượng cũ nếu nội dung bằng nhau; ghi nhớ cho lần chuyển chế độ.
   * @param req yêu cầu đã chụp; @param data dữ liệu vừa về. Tác dụng phụ: gán dữ liệu trang + chip + «Cập nhật lúc».
   */
  private apply(req: LoadRequest, data: RoomPlanViewData): void {
    const st = this.st;
    const switched = !!st.loadedSig && req.sig !== st.loadedSig;   // lưới đổi bộ lọc / bộ ngày so với lưới người dùng vừa bấm chọn
    const overlaid = overlayPending(data, st.hkPending, (room, value) => { const next = roomAfterHousekeeping(room, value); return { next, keep: st.keepsRoomNow(next) }; });
    st.useData(overlaid, true);
    st.loadedSig = req.sig;
    st.loadedAt = Date.now();
    st.updatedText = clockText(new Date());
    st.loadError = hasStaleGroup(data) ? 'stale' : null;
    st.bookingNote = st.summary?.bookingMessage ?? '';
    st.cache[req.cal ? 'calendar' : 'board'] = { data: st.currentData(), sig: req.sig, at: st.loadedAt };
    this.restorer.keep();
    this.picker.reconcile(switched);
    const find = st.waitingFind; st.waitingFind = null; find?.();                              // tìm phòng đã chờ lưới (RP4-02)
  }

  // ── Làm mới ──────────────────────────────────────────────────────────────────

  /** Bật tự nạp mỗi `refreshSeconds` giây (mặc định 30 — R-05-01-17); bỏ qua khi tab ẩn, đang nạp, hoặc có hộp mở (UI-05-01-7). */
  private startTimer(): void {
    this.timer?.unsubscribe();
    const seconds = this.st.context?.refreshSeconds || ROOM_PLAN_REFRESH_SECONDS;
    this.timer = interval(seconds * 1000).subscribe(() => { if (!this.st.host.destroyed && !this.st.host.dialog.openDialogs.length) this.refreshSilently(); });
  }

  /** Làm mới NGẦM: không mờ, không khung xương, chỉ thay phần đổi; bỏ qua khi tab ẩn / đang nạp. @param after chạy khi lượt đọc đó về (bỏ qua thì không chạy — người gọi tự báo trước). Tác dụng phụ: có thể bắt đầu một lượt nạp ngầm. */
  refreshSilently(after?: () => void): void {
    if (typeof document !== 'undefined' && document.hidden) return;
    if (this.st.firstLoading || this.st.gate.loading) return;
    this.load(false, true, true, after);
  }

  /** Làm mới (nút đầu trang): giữ dữ liệu + lựa chọn, vạch tiến trình + mờ nhẹ qua cổng trễ, nạp lại (giữ số trang). Chưa có D ⇒ nạp lại ngữ cảnh. */
  refresh(): void {
    if (!this.st.systemDate) { this.loadContext(); return; }
    this.load(false, true, false);
  }

  /** «Thử lại» của lỗi nạp cả thân (`first`) hoặc dải «Không làm mới được» (`stale`). */
  retryLoad(): void {
    this.load(this.st.loadError === 'first', this.st.loadError !== 'first', false);
  }

  // ── Bộ lọc / chế độ xem ──────────────────────────────────────────────────────

  /**
   * Hàm làm gì: đổi chế độ xem ⇒ chế độ kia ĐÃ có dữ liệu khớp bộ lọc thì dùng NGAY (không nạp, không khung xương, giữ cuộn của Lịch); dữ liệu cũ ⇒ dùng ngay rồi nạp lại (mờ nhẹ);
   * chưa từng nạp ⇒ khung xương qua cổng trễ. Dựng lại chip. Tác dụng phụ: đổi dữ liệu; bỏ tìm phòng + lựa chọn ngày; nhớ dữ liệu / cuộn của chế độ vừa rời.
   */
  onViewChanged(): void {
    const st = this.st;
    const h = st.host;
    const leaving: RoomPlanView = st.isCalendar ? 'board' : 'calendar';
    if (st.summary && !st.firstLoading) st.cache[leaving] = { data: st.currentData(), sig: st.loadedSig, at: st.loadedAt };
    if (leaving === 'calendar') st.calScroll = this.calendarRef()?.scrollPos() ?? st.calScroll;
    this.inflight?.unsubscribe(); st.seq++; st.gate.stop();
    st.clearSearch();
    if (!st.batch) st.clearPicks();
    this.picker.dropPicks(true);
    const now = st.view;
    const req = st.request(true);
    const hit = st.cache[now];
    if (hit) {
      st.useData(hit.data, false);
      st.loadedSig = hit.sig; st.loadedAt = hit.at;
      if (hit.sig === req.sig) { st.lastRequest = req; st.filter = req.filter; }
      st.loadError = hasStaleGroup(hit.data) ? 'stale' : null;
      if (now === 'calendar' && st.calScroll) { const pos = st.calScroll; afterNextRender(() => this.calendarRef()?.restoreScroll(pos), { injector: this.injector }); }
      if (hit.sig !== req.sig) this.load(true, true, false);                                  // bộ lọc đã đổi từ lúc rời ⇒ nạp lại, nội dung cũ mờ nhẹ
      else if (Date.now() - hit.at > (st.context?.refreshSeconds || ROOM_PLAN_REFRESH_SECONDS) * 1000) this.load(false, true, true);   // quá cũ ⇒ làm mới ngầm
    } else {
      st.zones = []; st.groups = {}; st.outGroup = null; st.calendar = null; st.displayTotals = null;
      st.days = now === 'calendar' ? dayRange(st.fromIso, st.dayCount) : [];
      st.firstLoading = true;
      st.firstShell = true;
      st.buildChips();
      this.load(true, true, false);
    }
    h.notify();
  }

  /** Ô Ngày đầu đổi ⇒ kẹp cận D ± 366 rồi nạp (giữ số trang). Tác dụng phụ: có thể sửa lại giá trị ô; nạp lại. */
  onDateChanged(): void {
    const st = this.st;
    const iso = isoDate(st.host.form.get('fromDate')?.value);
    if (!iso) return;
    const clamped = clampFrom(iso, st.context?.minFromDate, st.context?.maxFromDate);
    if (clamped !== iso) st.host.form.patchValue({ fromDate: localDate(clamped) }, { emitEvent: false });
    this.reload(false);
    st.host.notify();
  }

  /** «Hôm nay» ⇒ Ngày đầu = ngày đầu mặc định của ngữ cảnh (D − 5) rồi nạp. */
  today(): void {
    this.st.host.form.patchValue({ fromDate: localDate(this.st.context?.defaultFromDate) ?? null }, { emitEvent: false });
    this.reload(false);
  }

  /** ‹ › ⇒ lùi / tiến MỘT khoảng xem (kẹp cận) rồi nạp. @param direction -1 lùi, 1 tiến. */
  shift(direction: -1 | 1): void {
    const st = this.st;
    st.host.form.patchValue({ fromDate: localDate(shiftFrom(st.fromIso, st.dayCount, direction, st.context)) }, { emitEvent: false });
    this.reload(false);
  }

  /** Bấm chip ⇒ bật / tắt ô lọc; số trên chip KHÔNG đổi (R-05-01-25); về trang 1. @param chip chip được bấm. */
  onChip(chip: StatusChip): void {
    this.st.tiles = toggleTile(this.st.tiles, chip.key as TileKey);
    this.reload(true);
  }

  /** Mã đặt phòng — Enter / gõ xong ⇒ kiểm 2–20 ký tự bằng validator của ô (lõi báo), hợp lệ và khác lần trước thì nạp lại từ trang 1. */
  applyBookingRef(): void {
    const ctrl = this.st.host.form.get('bookingReference')!;
    ctrl.markAsTouched();
    if (ctrl.invalid) return;
    if ((this.st.filter.bookingReference ?? '') === String(ctrl.value ?? '').trim()) return;
    this.reload(true);
  }

  /** Xoá lọc ⇒ bộ lọc + chip về mặc định, bỏ tìm phòng, nạp lại (giữ chế độ xem + ngày + khoảng xem). */
  clearFilters(): void {
    const st = this.st;
    st.statuses = [];
    st.host.form.patchValue({ roomTypeIds: [], zoneIds: [], floorIds: [], bookingReference: '', keyword: '' }, { emitEvent: false });
    st.floorChoices = this.floorsOf([]);
    st.tiles = defaultTiles();
    st.clearSearch(); st.bookingNote = '';
    this.reload(true);
  }

  // ── Xem thêm / thử lại từng tầng ─────────────────────────────────────────────

  /** Yêu cầu của lưới ĐANG hiện. Lượt mới hơn chưa về / lỗi (lưới là bộ lọc cũ) ⇒ nạp lại cả và trả null: nạp nối lúc này sẽ trộn hai bộ lọc (RP2-06). */
  private shownRequest(): LoadRequest | null {
    const req = this.st.lastRequest;
    if (req && req.sig === this.st.loadedSig) return req;
    this.load(true, false, false);
    return null;
  }

  /**
   * Hàm làm gì: nạp NỐI các trang `pageIndex + 1 … upto` của MỘT nhóm: dòng đó chờ tại chỗ (nút khoá + icon xoay; phòng đang hiện giữ nguyên), xong nối dưới dòng cuối. Lỗi ⇒ mở khoá + thông báo nhỏ.
   * @param key khoá nhóm; @param upto trang cuối cần nạp; @param done chạy sau khi nối xong. Tác dụng phụ: gọi GetRooms.
   */
  appendPages(key: string, upto: number, done: () => void = () => undefined): void {
    const st = this.st;
    const h = st.host;
    const g = st.groupByKey(key);
    if (!g || g.loading) return;
    const req = this.shownRequest();
    if (!req) return;
    st.setGroup(key, { ...g, loading: true });
    const seq = st.seq;
    const queryOf = this.queryOf(req);
    const seed: GroupSeed = { key, floorId: g.floorId, outOfSet: g.outOfSet, total: g.total, pages: 1 };
    const pages: number[] = [];
    for (let p = g.pageIndex + 1; p <= upto; p++) pages.push(p);
    from(pages).pipe(concatMap((p) => this.page$(queryOf(seed, p)!)), toArray()).subscribe({
      next: (list) => {
        if (seq !== st.seq || h.destroyed) return;
        const added = list.flatMap((r) => r.items);
        const rooms = [...g.rooms, ...added];
        const next: RoomPlanGroupView = { ...g, rooms, total: list.length ? list[list.length - 1].total : g.total, pageIndex: g.pageIndex + list.length, loading: false, error: '' };
        st.setGroup(key, next);
        st.revealRoomId = firstNewRoomId(g.rooms.length, rooms);
        st.liveNote = h.translate.instant('room-plan.load.moreLoaded', { n: added.length });
        done();
        h.notify();
      },
      error: () => {
        if (seq !== st.seq || h.destroyed) return;
        st.setGroup(key, { ...g, loading: false });
        h.gSnack.warn({ title: h.translate.instant('room-plan.load.failStale') });
        h.notify();
      },
    });
  }

  /** «Xem thêm n phòng» của MỘT tầng ⇒ nối trang kế. @param key khoá nhóm. */
  onLoadMore(key: string): void {
    const g = this.st.groupByKey(key);
    if (!g || g.loading || g.rooms.length >= g.total) return;
    this.st.liveNote = '';
    this.appendPages(key, g.pageIndex + 1);
  }

  /** Thử lại nhóm lỗi ⇒ khung xương ở dòng đó rồi nạp lại các trang đã nạp. @param key khoá nhóm. */
  onRetry(key: string): void {
    const st = this.st;
    const h = st.host;
    const g = st.groupByKey(key);
    if (!g) return;
    const req = this.shownRequest();
    if (!req) return;
    st.setGroup(key, { ...g, loading: true, error: '' });
    const seq = st.seq;
    const seed: GroupSeed = { key, floorId: g.floorId, outOfSet: g.outOfSet, total: g.total, pages: Math.max(1, g.pageIndex) };
    fetchGroup(seed, this.queryOf(req), this.page$, h.translate.instant('room-plan.loadError'), () => g).subscribe((next) => {
      if (seq !== st.seq || h.destroyed) return;
      st.setGroup(key, next);
      h.notify();
    });
  }
}
