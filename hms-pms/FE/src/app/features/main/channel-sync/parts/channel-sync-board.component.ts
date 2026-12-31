// parts/channel-sync-board.component.ts — LỊCH KÊNH của màn «Đồng bộ phòng trống»: bảng lõi viền mảnh, ba cột trái đứng yên (Loại phòng · Tổng phòng · tên dòng), mỗi ngày một cột.
// Mỗi loại phòng một hàng, trong ô xếp hai dòng (Hotel Link đang giữ · Đẩy lên kênh = ô nhập) nên số thẳng hàng với tên dòng.
// Ô nhập mặc định là số của PMS (còn trống − giữ lại, rê chuột xem); khác số Hotel Link ở dòng trên thì tô màu theo CHIỀU lệch (A-251): cam = kênh mở nhiều hơn số sẽ đẩy, dễ bán trùng; xanh = kênh mở ít hơn. Chú giải màu nằm ngay dưới bảng.
// Rê chuột vào một ô đủ 3 giây ⇒ khung nổi «vì sao còn N phòng» (`channel-sync-holds`); đưa chuột vào khung được, rời đi / gõ số / Esc thì đóng.
// KHỐI HIỂN THỊ THUẦN (Input, ô nhập do trang dựng): bản mẫu và màn thật dùng chung.
import { OverlayModule } from '@angular/cdk/overlay';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, ElementRef, computed, inject, input } from '@angular/core';
import { isObservable } from 'rxjs';
import type { Observable, Subscription } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import { resolvePositions } from '@ui/popover';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { ChannelSyncHoldsComponent } from './channel-sync-holds.component';
import type { ChannelSyncHold, ChannelSyncHoldData, ChannelSyncHoldSummary } from './channel-sync-holds.component';
import type { ChannelSyncTone } from './channel-sync-tone';

export { isDrift, toneOf } from './channel-sync-tone';
export type { ChannelSyncTone } from './channel-sync-tone';

/** Rê chuột đủ lâu mới mở — lướt qua các ô để gõ số thì không bật khung. */
const HOVER_DELAY_MS = 3000;
/** Chuột đi từ ô sang khung có một khe hở: chờ một nhịp rồi mới đóng. */
const LEAVE_DELAY_MS = 250;

interface HoverTip { key: string; roomTypeId: number; day: number; origin: HTMLElement; holds: ChannelSyncHold[]; summary: ChannelSyncHoldSummary | null; }

export interface ChannelSyncDay {
  /** Khoá cột của bảng: d0, d1… */
  key: string;
  date: string;
  /** 0 = Chủ nhật. */
  weekday: number;
  /** dd/MM. */
  short: string;
  month: number;
  year: string;
  today: boolean;
  weekend: boolean;
}

export interface ChannelSyncCell {
  date: string;
  /** Phòng trống của PMS. */
  free: number;
  /** Số phòng của loại = số lớn nhất nhập được. */
  total: number;
  /** Số mặc định theo PMS = phòng trống − giữ lại. */
  base: number;
  /** Số sẽ đưa lên kênh (đang nằm trong ô nhập). */
  push: number;
  /** Ô nhập của ô lịch này. */
  options: ControlOptions;
  /** Số Hotel Link đang giữ; null = chưa đọc. */
  channel: number | null;
  /** Chiều lệch so với số Hotel Link đang giữ (chưa đọc kênh: so với số đã gửi lần cuối); null = khớp. */
  tone: ChannelSyncTone | null;
  failed: boolean;
  /** Ngoài «Số ngày đẩy trước»: khoá, không tính lệch, không gửi. */
  locked?: boolean;
  /** Số đang gõ không hợp lệ (trống, lẻ, ngoài 0 … số phòng) — lõi tô đỏ và giữ câu lỗi. */
  invalid: boolean;
  /** Câu riêng của ô: máy chủ từ chối, kết quả lượt đẩy, hoặc vì sao chưa biết số kênh. */
  note?: string;
}

export interface ChannelSyncRoom {
  roomTypeId: number;
  roomTypeName: string;
  channelName: string;
  total: number;
  reserve: number;
  drift: number;
  /** Trong số ô lệch, bao nhiêu ô kênh mở nhiều hơn. */
  over: number;
  cells: ChannelSyncCell[];
}

