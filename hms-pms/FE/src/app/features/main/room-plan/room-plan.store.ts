// room-plan.store.ts — TRẠNG THÁI của trang «Sơ đồ phòng» (một thể hiện cho mỗi trang — `providers` của `RoomPlanComponent`). Chỉ giữ dữ liệu + thao tác ĐỒNG BỘ trên dữ liệu:
// ngữ cảnh · dữ liệu đang hiện (tóm tắt, bảng trạng thái hiển thị, khu ▸ tầng, phòng, Lịch) · bộ nhớ theo chế độ xem · chip · cổng nạp có trễ · lựa chọn / lô buồng phòng đang giữ ·
// phép đổi buồng phòng LẠC QUAN trên dữ liệu. Việc gọi API nằm ở `room-plan.loader.ts` (nạp) · `room-plan.housekeeping.ts` (buồng phòng) · `room-plan.picker.ts` (chọn).
// Thân trình bày (`parts/`) chỉ nhận `@Input` — tham chiếu dữ liệu giữ NGUYÊN khi nội dung không đổi (`parts/room-plan-load.util.ts`) để làm mới ngầm không vẽ lại.

import { Injectable } from '@angular/core';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { LoadGate } from '../../shared/stable-load.util';
import { ROOM_PLAN_DEFAULT_DAYS, ROOM_PLAN_PAGE_SIZE } from './room-plan.model';
import type { RoomPlanCalendarDTO, RoomPlanContextDTO, RoomPlanCountsDTO, RoomPlanFilterQuery, RoomPlanRoomDTO, RoomPlanRoomHitDTO, RoomPlanSummaryDTO } from './room-plan.model';
import { BASE_TILES, HOUSEKEEPING_TILES, URGENT_TILE, defaultTiles, filterQuery, isoDate, tileCount, tileParams } from './room-plan.util';
import type { RoomPlanZoneView, TileKey, TileState } from './room-plan.util';
import { keepsRoom, mapRoomInView } from './room-plan-data.util';
import type { RoomPlanPickedHk, RoomPlanViewData } from './room-plan-data.util';
import type { LoadRequest, RoomPlanHost, RoomPlanView, SelectionStrip } from './room-plan.host';
import { OUT_GROUP_KEY } from './parts/room-plan-calendar.util';
import type { RoomPlanGroupView } from './parts/room-plan-calendar.util';
import type { RoomPlanCalendarScale } from './parts/room-plan-calendar.component';
import { roomAfterHousekeeping } from './parts/room-plan-hk.util';
import { keepEqual, stableGroup, stableGroups } from './parts/room-plan-load.util';
import type { DaySelection } from './parts/room-plan-selection.util';
import type { HourPick } from './parts/room-plan-hours.util';

/** Giữ khung xương / mờ tối thiểu chừng này (ms) khi đã hiện — không chớp (mặc định lõi 300). */
export const LOAD_MIN_SHOWN_MS = 400;

/** Dữ liệu đã nạp của MỘT chế độ xem (Lịch ↔ Bảng phòng chuyển lại thì dùng ngay nếu chữ ký còn khớp). */
export interface ViewCache { data: RoomPlanViewData; sig: string; at: number; }

@Injectable()
export class RoomPlanStore {
  host!: RoomPlanHost;

  // ── Ngữ cảnh ──
  /** Thân trang: đang nạp ngữ cảnh · sẵn sàng · lỗi nạp ngữ cảnh. */
  pageState: 'loading' | 'ready' | 'error' = 'loading';
  errorMessage = '';
  context: RoomPlanContextDTO | null = null;
  minFrom: Date | undefined;
  maxFrom: Date | undefined;
  floorChoices: { id: number; name: string }[] = [];

