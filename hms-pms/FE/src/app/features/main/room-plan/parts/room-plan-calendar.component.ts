// parts/room-plan-calendar.component.ts — THÂN «Lịch phòng» = MỘT g-simple-table của lõi (`_contracts/modules/RoomPlan/ui-design.md` mục 2.2 «Thân ⑤»; lượt 2 + 3 bản mẫu — dev góp ý #6 / #7 / #9 / #11):
// MỘT lưới — cột Phòng dính trái + mỗi ngày một cột; dòng Công suất → Chưa gán phòng (MỘT dòng gộp) → [mỗi tầng MỘT dòng phân tầng mảnh + dòng phòng ĐẶC 28–30px + «Xem thêm n phòng»] → Ngoài tập cho thuê.
// Thang NGÀY: mỗi ô một đêm; ô trống chọn bằng bấm / kéo chuột / Shift+bấm (mô hình `room-plan-selection.util.ts`). Thang GIỜ: mỗi dòng phòng MỘT ô trải hết các cột ngày,
// bên trong thanh đặt theo giờ thật (`room-plan-hours.util.ts`); kéo / bấm chọn đoạn giờ tròn của MỘT phòng để tạo đơn (R-05-01-53). CHỈ @Input / @Output — KHÔNG gọi API, không biết dữ liệu là giả.
// Chuyển từ bản mẫu sang màn thật khi dev «chốt UI» (2026-12-06): trang nối dữ liệu thật vào đúng các Input / Output.

