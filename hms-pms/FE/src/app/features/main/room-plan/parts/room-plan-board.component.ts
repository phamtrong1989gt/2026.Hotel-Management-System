// parts/room-plan-board.component.ts — THÂN «Bảng phòng» = «ROOM RACK» ĐẶC (lượt 2 bản mẫu — dev góp ý #6 / #7: nhìn TỔNG THỂ sơ đồ, không cuộn nhiều, MÀU phân biệt trạng thái,
// có ghi chú): MỖI TẦNG MỘT DÒNG (ô nhãn tầng hẹp bên trái + ô phòng xếp tràn dòng bên phải), không khu, không thu / mở. Ô phòng ~9rem × 4.5rem (biến `--rp-w-tile` /
// `--rp-h-tile`), nền nhạt + viền trái đậm theo sắc trạng thái hiển thị (chín sắc — `.rp-tone--*`), mã to · cờ nhỏ · icon + chữ trạng thái · người đặt HOẶC ghi chú.
// Ô = role=button + tabindex=0, Enter / Space mở. Chế độ gọn (M4 STUB) = bảng gọn trong dòng tầng. CHỈ @Input / @Output — KHÔNG gọi API, không biết dữ liệu là giả.
// Chuyển từ bản mẫu sang màn thật khi dev «chốt UI» (2026-12-06): trang nối dữ liệu thật vào đúng các Input / Output.