  // ── Nạp ──
  /** Cổng «đang nạp» CÓ TRỄ: nạp xong < 250 ms ⇒ không hiện gì; đã hiện thì giữ ≥ 400 ms. */
  gate!: LoadGate;
  /** Thân CHƯA có dữ liệu của chế độ đang xem ⇒ khung xương ĐÚNG hình (hiện sau ngưỡng trễ của `gate`; trước đó vẽ VÔ HÌNH giữ chỗ). */
  firstLoading = false;
  firstShell = false;
  /** Lỗi nạp: `first` = chưa có dữ liệu (thân hiện lỗi + Thử lại) · `stale` = còn dữ liệu cũ (giữ nguyên + dải nhỏ «Không làm mới được — Thử lại»). */
  loadError: 'first' | 'stale' | null = null;
  /** «Cập nhật lúc HH:mm:ss» (lần nạp thành công gần nhất, kể cả làm mới ngầm). */
  updatedText = '';
  /** «Đời» dữ liệu cho thân: tăng khi dữ liệu thay do thao tác, KHÔNG tăng ở làm mới ngầm. */
  epoch = 0;
  /** Số thứ tự lượt nạp mới nhất — kết quả của lượt CŨ bị bỏ (đổi nhanh liên tiếp không nhảy lùi). */
  seq = 0;
  revealRoomId: number | null = null;
  liveNote = '';
  /** Yêu cầu của lượt nạp gần nhất (bộ lọc lúc đó — `keepsRoom` / Chọn tất cả dùng lại). */
  filter: RoomPlanFilterQuery = { roomTypeIds: [], zoneIds: [], floorIds: [], bookingReference: null };
  /** Dữ liệu đã nạp theo chế độ xem + chữ ký / giờ của dữ liệu ĐANG hiện. */
  cache: Partial<Record<RoomPlanView, ViewCache>> = {};
  loadedSig = '';
  loadedAt = 0;
  /** Yêu cầu của lượt nạp MỚI NHẤT. `lastRequest.sig !== loadedSig` ⇒ lượt đó chưa về / lỗi, lưới đang là bộ lọc CŨ (không nạp nối, không «Chọn tất cả»). */
  lastRequest: LoadRequest | null = null;
  /** Vị trí cuộn của Lịch lúc rời Lịch — quay lại thì đặt lại. */
  calScroll: { left: number; top: number } | null = null;

  // ── Dữ liệu đang hiện ──
  tiles: TileState = defaultTiles();
  counts: RoomPlanCountsDTO | null = null;
  baseChips: StatusChip[] = [];
  hkChips: StatusChip[] = [];
  /** Hàng chip MỘT cụm của Lịch (năm ô nền + «Bẩn»). */
  rowChips: StatusChip[] = [];
  summary: RoomPlanSummaryDTO | null = null;
  /** Bảng trạng thái hiển thị (mã → số phòng) của máy chủ; null khi API chạy bản cũ (popover hiện «—»). */
  displayTotals: Record<number, number> | null = null;
  zones: RoomPlanZoneView[] = [];
  groups: Record<string, RoomPlanGroupView> = {};
  outGroup: RoomPlanGroupView | null = null;
  days: string[] = [];
  calendar: RoomPlanCalendarDTO | null = null;
  /** Lọc theo TRẠNG THÁI HIỂN THỊ của phòng: phía màn, trên phòng đã nạp (hai chiều với ô lọc ở cột Phòng của Lịch). */
  statuses: number[] = [];

  // ── Tìm phòng ──
  hits: RoomPlanRoomHitDTO[] | null = null;
  keywordNote: string | null = null;
  /** Câu của máy chủ dưới ô Mã đặt phòng (TOO_MANY_BOOKINGS …). */
  bookingNote = '';
  highlightRoomId: number | null = null;
  /** Tăng mỗi lần nhảy tới một phòng ⇒ thân cuộn lại kể cả khi vẫn là phòng đó (RP4-04). */
  highlightTick = 0;
  /** Số lượt tìm / nhảy / bỏ tìm — câu trả lời và đợt nạp nối của lượt cũ bị bỏ (RP4-01). */
  searchSeq = 0;
  /** Kết quả tìm về khi lưới chưa có dữ liệu để đối chiếu — chạy sau lần nạp kế tiếp (RP4-02). */
  waitingFind: (() => void) | null = null;