import {
  ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, EventEmitter, HostListener, Injector, Input, NgZone, OnChanges, OnDestroy, Output, SimpleChanges, afterNextRender, inject,
} from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import type { SimpleTableCellSpan, SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table/simple-table.state';
import { ROOM_PLAN_DISPLAY_KEYS, ROOM_PLAN_OUT_OF_SET_KEYS } from '../room-plan.model';
import type { RoomPlanBarDTO, RoomPlanBlockSpanDTO, RoomPlanCalendarDTO, RoomPlanRoomDTO } from '../room-plan.model';
import { barLabel, displayDate, displayDateTime, displayTone, shortDate, weekdayOf } from '../room-plan.util';
import type { RoomPlanZoneView } from '../room-plan.util';
import { hasAnyNote, noteTip } from './room-plan-board.util';
import { buildCalendarRows, calendarColumns, dayIndexOf, dayKey } from './room-plan-calendar.util';
import type { CalendarRow, RoomPlanGroupView } from './room-plan-calendar.util';
import { busyHours, hhmm, hourAtRatio, hourExtent, pastDayCount, rulerTicks, stampOfHour } from './room-plan-hours.util';
import type { HourBarView, HourPick, HourSpan, RoomHourView, RulerTick, TimeOverlap } from './room-plan-hours.util';
import { canPickFor, extentBetween } from './room-plan-selection.util';
import { barTipItems } from './room-plan-bar-tip.util';
import { firstFree, moveInGrid } from './room-plan-grid-nav.util';
import type { GridKey } from './room-plan-grid-nav.util';
import { DISPLAY_STATUSES, parseStatuses, shownOfTotal, statusCounts, statusesText } from './room-plan-status-filter.util';
import type { DaySelection, DragPreview, Extent } from './room-plan-selection.util';
import { barTone, displayPalette } from './room-plan-tones';
import { RoomPlanHkButtonComponent } from './room-plan-hk-button.component';
import type { RoomPlanHkPick } from './room-plan-hk.util';

/** Bấm một ô trống của Lịch: phòng + chỉ số ngày + có giữ Shift (chọn đoạn từ ô đã tích gần nhất của phòng). */
export interface RoomPlanCalendarCellClick { room: RoomPlanRoomDTO; day: number; shift: boolean; }

/** Thả chuột sau khi KÉO qua các ô trống của MỘT phòng: các ngày trong đoạn, thêm hay bỏ tích, ngày bị chặn (thanh đơn / khoá) nếu kéo dừng giữa chừng. */
export interface RoomPlanCalendarRangeSelect { room: RoomPlanRoomDTO; days: number[]; mode: 'add' | 'remove'; stoppedAt: number | null; }

/** Thả chuột sau khi chọn ở thang Giờ: đoạn giờ tròn của MỘT phòng (`stoppedAt` = mốc bị đơn / khoá chặn); `checkIn` null = nhấn đúng giờ đã bị giữ. */
export interface RoomPlanCalendarHourSelect { room: RoomPlanRoomDTO; checkIn: string | null; checkOut: string | null; stoppedAt: string | null; }

/** Thang thời gian của Lịch: Ngày (mỗi ô một đêm) · Giờ (thanh theo giờ thật). */
export type RoomPlanCalendarScale = 'day' | 'hour';

/** Một dòng của danh sách lọc trạng thái (popover): mã hiển thị + tông / icon / tên (như icon cột Phòng) + số phòng ĐÃ NẠP + đang chọn. */
interface StatusOption { id: number; tone: string; icon: string; name: string; count: number | null; on: boolean; }

/** Ô góc «Phòng» của tiêu đề đo được: vị trí + cỡ NỬA TRÊN (dòng tiêu đề đầu — chỗ đặt nút lọc trạng thái), px so với host. */
interface CornerBox { top: number; left: number; width: number; height: number; }

/** Lượt kéo chuột đang diễn ra (chỉ giữ trong component — không phải Input). */
interface DragState { room: RoomPlanRoomDTO; origin: number; mode: 'add' | 'remove'; canPick: (day: number) => boolean; extent: Extent; moved: boolean; }

/** Lượt kéo chọn giờ đang diễn ra. */
interface HourDrag { room: RoomPlanRoomDTO; rowKey: string; origin: number; min: number; busy: HourSpan[]; span: HourSpan & { stoppedAt: number | null }; }

/** Mẫu thanh giả của khung xương (% bề rộng dải ngày). */
const SKELETON_BAR_PATTERNS: readonly (readonly { left: string; width: string }[])[] = [
  [{ left: '0%', width: '28%' }, { left: '34%', width: '22%' }],
  [{ left: '12%', width: '46%' }],
  [{ left: '0%', width: '15%' }, { left: '20%', width: '30%' }, { left: '58%', width: '18%' }],
  [{ left: '30%', width: '34%' }],
  [{ left: '6%', width: '20%' }, { left: '40%', width: '40%' }],
  [{ left: '0%', width: '52%' }],
];

@Component({
  selector: 'app-room-plan-calendar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SharedModule, GSkeletonComponent, RoomPlanHkButtonComponent],
  templateUrl: './room-plan-calendar.component.html',
  styleUrl: './room-plan-calendar.component.scss',
})
export class RoomPlanCalendarComponent implements OnChanges, OnDestroy {
  /** Dải ngày đang xem ('yyyy-MM-dd'). */
  @Input() days: string[] = [];
  /** Ngày hệ thống D (cột «hôm nay», ô quá khứ). */
  @Input() systemDate: string | null = null;
  /** Công suất + chưa gán phòng (null = chưa có — dòng giữ chỗ «–»). */
  @Input() calendar: RoomPlanCalendarDTO | null = null;
  /** Khu ▸ tầng của tóm tắt (MỌI tầng hiện liền — lượt 2). */
  @Input() zones: RoomPlanZoneView[] = [];
  /** Trạng thái từng nhóm tầng theo khoá `f{floorId}` (gán đối tượng MỚI khi đổi). */
  @Input() groups: Record<string, RoomPlanGroupView> = {};
  /** Nhóm «ngoài tập cho thuê» (null = không có). */
  @Input() outGroup: RoomPlanGroupView | null = null;
  @Input() outOfSetCount = 0;
  /** Các ngày trống đã tích theo từng phòng (null = chưa chọn). */
  @Input() selection: DaySelection | null = null;
  /** Phòng vừa tìm thấy: tô dòng + cuộn tới. */
  @Input() highlightRoomId: number | null = null;
  /** Tăng mỗi lần nhảy tới phòng ⇒ cuộn lại kể cả khi vẫn phòng đó. */
  @Input() highlightTick = 0;
  /** Phòng đầu của đợt «Xem thêm» vừa nạp: tự đưa vào tầm nhìn nếu nằm ngoài khung (cuộn tối thiểu, không căn giữa như tô sáng). */
  @Input() revealRoomId: number | null = null;
  /** «Đời» dữ liệu: trang mẫu tăng mỗi lần dữ liệu THAY do thao tác (đổi ngày / khoảng / lọc / Làm mới) — dòng dựng lại MỘT lần (không dời dần từng dòng đang có); làm mới NGẦM không tăng ⇒ cập nhật tại chỗ. */
  @Input() epoch = 0;
  /** Lần nạp ĐẦU (chưa có tóm tắt) ⇒ khung xương đúng chỗ. */
  @Input() loading = false;
  /** Có quyền `Housekeeping/Update` (không có ⇒ nút buồng phòng khoá có lý do) — dev góp ý #15. */
  @Input() hkAllowed = true;
  /** Mã phòng đang ghi buồng phòng (icon xoay, nút khoá). Đối tượng MỚI mỗi lần đổi. */
  @Input() hkPendingIds: ReadonlySet<number> = new Set<number>();
  /** Màu thanh đơn: theo đoàn / theo trạng thái (chỉ vẽ lại, không gọi API). */
  @Input() colorMode: 'group' | 'status' = 'group';
  /** Có quyền tạo đơn ⇒ ô trống (thang Ngày) và giờ trống (thang Giờ) bấm / kéo chọn được. */
  @Input() canSelect = false;
  /** Mở được hộp đơn (quyền của module đặt phòng). */
  @Input() canOpenBar = true;
  /** Thang thời gian: `day` (mặc định) · `hour` (thanh theo giờ thật). */
  @Input() scale: RoomPlanCalendarScale = 'day';
  /** Thang Giờ: đoạn giờ đang chọn (null = chưa chọn). */
  @Input() hourPick: HourPick | null = null;
  /** Lọc theo TRẠNG THÁI HIỂN THỊ của phòng (phía màn, trên phòng đã nạp; rỗng = không lọc) — dev góp ý #12. Hai chiều: `statuses` + `statusesChange`. */
  @Input() statuses: number[] = [];
  /** Chip trên hàng công cụ đang thu hẹp lưới ⇒ «hiện / tổng» tính trên phòng đã nạp thay vì bảng số của cả tập. */
  @Input() chipsNarrowed = false;
  /** Số phòng theo trạng thái hiển thị của CẢ tập khớp lọc (cùng hàm đếm với chip — `countRooms` / `displayStatusTotals`, ui-review R-12); null ⇒ đếm trên phòng đã nạp. */
  @Input() statusTotals: Record<number, number> | null = null;

  @Output() readonly cellClick = new EventEmitter<RoomPlanCalendarCellClick>();
  @Output() readonly rangeSelect = new EventEmitter<RoomPlanCalendarRangeSelect>();
  @Output() readonly hourSelect = new EventEmitter<RoomPlanCalendarHourSelect>();
  /** Người dùng đổi ô lọc trạng thái (hoặc bấm «Bỏ lọc» ở dòng rỗng) — màn giữ tập này và truyền lại qua `statuses`. */
  @Output() readonly statusesChange = new EventEmitter<number[]>();
  @Output() readonly openBar = new EventEmitter<RoomPlanBarDTO>();
  @Output() readonly openRoom = new EventEmitter<RoomPlanRoomDTO>();
  @Output() readonly openHousekeeping = new EventEmitter<RoomPlanRoomDTO>();
  /** Chọn một trạng thái buồng phòng trong menu của nút ở ô phòng (trang ghi lạc quan). */
  @Output() readonly hkPick = new EventEmitter<RoomPlanHkPick>();
  /** «Sửa kèm ghi chú…» trong menu của nút buồng phòng. */
  @Output() readonly hkEdit = new EventEmitter<RoomPlanRoomDTO>();
  /** «Xem thêm n phòng» của một tầng (khoá nhóm) — màn nạp trang kế tiếp và NỐI vào. */
  @Output() readonly loadMore = new EventEmitter<string>();
  @Output() readonly retry = new EventEmitter<string>();
  @Output() readonly clearFilters = new EventEmitter<void>();

  /** Cột của bảng (dựng lại khi dải ngày / ngày hệ thống / thang đổi). */
  columns: SimpleTableColumn<CalendarRow>[] = [];
  /** Dòng của bảng (mảng MỚI mỗi lần đầu vào đổi — bảng OnPush). */
  rows: CalendarRow[] = [];
  /** Khoá cột ngày (`d0` … `dN-1`) cho các `gSimpleCell`. */
  dayKeys: string[] = [];
  /** Thang Giờ: phần trăm bề rộng ô là «quá khứ» (các ngày trước ngày hệ thống). */
  pastPct = 0;
  /** Thang Giờ: các mốc 6 · 12 · 18 giờ của thước (vẽ ở dòng phân tầng). */
  ruler: RulerTick[] = [];
  /** Chữ báo cho trình đọc màn hình «Hiện 7 / 30 phòng» (`aria-live="polite"`; rỗng khi không lọc). */
  liveText = '';
  /** Lọc trạng thái (dev góp ý #14): chín dòng của popover (đủ chín trạng thái, 0 phòng vẫn hiện, mờ, bấm được). */
  statusOptions: StatusOption[] = [];
  /** Chữ trên nút lọc: «Trạng thái» khi chưa lọc · «Đang ở, +1» khi đang lọc. */
  statusText = '';
  /** Tên truy cập của nút lọc «Lọc theo trạng thái phòng, đang chọn n». */
  statusAria = '';
  /** Số phòng đang hiện / đã nạp khi lọc («7/30» cạnh nút). */
  shownRooms = 0;
  totalRooms = 0;
  /** Có bảng số của máy chủ (`statusTotals`) — vắng ⇒ popover hiện «—», ẩn «hiện / tổng». */
  hasTotals = false;
  /** Ô góc «Phòng» đo từ DOM (`ResizeObserver` trên `thead`) — null tới lần đo đầu / không có cột ngày. */
  corner: CornerBox | null = null;
  private resizeObserver: ResizeObserver | null = null;

  private readonly translate = inject(TranslateService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly zone = inject(NgZone);
  /** Hàm dịch truyền cho hàm thuần. */
  private readonly t = (key: string, params?: Record<string, unknown>): string => this.translate.instant(key, params);
  /** Lượt kéo đang diễn ra (null = không kéo) + xem trước đưa vào dòng. */
  private drag: DragState | null = null;
  private preview: DragPreview | null = null;
  private hourDrag: HourDrag | null = null;
  /** `pointermove` chỉ nghe TRONG lúc kéo chọn giờ, ngoài vùng Angular. */
  private readonly moveListener = (e: Event): void => this.onHourMove(e as PointerEvent);
  /** Sau một lượt KÉO, sự kiện `click` đến sau pointerup không được tích / bỏ tích thêm một lần nữa. */
  private suppressClick = false;
  /** Lượt kéo vừa bị Esc huỷ, nút chuột chưa nhả. */
  private escaped = false;
  /** Dòng theo khoá — tra nhanh cho các bộ lắng nghe UỶ QUYỀN (MỘT bộ ở host thay ~2000 bộ ở từng ô — R-09). */
  private rowByKey = new Map<string, CalendarRow>();
  /** Ô trống là ĐIỂM DỪNG TAB DUY NHẤT của lưới (`khoá dòng|ngày`) — roving tabindex (R-06): 785 nút → 1 điểm dừng. */
  private activeCell = '';
  /** Ô cuối cùng đã xử lý khi rê (tránh dựng lại liên tục khi chuột đi giữa các phần tử con của cùng một ô). */
  private lastOver = '';
  /** Bộ nghe `pointerover` của host — gắn NGOÀI vùng Angular trong hàm dựng (xem `onGridOver`). */
  private readonly overListener = (e: Event): void => this.onGridOver(e as PointerEvent);

  /**
   * Hàm làm gì: gắn bộ nghe `pointerover` NGOÀI vùng Angular. `pointerover` nổi bọt mỗi lần chuột đi qua MỘT phần tử con của lưới (~13 lần / giây khi rê, ~480 ô trống): để `@HostListener` thì MỖI lần là một vòng
   * change detection CẢ TRANG dù chưa kéo gì (đo 2026-12-06 trên Lịch 19 phòng × 31 ngày: rê 3 giây = 39 vòng · ~520 ms script · ~930 ms tác vụ; kéo 3 giây = 58 vòng · ~985 ms script · ~2170 ms tác vụ, 2 tác vụ dài ≤ 69 ms — review RP-02).
   * Tác dụng phụ: thêm bộ nghe vào phần tử host (gỡ ở `ngOnDestroy`).
   */
  constructor() {
    this.zone.runOutsideAngular(() => this.host.nativeElement.addEventListener('pointerover', this.overListener));
  }

  /** Ô trải (`cellSpan`): đọc `row.spans` đã dựng sẵn ở hàm thuần; cột Phòng (dính) không trải. */
  readonly spanOf: SimpleTableCellSpan<CalendarRow> = (row, col) => {
    const i = dayIndexOf(col.key);
    return i < 0 ? 1 : row.spans[i] || 1;
  };
  /** Nền cả dòng (`rowTone`): dòng phân tầng muted, ngoài tập warn, phòng vừa tìm primary. */
  readonly toneOf: SimpleTableRowTone<CalendarRow> = (row) => row.rowTone;
  /** Khoá theo dõi dòng (ổn định qua các lần dựng lại). */
  readonly trackRow = (_i: number, row: CalendarRow): string => row.key;

  /**
   * Hàm làm gì: đầu vào đổi ⇒ dựng lại cột (khi dải ngày / ngày hệ thống / thang đổi) và MỌI dòng (hàm thuần `buildCalendarRows`); phòng tìm thấy đổi ⇒ cuộn tới dòng sau khi vẽ.
   * @param changes các Input vừa đổi. Tác dụng phụ: gán `columns` / `rows` / `dayKeys`; hẹn cuộn; huỷ lượt kéo khi thang / dải ngày đổi.
   */
  ngOnChanges(changes: SimpleChanges): void {
    if (changes['statuses'] || changes['statusTotals'] || changes['chipsNarrowed'] || changes['groups'] || changes['outGroup'] || !this.statusOptions.length) this.refreshStatusState();
    if (changes['days'] || changes['systemDate'] || changes['scale'] || !this.columns.length) {
      this.dayKeys = this.days.map((_, i) => dayKey(i));
      this.ruler = rulerTicks(this.days.length);
      this.pastPct = this.days.length ? (pastDayCount(this.days, this.systemDate) / this.days.length) * 100 : 0;
      this.columns = calendarColumns(this.days, this.systemDate, {
        room: this.t('room-plan.grid.room'),
        month: (iso) => this.t('room-plan.grid.monthHead', { month: iso.slice(5, 7), year: iso.slice(0, 4) }),
        day: (iso) => this.t('room-plan.grid.dayHead', { weekday: this.t(`room-plan.weekdayShort.${weekdayOf(iso)}`), date: iso.slice(8, 10) }),
        tip: (iso, sys) => this.t(sys ? 'room-plan.grid.systemDayTip' : 'room-plan.grid.dayTip', {
          weekday: this.t(`room-plan.weekdayLong.${weekdayOf(iso)}`), date: displayDate(iso),
        }),
      }, this.scale === 'hour' ? 'var(--rp-w-day-hour)' : 'var(--rp-w-day)');
      if (this.drag) this.endDrag(false);
      this.endHourDrag(false);
      this.observeCorner();
    }
    this.rebuild();
    if ((changes['highlightRoomId'] || changes['highlightTick']) && this.highlightRoomId !== null) this.scrollToRoom(this.highlightRoomId);
    if (changes['revealRoomId'] && this.revealRoomId !== null) this.revealRoom(this.revealRoomId);
  }

  /**
   * Hàm làm gì: vị trí cuộn hiện tại của bảng (trang mẫu nhớ lúc rời Lịch để đặt lại khi quay về).
   * @returns trái / trên hoặc null khi chưa có bảng. Tác dụng phụ: không.
   */
  scrollPos(): { left: number; top: number } | null {
    const sc = this.scroller();
    return sc ? { left: sc.scrollLeft, top: sc.scrollTop } : null;
  }

  /**
   * Hàm làm gì: đặt lại vị trí cuộn của bảng.
   * @param pos trái / trên. Tác dụng phụ: cuộn bảng.
   */
  restoreScroll(pos: { left: number; top: number }): void {
    const sc = this.scroller();
    if (!sc) return;
    sc.scrollLeft = pos.left;
    sc.scrollTop = pos.top;
  }

  /** Vùng cuộn của bảng (thẻ `g-simple-table` hoặc vùng cuộn con của nó). */
  private scroller(): HTMLElement | null {
    const table = this.host.nativeElement.querySelector<HTMLElement>('g-simple-table');
    return table ? (table.querySelector<HTMLElement>('.g-simple-table__scroll') ?? table) : null;
  }

  /**
   * Hàm làm gì: đưa DÒNG của phòng vào tầm nhìn nếu đang nằm ngoài (cuộn tối thiểu).
   * @param roomId mã phòng. Tác dụng phụ: cuộn khung.
   */
  private revealRoom(roomId: number): void {
    afterNextRender(() => {
      const el = this.host.nativeElement.querySelector<HTMLElement>(`[data-rp-room="${roomId}"]`);
      el?.closest('tr')?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
      el?.focus({ preventScroll: true });   // «Xem thêm» xong: focus tới phòng đầu của đợt mới (R-11)
    }, { injector: this.injector });
  }

  /**
   * Hàm làm gì: THANH GIẢ của một dòng khung xương (vị trí / bề rộng theo %, mẫu lặp theo số thứ tự dòng) — dòng khung xương nhìn như dòng phòng thật.
   * @param key khoá dòng (`skel-…-<số>`). @returns các thanh giả. Tác dụng phụ: không.
   */
  skeletonBars(key: string): readonly { left: string; width: string }[] {
    const i = Number(/(\d+)$/.exec(key)?.[1] ?? 0);
    return SKELETON_BAR_PATTERNS[i % SKELETON_BAR_PATTERNS.length];
  }

  /**
   * Hàm làm gì: dựng trạng thái của bộ lọc trạng thái từ phòng ĐÃ NẠP + tập đang chọn: chín dòng của popover (kèm số phòng đã nạp), chữ nút, tên truy cập, «7/30», câu báo aria-live.
   * Tác dụng phụ: gán `statusOptions`, `statusText`, `statusAria`, `shownRooms`, `totalRooms`, `liveText`.
   */
  private refreshStatusState(): void {
    const rooms = [...Object.values(this.groups).flatMap((g) => g.rooms), ...(this.outGroup?.rooms ?? [])];
    // Số của popover = bảng `DisplayTotals` của máy chủ (cả tập). Máy chủ chạy bản cũ (không có bảng) ⇒ KHÔNG tự đếm lại: hiện «—» và ẩn «hiện / tổng».
    this.hasTotals = !!this.statusTotals;
    const counts = this.statusTotals ?? statusCounts(rooms);
    const chosen = new Set(this.statuses);
    this.statusOptions = DISPLAY_STATUSES.map((id): StatusOption => {
      const st = this.status(id);
      return { id, tone: st.tone, icon: st.icon, name: st.name, count: this.hasTotals ? (counts[id] ?? 0) : null, on: chosen.has(id) };
    });
    const names = this.statusOptions.filter((o) => o.on).map((o) => o.name);
    this.statusText = !names.length ? this.t('room-plan.statusFilter.button')
      : names.length === 1 ? names[0] : this.t('room-plan.statusFilter.some', { first: names[0], n: names.length - 1 });
    this.statusAria = this.t('room-plan.statusFilter.aria', { n: names.length });
    const kn = shownOfTotal(rooms, this.statuses, this.statusTotals, this.chipsNarrowed);
    this.totalRooms = kn.total;
    this.shownRooms = kn.shown;
    this.liveText = names.length ? this.t('room-plan.statusFilter.live', { shown: this.shownRooms, total: this.totalRooms }) : '';
  }

  /**
   * Hàm làm gì: tích / bỏ tích MỘT trạng thái trong popover ⇒ áp NGAY (không nút Áp dụng): phát tập mới; Lịch lọc trên phòng đã nạp, không nạp lại.
   * @param id mã trạng thái hiển thị; @param on đã tích. Tác dụng phụ: phát `statusesChange`.
   */
  toggleStatus(id: number, on: boolean): void {
    const next = parseStatuses(on ? [...this.statuses, id] : this.statuses.filter((s) => s !== id));
    if (statusesText(next) !== statusesText(this.statuses)) this.statusesChange.emit(next);
  }

  /**
   * Hàm làm gì: ↑ / ↓ trong danh sách trạng thái ⇒ chuyển focus giữa các ô tích (vòng); Tab / Space của Material giữ nguyên.
   * @param e phím nhấn trong khung. Tác dụng phụ: đổi focus DOM.
   */
  onStatusKey(e: KeyboardEvent): void {
    if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') return;
    const boxes = Array.from((e.currentTarget as HTMLElement).querySelectorAll<HTMLInputElement>('input[type="checkbox"]'));
    const at = boxes.indexOf(document.activeElement as HTMLInputElement);
    if (at < 0 || !boxes.length) return;
    e.preventDefault();
    boxes[(at + (e.key === 'ArrowDown' ? 1 : -1) + boxes.length) % boxes.length].focus();
  }

  /**
   * Hàm làm gì: ĐO ô góc «Phòng» của tiêu đề bảng lõi (lõi chỉ nhận nhãn chữ ở ô tiêu đề, không nhúng mẫu được) để đặt LỚP PHỦ nút lọc ở NỬA TRÊN trống của ô: vị trí + bề rộng ô góc,
   * chiều cao = dòng tiêu đề đầu (dòng tháng). Đo bằng `ResizeObserver` trên `thead` + host (không viết cứng px): đổi thang Ngày / Giờ, tải xong phông chữ, đổi cỡ khung đều đo lại.
   * Ô góc dính cả hai chiều nên lớp phủ (cố định ở góc host) luôn khớp, không trôi khi cuộn bảng.
   * Tác dụng phụ: (re)đăng ký ResizeObserver; gán `corner` + vẽ lại.
   */
  private observeCorner(): void {
    afterNextRender(() => {
      const el = this.host.nativeElement;
      const thead = el.querySelector('thead');
      this.resizeObserver?.disconnect();
      if (!thead || typeof ResizeObserver === 'undefined') return;
      this.resizeObserver = new ResizeObserver(() => this.measureCorner());
      this.resizeObserver.observe(thead);
      this.resizeObserver.observe(el);
      this.measureCorner();
    }, { injector: this.injector });
  }

  /**
   * Hàm làm gì: đo lại ô góc (xem {@link observeCorner}); chỉ vẽ lại khi số đo đổi.
   * Tác dụng phụ: gán `corner` + `markForCheck`.
   */
  private measureCorner(): void {
    const el = this.host.nativeElement;
    const th = el.querySelector('thead tr:first-child th') as HTMLElement | null;
    const row = el.querySelector('thead tr:first-child') as HTMLElement | null;
    const second = el.querySelector('thead tr:nth-child(2)');
    if (!th || !row || !second) { if (this.corner) { this.corner = null; this.cdr.markForCheck(); } return; }   // không có dòng tháng ⇒ ô «Phòng» không có nửa trên trống
    const host = el.getBoundingClientRect();
    const c = th.getBoundingClientRect();
    const box: CornerBox = { top: Math.round(c.top - host.top), left: Math.round(c.left - host.left), width: Math.round(c.width), height: Math.round(row.getBoundingClientRect().height) };
    const old = this.corner;
    if (!old || old.top !== box.top || old.left !== box.left || old.width !== box.width || old.height !== box.height) { this.corner = box; this.cdr.markForCheck(); }
  }

  /**
   * Hàm làm gì: dọn khi huỷ — ngắt ResizeObserver và bộ nghe `pointerover`.
   * Tác dụng phụ: ngắt quan sát.
   */
  ngOnDestroy(): void {
    this.resizeObserver?.disconnect();
    this.host.nativeElement.removeEventListener('pointerover', this.overListener);
    if (this.hourDrag) this.host.nativeElement.ownerDocument.removeEventListener('pointermove', this.moveListener);
  }

  /**
   * Hàm làm gì: nút «Bỏ lọc» của dòng rỗng do bộ lọc trạng thái ⇒ xoá tập trạng thái.
   * Tác dụng phụ: phát sự kiện.
   */
  clearStatuses(): void {
    this.statusesChange.emit([]);
  }

  /**
   * Hàm làm gì: dựng lại MỌI dòng từ đầu vào hiện tại + xem trước lúc kéo.
   * Tác dụng phụ: gán `rows` (mảng MỚI).
   */
  private rebuild(): void {
    // Khoá dòng mang «đời» dữ liệu: Angular tính khoá của dòng CŨ bằng chính hàm theo dõi hiện tại, nên «đời» phải nằm TRONG khoá dòng (không phải trong hàm) thì dòng mới được dựng lại một lần.
    const built = buildCalendarRows({
      days: this.days, systemDate: this.systemDate, calendar: this.calendar, zones: this.zones, groups: this.groups,
      outGroup: this.outGroup, outOfSetCount: this.outOfSetCount, selection: this.selection, preview: this.preview, scale: this.scale, statuses: this.statuses,
      highlightRoomId: this.highlightRoomId, loading: this.loading, hourPick: this.shownHourPick(),
    });
    this.rows = built.map((r) => ({ ...r, key: `${this.epoch}:${r.key}` }));
    this.rowByKey = new Map(this.rows.map((r) => [r.key, r]));
    if (!this.cellAt(this.activeCell)) { const f = firstFree(this.freeGrid().grid); this.activeCell = f ? `${this.freeGrid().rows[f.row].key}|${f.day}` : ''; }
  }

  /**
   * Hàm làm gì: MA TRẬN ô trống bấm được của các dòng phòng (thang Ngày) — nguồn của điều hướng bàn phím.
   * @returns `{ rows, grid }`: dòng phòng theo thứ tự hiện + ma trận [dòng][ngày]. Tác dụng phụ: không.
   */
  private freeGrid(): { rows: CalendarRow[]; grid: boolean[][] } {
    const rows = this.canSelect && this.scale === 'day' ? this.rows.filter((r) => r.kind === 'room' && !r.hour && !!r.room) : [];
    return { rows, grid: rows.map((r) => r.cells.map((c) => c.kind === 'free' && !!c.bookable)) };
  }

  /**
   * Hàm làm gì: ô `khoá|ngày` còn là ô trống bấm được không.
   * @param key khoá ô. @returns dòng + ngày hoặc null. Tác dụng phụ: không.
   */
  private cellAt(key: string): { row: CalendarRow; i: number } | null {
    const cut = key.lastIndexOf('|');
    if (cut < 0) return null;
    const row = this.rowByKey.get(key.slice(0, cut));
    const i = Number(key.slice(cut + 1));
    const c = row?.cells[i];
    return row && row.kind === 'room' && !row.hour && this.canSelect && c?.kind === 'free' && c.bookable ? { row, i } : null;
  }

  /**
   * Hàm làm gì: tabindex của ô trống — 0 cho ĐÚNG MỘT ô (ô đang là điểm dừng), -1 cho mọi ô còn lại (mũi tên đi giữa các ô).
   * @param row dòng; @param i ngày. @returns 0 | -1. Tác dụng phụ: không.
   */
  cellTab(row: CalendarRow, i: number): 0 | -1 {
    return this.activeCell === `${row.key}|${i}` ? 0 : -1;
  }

  /**
   * Hàm làm gì: ô trống chứa phần tử đích của sự kiện (qua thuộc tính `data-rp-r` / `data-rp-i`) — cho các bộ lắng nghe uỷ quyền.
   * @param target đích sự kiện. @returns ô hoặc null. Tác dụng phụ: không.
   */
  private freeOf(target: EventTarget | null): { row: CalendarRow; i: number; key: string } | null {
    const el = (target as HTMLElement | null)?.closest?.<HTMLElement>('.rp-cal__free');
    const key = el ? `${el.dataset['rpR'] ?? ''}|${el.dataset['rpI'] ?? ''}` : '';
    const c = key ? this.cellAt(key) : null;
    return c ? { ...c, key } : null;
  }

  /** Đoạn giờ đang vẽ: đang kéo ⇒ đoạn xem trước; không ⇒ đoạn trang đang giữ. */
  private shownHourPick(): HourPick | null {
    const d = this.hourDrag;
    return d ? { roomId: d.room.id, checkIn: stampOfHour(this.days[0], d.span.from), checkOut: stampOfHour(this.days[0], d.span.to) } : this.hourPick;
  }

  /** Dòng phòng chọn giờ được: có quyền tạo đơn và phòng thuộc tập cho thuê. */
  hourPickable(room: RoomPlanRoomDTO | null | undefined): boolean {
    return this.canSelect && !!room && (room.outOfSetReason === null || room.outOfSetReason === undefined);
  }

  /** Giờ tròn dưới con trỏ trên lớp giờ của một dòng. */
  private hourUnder(layer: HTMLElement, clientX: number): number {
    const box = layer.getBoundingClientRect();
    return hourAtRatio((clientX - box.left) / box.width, this.days.length);
  }

  /**
   * Hàm làm gì: nhấn trên dòng phòng ở thang Giờ (không phải trên thanh đơn) ⇒ bắt đầu chọn từ giờ dưới con trỏ; nhấn đúng giờ đã bị giữ ⇒ chỉ báo.
   * Cảm ứng không kéo (vuốt là cuộn): chạm = 1 giờ, vuốt thì `pointercancel` bỏ.
   * @param e sự kiện pointer. Tác dụng phụ: ghi trạng thái kéo; nghe `pointermove`; dựng lại dòng.
   */
  private onHourDown(e: PointerEvent): void {
    const target = e.target as HTMLElement | null;
    if (e.button !== 0 || !this.days.length || target?.closest?.('.rp-hbar, .rp-hour__ov')) return;
    const layer = target?.closest?.<HTMLElement>('.rp-hour');
    const row = layer ? this.rowByKey.get(layer.dataset['rpHour'] ?? '') : undefined;
    const room = row?.room;
    if (!layer || !row || !room || !this.hourPickable(room)) return;
    this.endHourDrag(false);
    const min = pastDayCount(this.days, this.systemDate) * 24;
    const origin = this.hourUnder(layer, e.clientX);
    if (origin < min) return;
    const busy = busyHours(room, this.days[0], this.days.length);
    const span = hourExtent(origin, origin, busy, min, this.days.length * 24);
    if (!span) { this.hourSelect.emit({ room, checkIn: null, checkOut: null, stoppedAt: null }); return; }
    this.hourDrag = { room, rowKey: row.key, origin, min, busy, span };
    this.host.nativeElement.classList.add('is-dragging');
    if (e.pointerType !== 'touch') {
      e.preventDefault();
      this.zone.runOutsideAngular(() => this.host.nativeElement.ownerDocument.addEventListener('pointermove', this.moveListener));
    }
    this.rebuild();
  }

  /** Chuột đi khi đang chọn giờ: đoạn đổi (sang giờ tròn khác) mới dựng lại và vẽ. */
  private onHourMove(e: PointerEvent): void {
    const d = this.hourDrag;
    if (!d) return;
    if (e.buttons === 0) { this.endHourDrag(false); this.cdr.markForCheck(); return; }
    const layer = this.host.nativeElement.querySelector<HTMLElement>(`[data-rp-hour="${d.rowKey}"]`);
    if (!layer) return;
    const span = hourExtent(d.origin, this.hourUnder(layer, e.clientX), d.busy, d.min, this.days.length * 24);
    if (!span || (span.from === d.span.from && span.to === d.span.to && span.stoppedAt === d.span.stoppedAt)) return;
    d.span = span;
    this.rebuild();
    this.cdr.markForCheck();
  }

  /** Kết thúc lượt chọn giờ; `commit` ⇒ phát `hourSelect`. */
  private endHourDrag(commit: boolean): void {
    const d = this.hourDrag;
    if (!d) return;
    this.hourDrag = null;
    this.host.nativeElement.ownerDocument.removeEventListener('pointermove', this.moveListener);
    this.host.nativeElement.classList.remove('is-dragging');
    if (commit) {
      const at = (hour: number): string => stampOfHour(this.days[0], hour);
      this.hourSelect.emit({ room: d.room, checkIn: at(d.span.from), checkOut: at(d.span.to), stoppedAt: d.span.stoppedAt === null ? null : at(d.span.stoppedAt) });
    }
    this.rebuild();
  }

  /** NHẤN chuột trên lưới (uỷ quyền từ host): thang Giờ ⇒ chọn giờ; thang Ngày ⇒ bắt đầu lượt kéo từ ô trống. */
  @HostListener('pointerdown', ['$event'])
  onGridDown(e: PointerEvent): void {
    if (this.scale === 'hour') { this.onHourDown(e); return; }
    const c = this.freeOf(e.target);
    if (!c) return;
    this.lastOver = c.key;
    this.onFreeDown(c.row, c.i, e);
  }

  /**
   * Chuột đi vào ô trống khi đang kéo (uỷ quyền; `pointerover` nổi bọt, `pointerenter` thì không). CHẠY NGOÀI vùng Angular (xem hàm dựng): chưa kéo ⇒ không làm gì, không vòng change detection nào;
   * đang kéo mà đoạn xem trước ĐỔI ⇒ `markForCheck` (bộ hẹn của Angular gộp các lần đổi trong cùng một khung hình thành MỘT vòng); đoạn không đổi ⇒ không dựng, không vẽ.
   * (Thử `detectChanges` riêng lưới ⇒ vẫn kèm một vòng của bộ hẹn ⇒ 98 vòng / 3 giây kéo, tệ hơn: bỏ.)
   */
  onGridOver(e: PointerEvent): void {
    if (!this.drag) return;
    const c = this.freeOf(e.target);
    if (!c || c.key === this.lastOver) return;
    this.lastOver = c.key;
    if (this.onFreeEnter(c.row, c.i, e)) this.cdr.markForCheck();
  }

  /** Bấm / Enter / Space trên ô trống (uỷ quyền). */
  @HostListener('click', ['$event'])
  onGridClick(e: MouseEvent): void {
    const c = this.freeOf(e.target);
    if (c) this.onFree(c.row, c.i, e);
  }

  /** Focus vào một ô trống (Tab / bấm / mũi tên) ⇒ ô đó thành điểm dừng Tab duy nhất. */
  @HostListener('focusin', ['$event'])
  onGridFocus(e: FocusEvent): void {
    const c = this.freeOf(e.target);
    if (c) this.setActive(e.target as HTMLElement);
  }

  /**
   * Hàm làm gì: đặt ô trống chứa `el` làm ĐIỂM DỪNG TAB duy nhất bằng cách sửa thẳng thuộc tính DOM (không chạy lại kiểm tra thay đổi của cả lưới — 6000+ ô ở ca `huge`);
   * ràng buộc `cellTab` của Angular đồng bộ ở lần kiểm tra tự nhiên kế tiếp (cùng giá trị nên không đổi gì).
   * @param el phần tử trong ô trống. Tác dụng phụ: đổi `tabindex` của hai nút + `activeCell`.
   */
  private setActive(el: HTMLElement): void {
    const btn = el.closest<HTMLElement>('.rp-cal__free');
    if (!btn) return;
    const key = `${btn.dataset['rpR'] ?? ''}|${btn.dataset['rpI'] ?? ''}`;
    if (key === this.activeCell) return;
    this.host.nativeElement.querySelector<HTMLElement>('.rp-cal__free[tabindex="0"]')?.setAttribute('tabindex', '-1');
    btn.setAttribute('tabindex', '0');
    this.activeCell = key;
  }

  /**
   * Hàm làm gì: mũi tên / Home / End / PageUp / PageDown trên ô trống ⇒ chuyển focus tới ô trống đích (hàm thuần `moveInGrid`); phím khác (Enter / Space / Tab) giữ nguyên.
   * @param e phím nhấn. Tác dụng phụ: đổi focus DOM + ô điểm dừng Tab.
   */
  @HostListener('keydown', ['$event'])
  onGridKey(e: KeyboardEvent): void {
    const c = this.freeOf(e.target);
    if (!c || e.altKey || e.shiftKey) return;
    if (!['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End', 'PageUp', 'PageDown'].includes(e.key)) return;
    const { rows, grid } = this.freeGrid();
    const row = rows.findIndex((r) => r.key === c.row.key);
    if (row < 0) return;
    e.preventDefault();
    const to = moveInGrid(grid, { row, day: c.i }, e.key as GridKey, e.ctrlKey || e.metaKey);
    const key = `${rows[to.row].key}|${to.day}`;
    if (key === c.key) return;
    const el = this.host.nativeElement.querySelector<HTMLElement>(`[data-rp-r="${CSS.escape(rows[to.row].key)}"][data-rp-i="${to.day}"]`);
    if (!el) return;
    this.setActive(el);
    el.focus();
  }

  /**
   * Hàm làm gì: sau lần vẽ kế tiếp, cuộn khung bảng tới nút số phòng vừa tìm thấy (giữa khung theo chiều dọc).
   * @param roomId Id phòng. Tác dụng phụ: cuộn khung cuộn của bảng (DOM).
   */
  private scrollToRoom(roomId: number): void {
    afterNextRender(() => {
      this.host.nativeElement.querySelector(`[data-rp-room="${roomId}"]`)?.scrollIntoView({ block: 'center', inline: 'nearest' });
    }, { injector: this.injector });
  }

  /**
   * Hàm làm gì: lớp tông + icon + tên trạng thái hiển thị của phòng (chín trạng thái, chín sắc — luôn kèm icon + chữ ở tooltip / aria, không chỉ màu).
   * @param display trạng thái hiển thị (ERoomPlanDisplayStatus).
   * @returns `{ tone, icon, name }`. Tác dụng phụ: không.
   */
  status(display: number): { tone: string; icon: string; name: string } {
    return {
      tone: `rp-tone--${displayPalette(display)}`, icon: displayTone(display).icon,
      name: this.t(`room-plan.display.${ROOM_PLAN_DISPLAY_KEYS[display] ?? 'unknown'}`),
    };
  }

  /**
   * Hàm làm gì: lớp của nút thanh đơn = `.rp-bar` + tông theo chế độ màu (Theo đoàn ⇒ sắc của mã màu đoàn; Theo trạng thái / khách lẻ ⇒ Đang ở xanh lá · Đã đặt xanh dương · Đã trả xám).
   * @param bar thanh đơn.
   * @returns chuỗi lớp. Tác dụng phụ: không.
   */
  barClass(bar: RoomPlanBarDTO): string {
    return `rp-bar rp-tone--${barTone(bar, this.colorMode)}`;
  }

  /**
   * Hàm làm gì: chữ trên thanh đơn theo chế độ màu (Theo đoàn: tên đặt phòng → tên người đặt → tên đối tác → mã đặt phòng; Theo trạng thái: mã đặt phòng — R-05-01-28, 30; dev 2026-12-24 D6a).
   * @param bar thanh đơn.
   * @returns chữ. Tác dụng phụ: không.
   */
  barText(bar: RoomPlanBarDTO): string {
    return barLabel(bar, this.colorMode);
  }

  /**
   * Hàm làm gì: tooltip tám mục của thanh đơn (R-05-01-30; bỏ mục trống) + «Theo giờ» / «Cần xếp lại» khi có — mỗi mục một dòng.
   * @param bar thanh đơn; @param roomCode mã phòng của dòng chứa thanh.
   * @returns chữ nhiều dòng. Tác dụng phụ: không.
   */
  barTip(bar: RoomPlanBarDTO, roomCode?: string | null): string {
    // Bộ tooltip RIÊNG của bản mẫu (`room-plan-bar-tip.util.ts`): đúng tám mục spec R-05-01-30, mục trống «---» (ui-review R-13).
    const lines = barTipItems(bar, roomCode, displayDateTime).map((x) => `${this.t(`room-plan.barTip.${x.key}`)}: ${x.value}`);
    if (bar.rentalType === 1) lines.push(this.t('room-plan.rental.hour'));
    if (bar.needsReassign) lines.push(this.t('room-plan.needsReassign'));
    return lines.join('\n');
  }

  /**
   * Hàm làm gì: tên truy cập của nút thanh đơn = «Mở đơn {mã}» + chữ đang hiện (người dùng nghe được đúng chữ thấy).
   * @param bar thanh đơn.
   * @returns chữ. Tác dụng phụ: không.
   */
  barAria(bar: RoomPlanBarDTO): string {
    return `${this.t('room-plan.grid.openBar', { ref: bar.bookingReference })} · ${this.barText(bar)}`;
  }

  /**
   * Hàm làm gì: lớp của thanh đơn thang Giờ = `.rp-hbar` + tông theo chế độ màu (cờ đè giờ / cắt mép đặt ở template).
   * @param b thanh đã tính vị trí.
   * @returns chuỗi lớp. Tác dụng phụ: không.
   */
  hourBarClass(b: HourBarView): string {
    return `rp-hbar rp-tone--${barTone(b.bar, this.colorMode)}`;
  }

  /**
   * Hàm làm gì: chữ trên thanh Giờ — tên (như thang Ngày) + «HH:mm → HH:mm» khi thanh đủ rộng.
   * @param b thanh đã tính vị trí.
   * @returns chữ. Tác dụng phụ: không.
   */
  hourBarText(b: HourBarView): string {
    return b.wide ? `${this.barText(b.bar)} · ${b.timeText}` : this.barText(b.bar);
  }

  /**
   * Hàm làm gì: tooltip thanh Giờ = tooltip tám mục như thang Ngày (đã có giờ nhận / trả đầy đủ) + «Bắt đầu trước / Kết thúc sau khoảng xem» khi bị cắt mép + câu đè giờ của các cặp liên quan.
   * @param b thanh; @param hv mọi thứ của dòng phòng.
   * @returns chữ nhiều dòng. Tác dụng phụ: không.
   */
  hourBarTip(b: HourBarView, hv: RoomHourView, roomCode?: string | null): string {
    const lines = [this.barTip(b.bar, roomCode)];
    if (b.startsBefore) lines.push(this.t('room-plan.hour.startsBefore'));
    if (b.endsAfter) lines.push(this.t('room-plan.hour.endsAfter'));
    for (const o of hv.overlaps) {
      if (o.overlap.first === b.bar || o.overlap.second === b.bar) lines.push(this.overlapTip(o.overlap));
    }
    return lines.join('\n');
  }

  /**
   * Hàm làm gì: tên truy cập thanh Giờ = tên truy cập thanh Ngày + khoảng giờ (+ «đè giờ» khi có).
   * @param b thanh; @param hv mọi thứ của dòng phòng.
   * @returns chữ. Tác dụng phụ: không.
   */
  hourBarAria(b: HourBarView, hv: RoomHourView): string {
    const ov = hv.overlaps.find((o) => o.overlap.first === b.bar || o.overlap.second === b.bar);
    return `${this.barAria(b.bar)} · ${b.timeText}${ov ? ` · ${this.overlapTip(ov.overlap)}` : ''}`;
  }

  /**
   * Hàm làm gì: câu đè giờ «Đè giờ 1 giờ 00: BK-… trả 15:00 · BK-… nhận 14:00».
   * @param o cặp đè giờ.
   * @returns chữ. Tác dụng phụ: không.
   */
  overlapTip(o: TimeOverlap): string {
    const duration = this.t('room-plan.hour.duration', { h: Math.floor(o.minutes / 60), m: String(o.minutes % 60).padStart(2, '0') });
    return this.t('room-plan.hour.overlapTip', {
      duration, first: o.first.bookingReference, out: hhmm(o.first.checkOutTime), second: o.second.bookingReference, start: hhmm(o.second.checkInTime),
    });
  }

  /**
   * Hàm làm gì: chú thích cờ «đè giờ» ở cột Phòng — «Có n cặp đơn đè giờ trong khoảng xem».
   * @param row dòng phòng.
   * @returns chữ. Tác dụng phụ: không.
   */
  overlapRoomTip(row: CalendarRow): string {
    return this.t('room-plan.hour.overlapRoom', { n: row.overlapCount });
  }

  /**
   * Hàm làm gì: nhãn ngắn của khoá phòng (loại khoá) và chú thích (lý do + khoảng hiệu lực + «Quá hạn dự kiến»).
   * @param blk khoá phòng.
   * @returns `{ label, tip }`. Tác dụng phụ: không.
   */
  block(blk: RoomPlanBlockSpanDTO): { label: string; tip: string } {
    const label = this.t(blk.type === 1 ? 'room-plan.blockType.outOfService' : 'room-plan.blockType.outOfOrder');
    const until = blk.plannedEndDate ? shortDate(blk.plannedEndDate.slice(0, 10)) : '…';
    const tip = [`${label} · ${blk.reason}`, `${shortDate(blk.startDate.slice(0, 10))} → ${until}`, blk.isOverdue ? this.t('room-plan.blockOverdue') : '']
      .filter((x) => !!x).join('\n');
    return { label, tip };
  }

  /**
   * Hàm làm gì: phòng có ghi chú không (icon ghi chú ở cột Phòng).
   * @param room phòng.
   * @returns true khi có. Tác dụng phụ: không.
   */
  hasNote(room: RoomPlanRoomDTO): boolean {
    return hasAnyNote(room);
  }

  /**
   * Hàm làm gì: chú thích của icon ghi chú (ghi chú nâng cao + cờ ghi chú buồng phòng, mỗi phần một dòng).
   * @param room phòng.
   * @returns chữ nhiều dòng. Tác dụng phụ: không.
   */
  noteText(room: RoomPlanRoomDTO): string {
    return noteTip(room, this.t);
  }

  /**
   * Hàm làm gì: chữ của dòng phân tầng — «Tầng 1 · 6 phòng» (nhãn đã có tiền tố khu khi có từ hai khu); nhóm ngoài tập ⇒ «Ngoài tập cho thuê · n phòng».
   * @param row dòng `floor`.
   * @returns chữ. Tác dụng phụ: không.
   */
  floorText(row: CalendarRow): string {
    const name = row.outOfSet ? this.t('room-plan.grid.outOfSetLabel') : row.label;
    return row.shown === null ? this.t('room-plan.grid.floorRow', { name, n: row.count }) : this.t('room-plan.grid.floorRowFiltered', { name, shown: row.shown, n: row.loaded });
  }

  /**
   * Hàm làm gì: chú thích ô Công suất «11/30 phòng» ('' khi ô «–»).
   * @param row dòng `occupancy`; @param i chỉ số ngày.
   * @returns chữ. Tác dụng phụ: không.
   */
  occupancyTip(row: CalendarRow, i: number): string {
    const tip = row.texts[i]?.tip ?? '';
    return tip ? this.t('room-plan.grid.occupancyTip', { value: tip }) : '';
  }

  /**
   * Hàm làm gì: chú thích ô «Chưa gán phòng» — tiêu đề + từng loại phòng có số, mỗi loại một dòng ('' khi ô trống).
   * @param row dòng `unassigned`; @param i chỉ số ngày.
   * @returns chữ nhiều dòng. Tác dụng phụ: không.
   */
  unassignedTip(row: CalendarRow, i: number): string {
    const t = row.texts[i];
    return t?.main ? `${this.t('room-plan.unassigned')} · ${displayDate(this.days[i])}\n${t.tip}` : '';
  }

  /**
   * Hàm làm gì: chữ «Phòng 1–50 / 63» của dòng «Xem thêm» (số phòng đã hiện / tổng tầng).
   * @param row dòng `more`.
   * @returns chữ. Tác dụng phụ: không.
   */
  moreText(row: CalendarRow): string {
    const g = this.groupOf(row.groupKey);
    const shown = g?.rooms.length ?? 0;
    return this.t('room-plan.grid.pageRow', { from: 1, to: shown, total: shown + row.more });
  }

  /**
   * Hàm làm gì: nhóm đang nạp trang kế tiếp ⇒ nút «Xem thêm» khoá (tránh bấm hai lần).
   * @param key khoá nhóm.
   * @returns true khi đang nạp. Tác dụng phụ: không.
   */
  isBusy(key: string): boolean {
    return !!this.groupOf(key)?.loading;
  }

  /**
   * Hàm làm gì: tên truy cập của ô trống «Phòng 101, 03/12/2026, trống — bấm để chọn» (đã tích: «…, đã chọn — bấm để bỏ chọn»).
   * @param row dòng phòng; @param i chỉ số ngày.
   * @returns chữ. Tác dụng phụ: không.
   */
  freeAria(row: CalendarRow, i: number): string {
    return this.t(row.marks[i] === 'on' ? 'room-plan.grid.pickedCell' : 'room-plan.grid.freeCell', { room: row.room?.code ?? '', date: displayDate(this.days[i]) });
  }

  /**
   * Hàm làm gì: NHẤN chuột trên ô trống ⇒ bắt đầu một lượt kéo (chuột / bút; cảm ứng = chạm, không kéo; Shift+bấm do `click` lo). Không setPointerCapture.
   * Nhấn trên ô ĐÃ tích ⇒ lượt kéo là BỎ tích.
   * @param row dòng phòng; @param i chỉ số ngày; @param e sự kiện pointer. Tác dụng phụ: ghi trạng thái kéo.
   */
  onFreeDown(row: CalendarRow, i: number, e: PointerEvent): void {
    if (!row.room || e.button !== 0 || e.pointerType === 'touch' || e.shiftKey) return;
    this.lastOver = '';
    this.escaped = false;
    this.drag = {
      room: row.room, origin: i, mode: row.marks[i] === 'on' ? 'remove' : 'add', canPick: canPickFor(row.room, this.days, this.systemDate),
      extent: { days: [i], stoppedAt: null }, moved: false,
    };
    this.host.nativeElement.classList.add('is-dragging');
  }

  /**
   * Hàm làm gì: chuột đi vào một ô trống khi đang kéo ⇒ cập nhật đoạn xem trước của CÙNG phòng (dừng ở ô trống cuối cùng trước thanh đơn / khoá).
   * @param row dòng phòng của ô; @param i chỉ số ngày; @param e sự kiện pointer.
   * @returns true khi dòng ĐÃ dựng lại (xem trước đổi hoặc lượt kéo bị huỷ vì nút chuột đã nhả) ⇒ nơi gọi vẽ lại; false khi đoạn xem trước không đổi (ô nằm sau thanh đơn / khoá, hoặc cùng đoạn) ⇒ không dựng, không vẽ.
   * Tác dụng phụ: dựng lại dòng với xem trước.
   */
  onFreeEnter(row: CalendarRow, i: number, e: PointerEvent): boolean {
    const d = this.drag;
    if (!d || !row.room || row.room.id !== d.room.id) return false;
    if (e.buttons === 0) { this.endDrag(false); return true; }
    if (i !== d.origin) d.moved = true;
    const extent = extentBetween(d.origin, i, d.canPick);
    const was = this.preview;
    d.extent = extent;
    if (was && was.roomId === d.room.id && was.mode === d.mode && was.days.length === extent.days.length && was.days.every((day, k) => day === extent.days[k])) return false;
    this.preview = { roomId: d.room.id, days: extent.days, mode: d.mode };
    this.rebuild();
    return true;
  }

  /**
   * Hàm làm gì: thả chuột (ở đâu cũng được) ⇒ kết thúc lượt kéo: có kéo thật ⇒ phát `rangeSelect` rồi chặn `click` theo sau.
   * Tác dụng phụ: phát sự kiện; dọn xem trước.
   */
  @HostListener('document:pointerup')
  onPointerUp(): void {
    this.endHourDrag(true);
    if (this.drag) this.endDrag(true);
    else if (this.escaped) this.swallowClick();
    this.escaped = false;
  }

  /**
   * Hàm làm gì: Esc giữa lúc kéo ⇒ bỏ lượt kéo, không chọn gì; cú `click` sinh ra khi nhả chuột sau đó cũng bị bỏ.
   * @returns true khi vừa huỷ một lượt kéo (trang không xử lý Esc tiếp). Tác dụng phụ: dọn xem trước.
   */
  cancelDrag(): boolean {
    if (this.hourDrag) { this.endHourDrag(false); this.cdr.markForCheck(); return true; }
    if (!this.drag) return false;
    this.endDrag(false);
    this.escaped = true;
    this.cdr.markForCheck();
    return true;
  }

  /** Bỏ qua cú `click` đi ngay sau `pointerup` của một lượt kéo. */
  private swallowClick(): void {
    this.suppressClick = true;
    setTimeout(() => { this.suppressClick = false; }, 0);
  }

  /**
   * Hàm làm gì: hệ thống huỷ thao tác chuột / bút (mất tiêu điểm cửa sổ…) ⇒ bỏ lượt kéo, không chọn gì.
   * Tác dụng phụ: dọn xem trước.
   */
  @HostListener('document:pointercancel')
  onPointerCancel(): void {
    this.endHourDrag(false);
    if (this.drag) this.endDrag(false);
    this.escaped = false;
  }

  /**
   * Hàm làm gì: bấm ô trống (chuột không kéo, bàn phím Enter / Space, chạm) ⇒ phát `cellClick` — trừ cú click theo sau một lượt kéo.
   * @param row dòng phòng; @param i chỉ số ngày; @param e sự kiện chuột (Shift = chọn đoạn). Tác dụng phụ: phát sự kiện.
   */
  onFree(row: CalendarRow, i: number, e: MouseEvent): void {
    if (this.suppressClick) { this.suppressClick = false; return; }
    if (row.room) this.cellClick.emit({ room: row.room, day: i, shift: e.shiftKey });
  }

  /**
   * Hàm làm gì: kết thúc lượt kéo; `commit` và đã kéo thật ⇒ phát `rangeSelect` + chặn click kế.
   * @param commit true khi thả chuột bình thường; false khi huỷ. Tác dụng phụ: dọn trạng thái kéo + xem trước, dựng lại dòng.
   */
  private endDrag(commit: boolean): void {
    const d = this.drag;
    this.drag = null;
    this.host.nativeElement.classList.remove('is-dragging');
    if (d && commit && d.moved) {
      this.swallowClick();
      this.rangeSelect.emit({ room: d.room, days: [...d.extent.days], mode: d.mode, stoppedAt: d.extent.stoppedAt });
    }
    if (this.preview) {
      this.preview = null;
      this.rebuild();
    }
  }

  /**
   * Hàm làm gì: khoá i18n lý do phòng nằm ngoài tập cho thuê.
   * @param reason ERoomPlanOutOfSetReason.
   * @returns khoá. Tác dụng phụ: không.
   */
  outKey(reason: number): string {
    return `room-plan.outOfSet.${ROOM_PLAN_OUT_OF_SET_KEYS[reason] ?? 'inactive'}`;
  }

  /**
   * Hàm làm gì: chú thích cờ «còn khách, trả dd/MM».
   * @param iso ngày trả.
   * @returns chữ. Tác dụng phụ: không.
   */
  stillText(iso: string): string {
    return this.t('room-plan.stillOccupied', { date: shortDate(iso.slice(0, 10)) });
  }

  /**
   * Hàm làm gì: nhóm theo khoá (tầng hoặc ngoài tập cho thuê).
   * @param key khoá nhóm.
   * @returns nhóm hoặc undefined. Tác dụng phụ: không.
   */
  private groupOf(key: string): RoomPlanGroupView | undefined {
    return this.outGroup && this.outGroup.key === key ? this.outGroup : this.groups[key];
  }
}