import { ChangeDetectionStrategy, Component, ElementRef, EventEmitter, Injector, Input, OnChanges, Output, SimpleChanges, afterNextRender, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table/simple-table.state';
import { ROOM_PLAN_DISPLAY_KEYS } from '../room-plan.model';
import type { RoomPlanRoomDTO } from '../room-plan.model';
import { displayTone } from '../room-plan.util';
import type { RoomPlanZoneView } from '../room-plan.util';
import { boardFlags, noteTip, statusPillClass, tileLine, tileTexts } from './room-plan-board.util';
import { isOutOfOrder } from './room-plan-counts.util';
import { floorKey } from './room-plan-calendar.util';
import type { RoomPlanGroupView } from './room-plan-calendar.util';
import { displayPalette } from './room-plan-tones';
import { RoomPlanHkButtonComponent } from './room-plan-hk-button.component';
import { RoomPlanHkQuickComponent } from './room-plan-hk-quick.component';
import { canEditHousekeeping, HK_DISPLAY_BASE, HK_NAME_KEYS, type HkLockReason, type RoomPlanHkPick } from './room-plan-hk.util';

/** Số dòng tầng / ô khung xương khi nạp lần đầu. */
const SKELETON_ROWS = 5;
const SKELETON_TILES = 6;

/** Một cờ đã dịch của ô phòng. */
interface TileFlagView { id: string; icon: string; cls: string; text: string; }

/** Dữ liệu vẽ MỘT ô phòng (dựng sẵn ở `ngOnChanges` — mẫu HTML không gọi hàm mỗi lượt kiểm). */
interface TileView {
  room: RoomPlanRoomDTO;
  /** Lớp tông `.rp-tone--*` theo trạng thái hiển thị. */
  tone: string;
  icon: string;
  status: string;
  flags: TileFlagView[];
  /** Dòng cuối: người đặt (· đối tác) HOẶC ghi chú ('' = trống). */
  line: string;
  lineNote: boolean;
  /** Tooltip nhiều dòng (mã · loại · trạng thái · buồng phòng · người đặt · ghi chú). */
  tip: string;
  /** Tên truy cập: mã, trạng thái, người đặt, các cờ. */
  aria: string;
  /** Phòng KHÔNG trống (Đang ở / Đã đặt / Hỏng / Sắp trả): chữ buồng phòng ngắn nối sau trạng thái («Đang ở · Bẩn»); '' = phòng trống (trạng thái đã là buồng phòng). */
  hkLabel: string;
  /** Phòng Hỏng: KHÔNG hiện huy hiệu / nút buồng phòng (đổi ở hộp chi tiết — dev mặc định chờ chốt Q1). */
  out: boolean;
  /** Lý do khoá ô chọn nhiều phòng ('' = chọn được) + câu đã dịch. */
  lock: HkLockReason;
  lockText: string;
}

/** MỘT dòng của rack = một tầng (hoặc nhóm «ngoài tập cho thuê»). */
interface RackRow {
  key: string;
  name: string;
  /** Tên khu (chỉ khi có từ hai khu). */
  zone: string;
  count: number;
  bookingMatch: number | null;
  outOfSet: boolean;
  /** Chú thích ô nhãn (ngoài tập ⇒ câu gợi ý). */
  title: string;
  /** Tên nhóm cho trình đọc màn hình («Khối A · Tầng 1 · 6 phòng»). */
  aria: string;
  group: RoomPlanGroupView | null;
  tiles: TileView[];
  /** Chế độ gọn: các phòng CHỌN ĐƯỢC của tầng (cho «Chọn cả tầng»). */
  pickable: RoomPlanRoomDTO[];
  /** Số phòng của tầng CHƯA nạp (còn «Xem thêm»). */
  unloaded: number;
  /** Cột của bảng gọn của tầng: MỌI tầng cùng một bộ `compactColumns`, không ẩn cột nào kể cả «Ghi chú» (ui-design 0b #24). */
  cols: SimpleTableColumn<RoomPlanRoomDTO>[];
}

@Component({
  selector: 'app-room-plan-board',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SharedModule, GEmptyStateComponent, GSkeletonComponent, RoomPlanHkButtonComponent, RoomPlanHkQuickComponent],
  templateUrl: './room-plan-board.component.html',
  styleUrl: './room-plan-board.component.scss',
  host: { '[class.has-bulk]': 'selected.size > 0' },   // có phòng được chọn ⇒ thanh `.rp-bulk` (fixed, trang cha) phủ đáy vùng cuộn: scss chừa đệm đáy
})
export class RoomPlanBoardComponent implements OnChanges {
  /** Khu ▸ tầng của tóm tắt (MỌI tầng hiện liền — lượt 2). */
  @Input() zones: RoomPlanZoneView[] = [];
  /** Trạng thái từng nhóm tầng theo khoá `f{floorId}` (gán đối tượng MỚI khi đổi). */
  @Input() groups: Record<string, RoomPlanGroupView> = {};
  /** Nhóm «ngoài tập cho thuê» (null = không có). */
  @Input() outGroup: RoomPlanGroupView | null = null;
  @Input() outOfSetCount = 0;
  /** Khoá i18n của câu «không có gì để hiện» (Mã đặt phòng không khớp ⇒ «Không có đơn khớp», còn lại «Không có phòng khớp bộ lọc» — ui-review R-10). */
  @Input() emptyKey = 'room-plan.noRoomMatch';
  /** Chế độ gọn mà chưa chọn khu / tầng ⇒ «Chọn khu hoặc tầng» thay danh sách (R-05-02-31; dev mặc định chờ chốt Q5). */
  @Input() needFloor = false;
  /** Phòng vừa tìm thấy: viền chọn + cuộn tới ô. */
  @Input() highlightRoomId: number | null = null;
  /** Tăng mỗi lần nhảy tới phòng ⇒ cuộn lại kể cả khi vẫn phòng đó. */
  @Input() highlightTick = 0;
  /** Phòng đầu của đợt «Xem thêm» vừa nạp: tự đưa vào tầm nhìn nếu nằm ngoài khung (cuộn tối thiểu). */
  @Input() revealRoomId: number | null = null;
  /** «Đời» dữ liệu (xem Lịch): tăng khi dữ liệu thay do thao tác ⇒ các dòng tầng dựng lại một lần, không dời dần. */
  @Input() epoch = 0;
  /** Lần nạp ĐẦU (chưa có tóm tắt) ⇒ khung xương đúng chỗ. */
  @Input() loading = false;
  /** Chế độ gọn: danh sách một cột — mã · loại · trạng thái · buồng phòng · ghi chú · năm nút đổi nhanh (dev góp ý #15). */
  @Input() compact = false;
  /** Có quyền `Housekeeping/Update` (không ⇒ mọi nút buồng phòng + ô chọn khoá có lý do). */
  @Input() hkAllowed = true;
  /** Mã phòng đang ghi buồng phòng (icon xoay, nút khoá). Đối tượng MỚI mỗi lần đổi. */
  @Input() hkPendingIds: ReadonlySet<number> = new Set<number>();
  /** Mã phòng đã tích (chọn nhiều). Đối tượng MỚI mỗi lần đổi. */
  @Input() selected: ReadonlySet<number> = new Set<number>();
  /** Lô đang chạy ⇒ khoá ô chọn. */
  @Input() batchBusy = false;