  /** Tô sáng một phòng và yêu cầu thân cuộn tới. */
  highlight(roomId: number): void {
    this.highlightRoomId = roomId;
    this.highlightTick++;
  }

  /** Bỏ tìm phòng: xoá kết quả, tô sáng, ghi chú; huỷ lượt đang chờ. */
  clearSearch(): void {
    this.searchSeq++;
    this.waitingFind = null;
    this.hits = null;
    this.highlightRoomId = null;
    this.keywordNote = null;
  }

  // ── Lựa chọn / buồng phòng ──
  /** Các ngày trống đã tích theo từng phòng (Lịch). */
  selection: DaySelection | null = null;
  selectionNote = '';
  /** Thang Giờ: đoạn giờ đang chọn để tạo đơn + chữ của nó ở dải chọn (R-05-01-53). */
  hourPick: HourPick | null = null;
  hourSummary = '';
  strip: SelectionStrip = { summary: '', tip: '', error: '', canCreate: false };
  /** Giá trị buồng phòng ĐANG CHỜ GHI theo mã phòng — làm mới ngầm không được ghi đè (phủ lại lên dữ liệu mới nạp). */
  readonly hkPending = new Map<number, number>();
  /** Phòng đang ghi buồng phòng (đối tượng MỚI mỗi lần đổi — phần OnPush thấy). */
  hkPendingIds: ReadonlySet<number> = new Set<number>();
  /** Bảng phòng: các phòng đã tích (chọn nhiều); đối tượng MỚI mỗi lần đổi. */
  selected: ReadonlySet<number> = new Set<number>();
  /** Mã + buồng phòng của các phòng đã tích LÚC TÍCH — giá trị mong đợi của lô (R-05-03-8, R-05-03-16); làm mới ngầm KHÔNG được thay. Chỉ đổi khi chính trang ghi được (`rememberWrite`). */
  readonly pickInfo = new Map<number, RoomPlanPickedHk>();
  /** Phòng đã tích tạm rời lưới vì lượt đổi nhanh ĐANG ghi (giữ giá trị lúc tích); không thuộc lô cho tới khi hiện lại. */
  readonly parked = new Map<number, RoomPlanPickedHk>();
  /** Lô đang chạy — khoá nút + ô chọn. Một yêu cầu đồng bộ nên không có số đã chạy. */
  batch: { total: number } | null = null;
  /** Lệnh «Thử lại» / «Tiếp tục» của hộp kết quả đang bay (hộp có thể đã đóng) — chỉ khoá năm nút của thanh lô, vẫn tích phòng được. */
  resending: { total: number } | null = null;

  /** Gắn trang (một lần, lúc dựng trang) + dựng cổng nạp. */
  bind(host: RoomPlanHost): void {
    this.host = host;
    this.gate = new LoadGate(() => host.notify(), { minShown: LOAD_MIN_SHOWN_MS });
  }

  // ── Đọc nhanh từ form / ngữ cảnh ──