@Component({
  selector: 'app-channel-sync-board',
  standalone: true,
  imports: [SharedModule, OverlayModule, ChannelSyncHoldsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-sync-board.component.html',
  styleUrl: './channel-sync-board.component.scss',
})
export class ChannelSyncBoardComponent {
  readonly days = input<readonly ChannelSyncDay[]>([]);
  readonly rooms = input<readonly ChannelSyncRoom[]>([]);
  /** Chỉ xem: hiện số, không có ô nhập. */
  readonly readonly = input(false);
  /** Đẩy tự động đang bật — chú giải nói số sửa tay giữ được tới khi nào. */
  readonly autoPush = input(true);
  /** Danh sách phòng đang giữ chỗ một đêm của một loại phòng; null = không có khung giải thích. Màn thật trả Observable (phát null = không đọc được). */
  readonly loadHolds = input<((roomTypeId: number, date: string) => ChannelSyncHold[] | Observable<ChannelSyncHoldData | null>) | null>(null);

  tip: HoverTip | null = null;
  readonly tipPositions = resolvePositions('bottom', false);
  private openTimer?: ReturnType<typeof setTimeout>;
  private closeTimer?: ReturnType<typeof setTimeout>;
  /** Lượt đọc danh sách giữ chỗ đang bay — rời ô thì bỏ. */
  private pending?: Subscription;
  private readonly cdr = inject(ChangeDetectorRef);

  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly columns = computed<SimpleTableColumn<ChannelSyncRoom>[]>(() => [
    { key: 'room', label: 'channel-sync.roomType', width: '11rem' },
    { key: 'total', label: 'channel-sync.totalRooms', width: '4rem', align: 'center' },
    { key: 'kind', label: 'channel-sync.lineKind', hideLabel: true, width: '6.25rem' },
    ...this.days().map((day, i): SimpleTableColumn<ChannelSyncRoom> => ({
      key: day.key,
      label: { key: 'channel-sync.dayHead', params: { date: day.short } },
      // Các cột liền nhau cùng tháng được bảng lõi gộp dưới một tiêu đề.
      group: { key: this.monthKey(day), params: { month: day.month, year: day.year } },
      width: '3.25rem',
      align: 'center',
      value: (room) => room.cells[i],
      cellTone: () => (day.weekend ? 'muted' : null),
      headerClass: day.today ? 'g-simple-table__tone--info' : day.weekend ? 'g-simple-table__tone--muted' : undefined,
    })),
  ]);

  /** Tháng chỉ còn một, hai ngày trong khoảng xem thì cột hẹp hơn chữ ⇒ dùng tên ngắn (ngày đủ đã có ở dòng dưới). */
  private monthKey(day: ChannelSyncDay): string {
    const shown = this.days().filter((d) => d.month === day.month && d.year === day.year).length;
    return shown < 3 ? 'channel-sync.monthShort' : 'channel-sync.monthHead';
  }

  /** Rời màn khi khung đang chờ mở / đóng thì huỷ hẹn giờ. */
  constructor() {
    inject(DestroyRef).onDestroy(() => { this.clearTimers(); this.pending?.unsubscribe(); });
  }

  /** Câu khi rê chuột: ô lệch thì nói rõ kênh mở dư / thiếu mấy phòng. */
  tipKey(cell: ChannelSyncCell): string {
    if (cell.locked) return 'channel-sync.outsideWindow';
    if (cell.failed) return 'channel-sync.cellFailed';
    return cell.channel === null || !cell.tone ? 'channel-sync.cellPms' : cell.tone === 'over' ? 'channel-sync.cellOver' : 'channel-sync.cellUnder';
  }

  /** Số phòng kênh mở dư hoặc thiếu so với số sẽ đẩy; chưa đọc kênh thì 0. */
  diff(cell: ChannelSyncCell): number { return Math.abs((cell.channel ?? cell.push) - cell.push); }

  /** Có ô ngoài «Số ngày đẩy trước» đang hiện (mọi loại phòng chung một mốc). */
  get hasLocked(): boolean { return !!this.rooms()[0]?.cells.some((c) => c.locked); }

  /** Hàng và ô đang được giải thích — đọc lại từ dữ liệu mới nhất mỗi lần vẽ. */
  get tipRoom(): ChannelSyncRoom | undefined { return this.rooms().find((r) => r.roomTypeId === this.tip?.roomTypeId); }

  /** Con trỏ vào một ô: chờ đủ lâu mới mở khung giải thích các phòng đang giữ chỗ đêm đó. */
  enterCell(event: Event, room: ChannelSyncRoom, day: number): void {
    clearTimeout(this.openTimer);
    // Ô đang báo lỗi thì không mở khung: khung che mất câu lỗi.
    if (room.cells[day].invalid) { this.closeTip(); return; }
    const key = `${room.roomTypeId}:${day}`;
    if (this.tip?.key === key) { clearTimeout(this.closeTimer); return; }
    this.pending?.unsubscribe();
    this.leaveTip();
    const load = this.loadHolds();
    if (!load) return;
    const origin = event.currentTarget as HTMLElement;
    this.openTimer = setTimeout(() => {
      const show = (holds: ChannelSyncHold[], summary: ChannelSyncHoldSummary | null): void => {
        clearTimeout(this.closeTimer);
        this.tip = { key, roomTypeId: room.roomTypeId, day, origin, holds, summary };
        this.cdr.markForCheck();
      };
      const result = load(room.roomTypeId, room.cells[day].date);
      if (isObservable(result)) this.pending = result.subscribe({ next: (data) => { if (data) show(data.rows, data.summary); }, error: () => undefined });
      else show(result, null);
    }, HOVER_DELAY_MS);
  }

  /** Con trỏ rời ô: bỏ lịch mở, khung đang mở thì hẹn đóng. */
  leaveCell(): void {
    clearTimeout(this.openTimer);
    this.pending?.unsubscribe();
    this.leaveTip();
  }

  /** Chuột đã vào khung: giữ khung, huỷ lịch mở của ô vừa lướt qua. */
  keepTip(): void { this.clearTimers(); }

  /** Hẹn đóng khung, chừa thời gian để chuột kịp di từ ô vào khung. */
  leaveTip(): void {
    clearTimeout(this.closeTimer);
    // Chỉ ẩn khung đang mở: không huỷ lịch mở của ô con trỏ vừa sang.
    if (this.tip) this.closeTimer = setTimeout(() => this.hideTip(), LEAVE_DELAY_MS);
  }

  /** Bấm / gõ số trong ô: đang sửa thì không che màn. */
  closeTip(): void {
    this.clearTimers();
    this.pending?.unsubscribe();
    this.hideTip();
  }

  /** Ẩn khung đang mở. */
  private hideTip(): void {
    if (!this.tip) return;
    this.tip = null;
    this.cdr.markForCheck();
  }

  /** Huỷ cả hai hẹn giờ mở và đóng khung. */
  private clearTimers(): void {
    clearTimeout(this.openTimer);
    clearTimeout(this.closeTimer);
  }

  /** Cuộn tới ô nhập của một loại phòng, một đêm và đặt con trỏ (từ danh sách ô hỏng). */
  focusCell(roomTypeId: number, date: string): void {
    const row = this.rooms().findIndex((r) => r.roomTypeId === roomTypeId);
    const column = this.days().findIndex((d) => d.date === date);
    if (row < 0 || column < 0) return;
    const input = this.element.nativeElement.querySelectorAll<HTMLInputElement>('input')[row * this.days().length + column];
    input?.scrollIntoView({ block: 'nearest', inline: 'center' });
    input?.focus();
    input?.select();
  }

  readonly trackRow = (_: number, room: ChannelSyncRoom): number => room.roomTypeId;

  /** Enter: nhảy sang ô kế (ngày sau, hết hàng thì xuống loại phòng sau). */
  focusNext(event: Event): void {
    event.preventDefault();
    this.focusInput(event, 1);
  }

  /** ↑ ↓: sang cùng ngày của loại phòng trên / dưới — không để phím đổi số như ô số thường. */
  focusRow(event: Event, direction: -1 | 1): void {
    event.preventDefault();
    this.focusInput(event, direction * this.days().length);
  }

  /** Lăn chuột trên ô số đang có con trỏ sẽ đổi số ngoài ý muốn ⇒ bỏ con trỏ trước khi trình duyệt xử lý; bảng vẫn cuộn như thường. */
  releaseWheel(event: Event): void {
    const target = event.target;
    if (target instanceof HTMLInputElement && target === document.activeElement) target.blur();
  }

  /** Đưa con trỏ tới ô nhập cách ô hiện tại `step` ô và bôi đen số; hết bảng thì đứng yên. */
  private focusInput(event: Event, step: number): void {
    const inputs = Array.from(this.element.nativeElement.querySelectorAll<HTMLInputElement>('input'));
    let index = inputs.indexOf(event.target as HTMLInputElement) + step;
    while (inputs[index]?.disabled) index += step;
    const next = inputs[index];
    next?.focus();
    next?.select();
  }
}