  @Output() readonly openRoom = new EventEmitter<RoomPlanRoomDTO>();
  @Output() readonly openHousekeeping = new EventEmitter<RoomPlanRoomDTO>();
  /** Chọn một trạng thái buồng phòng ở nút của ô / hàng nút của dòng gọn. */
  @Output() readonly hkPick = new EventEmitter<RoomPlanHkPick>();
  /** «Sửa kèm ghi chú…» ở menu của nút. */
  @Output() readonly hkEdit = new EventEmitter<RoomPlanRoomDTO>();
  /** Tích / bỏ tích ô chọn nhiều của một phòng. */
  @Output() readonly selectToggle = new EventEmitter<RoomPlanRoomDTO>();
  /** «Chọn cả tầng» của bảng gọn: các phòng chọn được của tầng + tích / bỏ tích. */
  @Output() readonly selectMany = new EventEmitter<{ rooms: RoomPlanRoomDTO[]; on: boolean }>();
  /** «Xem thêm n phòng» của một tầng (khoá nhóm) — màn nạp trang kế tiếp và NỐI vào. */
  @Output() readonly loadMore = new EventEmitter<string>();
  @Output() readonly retry = new EventEmitter<string>();
  @Output() readonly clearFilters = new EventEmitter<void>();

  /** Tô cả dòng của phòng tìm thấy ở Chế độ gọn — hàm MỚI mỗi lần đổi để bảng vẽ lại. */
  compactRowTone: SimpleTableRowTone<RoomPlanRoomDTO> | null = null;
  /** Dòng rack đã dựng (mảng MỚI khi đầu vào đổi). */
  rows: RackRow[] = [];
  /** Chỉ số dòng / ô khung xương. */
  readonly skeletonRows = Array.from({ length: SKELETON_ROWS }, (_, i) => i);
  readonly skeletonTiles = Array.from({ length: SKELETON_TILES }, (_, i) => i);
  /**
   * Cột của bảng gọn — MỘT bộ cột CỐ ĐỊNH cho MỌI tầng (dev 2026-12-10, ui-design 0b #24: «cố định các cột dễ biết size»; trước đây tầng không có ghi chú bị bỏ cột «Ghi chú» ⇒ bảng `fixed`
   * chia lại bề rộng ⇒ các tầng lệch cột). Tổng chiều rộng KHAI SẴN = 52rem (832px); cột «Ghi chú» — cột duy nhất không khai độ rộng — nhận phần còn lại. Bề rộng bảng của tầng = khung − 2 × đệm host (24px) − thanh cuộn dọc
   * của vùng cuộn (8px, `_base.scss` `::-webkit-scrollbar`) − nhãn tầng (104px; 88px khi khung ≤ 64rem) − khoảng cách (8px): ở màn 1366 ≈ 930px (ui-snap 2026-12-06 đo 938px trước khi có thanh cuộn) ⇒ «Ghi chú» ≈ 98px (6,1rem);
   * ở 1280 ≈ 28px; từ ≈ 1252 trở xuống = 0 ⇒ bảng 832px rộng hơn khung ⇒ cuộn NGANG trong `.g-table-wrap` của từng tầng (giới hạn của bộ cột cố định, ước tính từ mã, chưa đo). Trước là 58,5rem ⇒ 2px, tiêu đề biến mất,
   * chữ ghi chú tràn đè lên «Đổi nhanh». KHÔNG dùng `fill`: sàn của cột ghi chú sẽ nâng bề rộng tối thiểu của bảng.
   */
  readonly compactColumns: SimpleTableColumn<RoomPlanRoomDTO>[] = [
    { key: 'pick', label: 'room-plan.hk.compact.pick', width: '3.5rem' },
    { key: 'code', label: 'room-plan.grid.room', width: '5rem' },
    { key: 'roomTypeName', label: 'room-plan.roomTypeName', width: '8.5rem' },
    { key: 'displayStatus', label: 'room-plan.displayStatus', width: '8.5rem' },
    { key: 'housekeepingStatus', label: 'room-plan.housekeepingStatus', width: '7.5rem' },
    { key: 'note', label: 'room-plan.hk.compact.note' },
    { key: 'quick', label: 'room-plan.hk.compact.quick', width: '19rem' },
  ];