  /** Ngày hệ thống (yyyy-MM-dd) của khách sạn đang chọn — mốc của mọi ô «hôm nay» / chặn ngày quá khứ; null = chưa có ngữ cảnh. */
  get systemDate(): string | null { return isoDate(this.context?.systemDate); }
  /** Cỡ trang GetRooms: theo ngữ cảnh máy chủ, mặc định 50 (trần của API). */
  get pageSize(): number { return this.context?.pageSize || ROOM_PLAN_PAGE_SIZE; }
  /** Số phòng tối đa của một đơn (CF-10). */
  get maxRooms(): number { return Math.max(1, this.context?.maxRoomsPerReservation ?? 1); }
  /** true khi đang ở Lịch; false = Bảng phòng (màn mở ở Bảng phòng — `?view=calendar` mới mở Lịch). */
  get isCalendar(): boolean { return this.host.form.get('view')?.value !== 'board'; }
  /** Chế độ xem hiện tại: 'calendar' | 'board'. */
  get view(): RoomPlanView { return this.isCalendar ? 'calendar' : 'board'; }
  /** Cách tô màu thanh đơn của Lịch: theo nhóm đơn hoặc theo trạng thái. */
  get colorMode(): 'group' | 'status' { return this.host.form.get('colorMode')?.value === 'status' ? 'status' : 'group'; }
  /** Thang thời gian của Lịch: 'day' (chọn ngày tạo đơn) | 'hour' (thanh theo giờ thật, quét đoạn giờ tạo đơn). */
  get scale(): RoomPlanCalendarScale { return this.host.form.get('scale')?.value === 'hour' ? 'hour' : 'day'; }
  /** Bảng phòng ở chế độ gọn (bảng một dòng mỗi phòng) hay thẻ. */
  get compact(): boolean { return !!this.host.form.get('compact')?.value; }
  /** Chế độ gọn mà CHƯA chọn khu / tầng ⇒ hiện «Chọn khu hoặc tầng» thay danh sách cả khách sạn (R-05-02-31). */
  get needFloor(): boolean {
    const v = this.host.form.value;
    return !this.isCalendar && this.compact && !(Array.isArray(v.zoneIds) && v.zoneIds.length) && !(Array.isArray(v.floorIds) && v.floorIds.length);
  }
  /** Chữ «Tổng n» (dấu chờ «–» khi chưa có số). */
  get totalText(): string { return this.counts ? String(tileCount(this.counts, 'total')) : '–'; }
  /** Ngày đầu đang chọn 'yyyy-MM-dd' (ô trống ⇒ ngày đầu mặc định của ngữ cảnh). */
  get fromIso(): string { return isoDate(this.host.form.get('fromDate')?.value) ?? isoDate(this.context?.defaultFromDate) ?? ''; }
  /** Khoảng xem đang chọn (7 / 15 / 31). */
  get dayCount(): number {
    const d = Number(this.host.form.get('days')?.value);
    return [7, 15, 31].includes(d) ? d : ROOM_PLAN_DEFAULT_DAYS;
  }

  /**
   * Hàm làm gì: chụp YÊU CẦU nạp từ ô lọc + chip + khoảng xem + số trang đã nạp của từng tầng (và chữ ký của chúng).
   * @param resetOpen true ⇒ mọi tầng về trang 1. @returns yêu cầu. Tác dụng phụ: không.
   */
  request(resetOpen: boolean): LoadRequest {
    const cal = this.isCalendar;
    const filter = filterQuery(this.host.form.getRawValue(), cal);
    const tiles = { ...this.tiles };
    const from = this.fromIso;
    const dayCount = this.dayCount;
    const pages: Record<string, number> = {};
    for (const g of Object.values(this.groups)) pages[g.key] = resetOpen ? 1 : g.pageIndex;
    return {
      cal, filter, tiles, from, dayCount, pages, outPage: resetOpen ? 1 : (this.outGroup?.pageIndex ?? 1),
      sig: JSON.stringify({ cal, filter, tiles, from: cal ? from : '', dayCount: cal ? dayCount : 0 }),
    };
  }

  // ── Chip ──

  /**
   * Hàm làm gì: dựng hai cụm chip (nhãn đã dịch; số «–» khi chưa có): Lịch = năm ô nền + «Bẩn»; Bảng phòng = năm ô nền | năm ô buồng phòng + «Cần dọn gấp». Số lấy từ `Counts` của máy chủ.
   * Tác dụng phụ: đổi `baseChips` / `hkChips` / `rowChips` (giữ tham chiếu khi nội dung không đổi).
   */
  buildChips(): void {
    const chip = (key: TileKey, id: number): StatusChip => ({
      key, id, name: this.host.translate.instant(`room-plan.tile.${key}`), count: this.counts ? tileCount(this.counts, key) : null,
    });
    // «Hỏng» đứng CUỐI, tách khỏi tổng (Tổng không gồm Hỏng — decisions Q2).
    const order = ['vacant', 'occupied', 'reserved', 'dueOut', 'outOfOrder'];
    this.baseChips = keepEqual(this.baseChips, order.map((k) => BASE_TILES.find((t) => t.key === k)!).map((t) => chip(t.key, t.status)));
    this.hkChips = keepEqual(this.hkChips, this.isCalendar
      ? [chip('dirty', 10)]
      : [...HOUSEKEEPING_TILES.map((t) => chip(t.key, 10 + t.status)), chip(URGENT_TILE, 20)]);
    this.rowChips = keepEqual(this.rowChips, [...this.baseChips, ...this.hkChips]);
  }