  private readonly translate = inject(TranslateService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  /** Hàm dịch truyền cho hàm thuần. */
  private readonly t = (key: string, params?: Record<string, unknown>): string => this.translate.instant(key, params);

  /**
   * Hàm làm gì: đầu vào đổi ⇒ dựng lại các dòng rack (một tầng một dòng + ngoài tập); phòng tìm thấy đổi ⇒ cuộn tới ô của nó sau lần vẽ kế tiếp.
   * @param changes các Input vừa đổi. Tác dụng phụ: gán `rows`; hẹn cuộn trang (DOM).
   */
  ngOnChanges(changes: SimpleChanges): void {
    // Khoá dòng mang «đời» dữ liệu (xem Lịch): dữ liệu thay do thao tác ⇒ dòng tầng dựng lại một lần.
    if (changes['zones'] || changes['groups'] || changes['outGroup'] || changes['outOfSetCount'] || changes['hkAllowed'] || changes['compact']) this.rows = this.buildRows().map((r) => ({ ...r, key: `${this.epoch}:${r.key}` }));
    if (changes['revealRoomId'] && this.revealRoomId !== null) {
      const id = this.revealRoomId;
      // Đợt «Xem thêm» xong: cuộn tối thiểu + ĐƯA FOCUS tới phòng đầu của đợt mới (nút «Xem thêm» đã khoá / biến mất ⇒ không mất vị trí bàn phím — ui-review R-11).
      afterNextRender(() => {
        const el = this.host.nativeElement.querySelector<HTMLElement>(`[data-rp-room="${id}"]`);
        el?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
        // Chế độ gọn: mốc nằm trên vỏ `g-button` (không nhận focus) ⇒ focus nút bên trong.
        (el?.matches('[tabindex], button') ? el : el?.querySelector<HTMLElement>('button'))?.focus({ preventScroll: true });
      }, { injector: this.injector });
    }
    if (changes['highlightRoomId']) {
      const found = this.highlightRoomId;
      this.compactRowTone = found === null ? null : (room) => (room.id === found ? 'primary' : null);
    }
    if ((changes['highlightRoomId'] || changes['highlightTick']) && this.highlightRoomId !== null) {
      const id = this.highlightRoomId;
      afterNextRender(() => this.host.nativeElement.querySelector(`[data-rp-room="${id}"]`)?.scrollIntoView({ block: 'center', inline: 'nearest' }), { injector: this.injector });
    }
  }

  /**
   * Hàm làm gì: dựng các dòng rack theo thứ tự Khu ▸ Tầng của tóm tắt + dòng «ngoài tập cho thuê» cuối (khi có).
   * @returns mảng dòng MỚI. Tác dụng phụ: không.
   */
  private buildRows(): RackRow[] {
    const showZone = this.zones.length > 1;
    const out: RackRow[] = [];
    for (const z of this.zones) {
      for (const f of z.floors) {
        const group = this.groups[floorKey(f.floorId)] ?? null;
        const zone = showZone ? f.zoneName : '';
        const full = this.t('room-plan.grid.floorRow', { name: zone ? `${zone} · ${f.floorName}` : f.floorName, n: f.roomCount });
        out.push({
          key: floorKey(f.floorId), name: f.floorName, zone, count: f.roomCount, bookingMatch: f.bookingMatchCount ?? null, outOfSet: false,
          title: full, aria: full, group, tiles: (group?.rooms ?? []).map((r) => this.tile(r)), ...this.compactOf(group),
        });
      }
    }
    if (this.outGroup && this.outOfSetCount) {
      const name = this.t('room-plan.grid.outOfSetLabel');
      out.push({
        key: this.outGroup.key, name, zone: '', count: this.outOfSetCount, bookingMatch: null, outOfSet: true,
        title: this.t('room-plan.outOfSetHint'), aria: this.t('room-plan.grid.floorRow', { name, n: this.outOfSetCount }),
        group: this.outGroup, tiles: this.outGroup.rooms.map((r) => this.tile(r)), ...this.compactOf(this.outGroup),
      });
    }
    return out;
  }

  /**
   * Hàm làm gì: phần riêng của chế độ gọn cho MỘT tầng — phòng chọn được + cột. MỌI tầng cùng MỘT bộ cột (`compactColumns`, không lọc bỏ cột nào, kể cả «Ghi chú» khi cả tầng không có ghi chú)
   * để các tầng thẳng cột với nhau (dev 2026-12-10, ui-design 0b #24; thay cách ẩn cột của ui-review R-21).
   * @param group nhóm tầng. @returns `{ pickable, cols }`. Tác dụng phụ: không.
   */
  private compactOf(group: RoomPlanGroupView | null): Pick<RackRow, 'pickable' | 'cols' | 'unloaded'> {
    const rooms = group?.rooms ?? [];
    return {
      pickable: rooms.filter((r) => canEditHousekeeping(r, this.hkAllowed).ok), cols: this.compactColumns,
      unloaded: Math.max(0, (group?.total ?? 0) - rooms.length),
    };
  }

  /**
   * Hàm làm gì: trạng thái ô «Chọn cả tầng» theo các phòng đã tích. Còn phòng CHƯA nạp ⇒ không bao giờ 'all': ô chỉ tích được phòng đang hiện (RP3-04).
   * @param r dòng tầng. @returns 'all' | 'some' | 'none'. Tác dụng phụ: không.
   */
  pickState(r: RackRow): 'all' | 'some' | 'none' {
    const n = r.pickable.filter((x) => this.selected.has(x.id)).length;
    return !r.pickable.length || n === 0 ? 'none' : n === r.pickable.length && !r.unloaded ? 'all' : 'some';
  }

  /** Chữ cạnh ô chọn của tầng + tên truy cập: còn phòng chưa nạp ⇒ nói rõ «phòng đang hiện». @param r dòng tầng. */
  pickText(r: RackRow): { short: string; label: string } {
    return r.unloaded
      ? { short: this.t('room-plan.hk.pickShownShort'), label: this.t('room-plan.hk.pickShown', { floor: r.name, n: r.unloaded }) }
      : { short: this.t('room-plan.hk.pickFloorShort'), label: this.t('room-plan.hk.pickFloor', { floor: r.name }) };
  }

  /**
   * Hàm làm gì: bấm ô chọn của tầng — đã tích hết phòng đang hiện ⇒ bỏ tích, chưa ⇒ tích (không dựa vào `checked` của trình duyệt: ô một phần sẽ kẹt).
   * Trình duyệt đã tự lật ô trước khi phát `change` ⇒ trả về đúng giá trị đang vẽ, để lần cập nhật kế tiếp của Angular ghi đúng.
   * @param r dòng tầng; @param box ô chọn. Tác dụng phụ: sửa `box`; phát `selectMany`.
   */
  toggleFloor(r: RackRow, box: HTMLInputElement): void {
    const state = this.pickState(r);
    box.checked = state === 'all';
    box.indeterminate = state === 'some';
    this.selectMany.emit({ rooms: r.pickable, on: !r.pickable.every((x) => this.selected.has(x.id)) });
  }

  /**
   * Hàm làm gì: dữ liệu vẽ MỘT ô phòng (tông, icon + chữ trạng thái, cờ đã dịch, dòng cuối, tooltip, tên truy cập).
   * @param room phòng.
   * @returns đối tượng vẽ. Tác dụng phụ: không.
   */
  private tile(room: RoomPlanRoomDTO): TileView {
    const status = this.t(`room-plan.display.${ROOM_PLAN_DISPLAY_KEYS[room.displayStatus] ?? 'unknown'}`);
    // MỘT bộ tên buồng phòng cho ô · tooltip · aria · chip (Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền — ui-review R-20 / R-23).
    const hk = this.t(`room-plan.tile.${HK_NAME_KEYS[room.housekeepingStatus] ?? 'dirty'}`);
    const out = isOutOfOrder(room);
    const vacant = room.displayStatus >= HK_DISPLAY_BASE;
    const notes = noteTip(room, this.t);
    const flags = boardFlags(room).map((f): TileFlagView => ({
      id: f.id, icon: f.icon, cls: `rp-tile__flag rp-tile__flag--${f.tone}`, text: f.id === 'note' ? notes : this.t(f.key),
    }));
    const line = tileLine(room, this.t);
    const { tip, aria } = tileTexts({ room, status, hk, vacant, out, line: line.text, noteLine: line.note, notes, flagTexts: flags.filter((f) => f.id !== 'note').map((f) => f.text), t: this.t });
    const lock = canEditHousekeeping(room, this.hkAllowed);
    return {
      room, tone: `rp-tone--${displayPalette(room.displayStatus)}`, icon: displayTone(room.displayStatus).icon, status, flags,
      line: line.text, lineNote: line.note, tip, aria,
      hkLabel: vacant || out ? '' : hk, out,
      lock: lock.reason, lockText: lock.ok ? '' : this.t(`room-plan.hk.lock.${lock.reason}`),
    };
  }

  /**
   * Hàm làm gì: phím trên ô phòng — Enter mở chi tiết · Space tích / bỏ tích ô chọn nhiều (ô khoá thì không làm gì) · B mở menu buồng phòng của ô (ô Hỏng / khoá không có nút ⇒ bỏ qua; ui-review R-09).
   * @param e phím nhấn; @param t ô phòng. Tác dụng phụ: phát `openRoom` / `selectToggle` hoặc bấm nút buồng phòng của ô.
   */
  onTileKey(e: KeyboardEvent, t: TileView): void {
    if (e.ctrlKey || e.metaKey || e.altKey) return;
    if (e.key === 'Enter') { this.openRoom.emit(t.room); return; }
    if (e.key === ' ') {
      e.preventDefault();
      if (!t.lock && !this.batchBusy) this.selectToggle.emit(t.room);
      return;
    }
    if (e.key === 'b' || e.key === 'B') {
      const box = (e.currentTarget as HTMLElement | null)?.closest('.rp-tilebox');
      const btn = box?.querySelector<HTMLButtonElement>('app-room-plan-hk-button button');
      if (btn) { e.preventDefault(); btn.click(); }
    }
  }

  /**
   * Hàm làm gì: tông + icon + chữ trạng thái hiển thị cho bảng gọn (M4 STUB).
   * @param room phòng.
   * @returns `{ pill, icon, text }`. Tác dụng phụ: không.
   */
  compactStatus(room: RoomPlanRoomDTO): { pill: string; icon: string; text: string } {
    const d = displayTone(room.displayStatus);
    return { pill: `${statusPillClass(d.tone)} g-status--sm`, icon: d.icon, text: this.t(`room-plan.display.${ROOM_PLAN_DISPLAY_KEYS[room.displayStatus] ?? 'unknown'}`) };
  }

  /**
   * Hàm làm gì: chữ trạng thái buồng phòng cho bảng gọn (M4 STUB).
   * @param room phòng.
   * @returns chữ. Tác dụng phụ: không.
   */
  compactHk(room: RoomPlanRoomDTO): string {
    return this.t(`room-plan.tile.${HK_NAME_KEYS[room.housekeepingStatus] ?? 'dirty'}`);   // cùng tên với menu / hàng nút (Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền)
  }

  /** Phòng Hỏng (không nút buồng phòng ở dòng gọn). */
  isOut(room: RoomPlanRoomDTO): boolean {
    return isOutOfOrder(room);
  }

  /**
   * Hàm làm gì: chữ ghi chú của dòng gọn (nhãn nâng cao + ghi chú buồng phòng, cắt «…» ở ô).
   * @param room phòng. @returns chữ hoặc ''. Tác dụng phụ: không.
   */
  compactNote(room: RoomPlanRoomDTO): string {
    return noteTip(room, this.t);
  }

  /**
   * Hàm làm gì: lý do khoá ô chọn của dòng gọn (câu đã dịch) hoặc ''.
   * @param room phòng. @returns câu. Tác dụng phụ: không.
   */
  compactLockText(room: RoomPlanRoomDTO): string {
    const lock = canEditHousekeeping(room, this.hkAllowed);
    return lock.ok ? '' : this.t(`room-plan.hk.lock.${lock.reason}`);
  }

  /**
   * Hàm làm gì: khoá theo dõi dòng của bảng gọn.
   * @param _i chỉ số; @param room phòng.
   * @returns Id phòng. Tác dụng phụ: không.
   */
  readonly trackRoom = (_i: number, room: RoomPlanRoomDTO): number => room.id;
}