  // ── Dữ liệu đang hiện ──

  /** Chụp dữ liệu ĐANG hiện (để nhớ cho lần chuyển chế độ). */
  currentData(): RoomPlanViewData {
    return { summary: this.summary!, displayTotals: this.displayTotals, zones: this.zones, groups: this.groups, outGroup: this.outGroup, days: this.days, calendar: this.calendar };
  }

  /**
   * Hàm làm gì: đặt dữ liệu đã có vào các trường của trang (từ lượt nạp mới — có ổn định tham chiếu; hoặc từ bộ nhớ chế độ — dùng nguyên).
   * @param d dữ liệu; @param stabilize true ⇒ giữ đối tượng cũ nếu bằng nhau. Tác dụng phụ: đổi trường + chip + `firstLoading`.
   */
  useData(d: RoomPlanViewData, stabilize: boolean): void {
    this.summary = stabilize ? keepEqual(this.summary, d.summary) : d.summary;
    this.displayTotals = stabilize ? keepEqual(this.displayTotals, d.displayTotals) : d.displayTotals;
    this.counts = this.summary.counts;
    this.zones = stabilize ? keepEqual(this.zones, d.zones) : d.zones;
    this.days = stabilize ? keepEqual(this.days, d.days) : d.days;
    this.calendar = stabilize ? keepEqual(this.calendar, d.calendar) : d.calendar;
    this.groups = stabilize ? stableGroups(this.groups, d.groups) : d.groups;
    this.outGroup = d.outGroup && stabilize ? stableGroup(this.outGroup, d.outGroup) : d.outGroup;
    this.firstLoading = false;
    this.buildChips();
  }

  /** Bỏ mọi dữ liệu đang hiện (đổi khách sạn / nạp lại từ đầu). */
  clearData(): void {
    this.counts = null; this.summary = null; this.displayTotals = null; this.zones = []; this.groups = {}; this.outGroup = null; this.calendar = null;
    this.cache = {}; this.loadedSig = ''; this.loadedAt = 0; this.calScroll = null;
  }

  /** Thay trạng thái MỘT nhóm bằng đối tượng mới (thân OnPush cần tham chiếu mới). */
  setGroup(key: string, view: RoomPlanGroupView): void {
    if (key === OUT_GROUP_KEY) this.outGroup = view;
    else this.groups = { ...this.groups, [key]: view };
  }

  /** Nhóm phòng theo khoá ('f<tầng>' hoặc nhóm ngoài tập); null khi chưa có. @param key khoá nhóm. */
  groupByKey(key: string): RoomPlanGroupView | null {
    return key === OUT_GROUP_KEY ? this.outGroup : (this.groups[key] ?? null);
  }

  /** Mọi phòng đang nạp (các tầng + nhóm ngoài tập cho thuê). */
  allRooms(): RoomPlanRoomDTO[] {
    return [...Object.values(this.groups).flatMap((g) => g.rooms), ...(this.outGroup?.rooms ?? [])];
  }

  /** Tìm phòng đang nạp theo Id (mọi tầng + nhóm ngoài tập); null khi chưa nạp. @param id Id phòng. */
  roomById(id: number): RoomPlanRoomDTO | null {
    return this.allRooms().find((r) => r.id === id) ?? null;
  }

  // ── Buồng phòng lạc quan ──

  /** Có ô lọc buồng phòng / cần dọn gấp đang bật không (khi đó phòng đổi giá trị có thể vào / ra khỏi tập đang xem ⇒ cần nạp ngầm lại sau khi ghi). */
  hkFilterActive(): boolean {
    return ([...HOUSEKEEPING_TILES.map((t) => t.key), URGENT_TILE] as TileKey[]).some((k) => !!this.tiles[k]);
  }

  /** Chip đang THU HẸP lưới Lịch (bỏ bớt ô nền hoặc bật «Bẩn») — khi đó bảng số của cả tập không còn khớp phòng trên lưới. */
  get chipsNarrowed(): boolean {
    const p = tileParams(this.tiles, true);
    return !p || !!p.baseStatuses || !!p.housekeepingStatuses.length;
  }

  /** Phòng đã đổi có còn khớp ô lọc đang bật không (không khớp ⇒ biến mất khỏi nhóm ngay, số «x/y phòng» giảm theo). */
  keepsRoomNow(room: RoomPlanRoomDTO): boolean {
    return keepsRoom(this.filter, this.tiles, this.isCalendar ? { fromDate: this.fromIso, days: this.dayCount } : null, this.pageSize, room);
  }

  /**
   * Hàm làm gì: đặt buồng phòng của MỘT phòng ở MỌI nơi giữ dữ liệu — trang đang hiện (nhóm + số đếm + chip + bảng trạng thái), bộ nhớ của chế độ kia (Lịch ↔ Bảng phòng đổi lại vẫn đúng).
   * Phòng không còn khớp ô lọc ⇒ rời nhóm. @param id mã phòng; @param value buồng phòng mới. Tác dụng phụ: gán dữ liệu trang + `cache`.
   */
  hkApply(id: number, value: number): void {
    const room = this.roomById(id);
    if (!room || !this.summary || room.housekeepingStatus === value) return;
    const next = roomAfterHousekeeping(room, value);
    const keep = this.keepsRoomNow(next);
    const here = mapRoomInView(this.currentData(), id, next, keep);
    // Phòng rời tập đang xem ⇒ rời luôn lựa chọn (lô chỉ gồm phòng đang hiển thị). Không báo riêng: thông báo mới sẽ đè mất «Hoàn tác».
    // Đang ghi đổi nhanh ⇒ GÁC lựa chọn: ghi lỗi mà phòng trở lại lưới thì tích lại (`RoomPlanPicker.unpark`, RP3-05).
    if (!keep && !this.batch && this.selected.has(id)) {
      const info = this.pickInfo.get(id);
      if (info && this.hkPending.has(id)) this.parked.set(id, info);
      this.selected = new Set([...this.selected].filter((x) => x !== id));
      this.pickInfo.delete(id);
    }
    this.useData(here, false);
    const mine = this.cache[this.view];
    if (mine) this.cache[this.view] = { ...mine, data: here };
    const otherView: RoomPlanView = this.isCalendar ? 'board' : 'calendar';
    const other = this.cache[otherView];
    if (other) this.cache[otherView] = { ...other, data: mapRoomInView(other.data, id, next, true) };
    this.host.notify();
  }

  /**
   * Hàm làm gì: các phòng đã tích theo thứ tự tích, kèm buồng phòng LÚC TÍCH — giá trị mong đợi của lô: người khác đổi sau đó ⇒ máy chủ trả ERR-STATE ở dòng đó, không ghi đè (R-05-03-8).
   * @returns danh sách. Tác dụng phụ: không.
   */
  pickedRooms(): RoomPlanPickedHk[] {
    return [...this.selected].map((id) => this.pickInfo.get(id)).filter((x): x is RoomPlanPickedHk => !!x);
  }

  /** Chính trang vừa ghi được buồng phòng của một phòng đã tích ⇒ giá trị mong đợi theo lần ghi đó. @param id mã phòng; @param value giá trị đã ghi. */
  rememberWrite(id: number, value: number): void {
    const info = this.pickInfo.get(id);
    if (info) this.pickInfo.set(id, { ...info, housekeepingStatus: value });
  }

  /** Bỏ MỌI phòng đã tích, kể cả lựa chọn đang gác chờ kết quả ghi. */
  clearPicks(): void {
    this.selected = new Set();
    this.pickInfo.clear();
    this.parked.clear();
  }

  /** Cập nhật tập mã phòng đang ghi (đối tượng MỚI). */
  syncPending(): void {
    this.hkPendingIds = new Set(this.hkPending.keys());
  }
}
