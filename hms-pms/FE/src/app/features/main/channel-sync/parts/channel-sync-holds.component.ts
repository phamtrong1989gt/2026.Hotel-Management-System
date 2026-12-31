// parts/channel-sync-holds.component.ts — «VÌ SAO CÒN N PHÒNG»: nội dung khung nổi khi rê chuột 3 giây vào một ô lịch (decisions A-206).
// Phép trừ như PMS đang tính tồn (quỹ phòng − khoá − Booked − In-house = còn trống; − giữ lại = số mặc định đẩy) + danh sách phòng đang giữ chỗ đêm đó.
// KHỐI HIỂN THỊ THUẦN: bản mẫu và màn thật dùng chung (màn thật nạp danh sách khi khung mở).
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { cellPill } from '@ui/base/table-builders';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { RESERVATION_STATUS } from '../../reservation/reservation.model';
import { RESERVATION_STATUS_PILL } from '../../reservation/reservation.list.util';
import type { ChannelSyncCell } from './channel-sync-board.component';

/** Trạng thái của một dòng giữ chỗ: hai trạng thái phòng-đơn của PMS, thêm «khoá phòng» và «đơn kênh chờ xử lý» (chưa có đặt phòng nên không ghi Booked). */
export const HOLD_BLOCKED = 99;
export const HOLD_CHANNEL_ORDER = 98;

export interface ChannelSyncHold {
  id: number;
  /** Số phòng; rỗng = đặt chưa xếp phòng. */
  room: string;
  code: string;
  /** Tên khách; dòng khoá phòng là lý do khoá. */
  guest: string;
  /** dd/MM – dd/MM. */
  stay: string;
  status: number;
  /** Đơn từ kênh chưa vào đặt phòng — đếm riêng ở phép trừ (R-16-05-10). */
  channelOrder?: boolean;
}

/** Các tổng máy chủ tính cùng lượt đọc danh sách (`ChannelSyncHoldsDTO`); `held` gồm Booked và In-house, KHÔNG gồm đơn kênh chờ (chỉ ở `channelHold`). */
export interface ChannelSyncHoldSummary { total: number; blocked: number; held: number; channelHold: number; free: number; reserve: number; base: number; }
/** Danh sách kèm các tổng — màn thật trả cả hai; bản mẫu chỉ trả danh sách. */
export interface ChannelSyncHoldData { rows: ChannelSyncHold[]; summary: ChannelSyncHoldSummary; }

const HOLD_PILL = {
  [RESERVATION_STATUS.Booked]: RESERVATION_STATUS_PILL[RESERVATION_STATUS.Booked],
  [RESERVATION_STATUS.Checkin]: RESERVATION_STATUS_PILL[RESERVATION_STATUS.Checkin],
  [HOLD_BLOCKED]: { icon: 'build', text: 'Khoá phòng', textKey: 'channel-sync.holdBlocked', color: 'warn' as const },
  [HOLD_CHANNEL_ORDER]: { icon: 'pending_actions', text: 'Chờ xử lý', textKey: 'channel-sync.holdWaiting', color: 'warn' as const },
};

@Component({
  selector: 'app-channel-sync-holds',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="csh__sum">
      @for (part of parts(); track part.label) {
        @if (part.op) { <span class="g-text--muted">{{ part.op }}</span> }
        <span class="csh__part"><strong class="g-num">{{ part.value }}</strong><span class="g-text--xs g-text--muted">{{ part.label | translate }}</span></span>
      }
    </div>
    @if (cell().push !== base()) {
      <p class="g-text--sm g-text--warn mb-0">{{ 'channel-sync.holdTyped' | translate: { n: cell().push } }}</p>
    }
    <g-simple-table dense [columns]="columns" [rows]="holds()" [trackBy]="trackHold" ariaLabel="channel-sync.holdList" emptyText="channel-sync.holdNone" />
  `,
  styleUrl: './channel-sync-holds.component.scss',
})
export class ChannelSyncHoldsComponent {
  readonly cell = input.required<ChannelSyncCell>();
  readonly reserve = input(0);
  readonly holds = input<ChannelSyncHold[]>([]);
  readonly summary = input<ChannelSyncHoldSummary | null>(null);

  private readonly translate = inject(TranslateService);

  /** Đếm phòng đang giữ chỗ theo một trạng thái (đặt, đang ở, khoá). */
  private count(status: number): number { return this.holds().filter((h) => h.status === status && !h.channelOrder).length; }

  private readonly channelOrders = computed(() => this.holds().filter((h) => h.channelOrder).length);
  readonly base = computed(() => this.summary()?.base ?? this.cell().base);

  /** Phép trừ: có tổng của máy chủ thì dùng tổng đó (Booked = đang giữ chỗ − In-house), không thì đếm từ danh sách. */
  readonly parts = computed(() => {
    const s = this.summary();
    const inHouse = this.count(RESERVATION_STATUS.Checkin);
    const channel = s?.channelHold ?? this.channelOrders();
    return [
      { op: '', value: s?.total ?? this.cell().total, label: 'channel-sync.totalRooms' },
      { op: '−', value: s?.blocked ?? this.count(HOLD_BLOCKED), label: 'channel-sync.sumBlocked' },
      { op: '−', value: s ? Math.max(0, s.held - inHouse) : this.count(RESERVATION_STATUS.Booked), label: 'channel-sync.sumBooked' },
      { op: '−', value: inHouse, label: 'channel-sync.sumInHouse' },
      ...(channel ? [{ op: '−', value: channel, label: 'channel-sync.sumChannelOrder' }] : []),
      { op: '=', value: s?.free ?? this.cell().free, label: 'channel-sync.sumFree' },
      { op: '−', value: s?.reserve ?? this.reserve(), label: 'channel-sync.sumReserve' },
      { op: '=', value: this.base(), label: 'channel-sync.sumPush' },
    ];
  });

  readonly columns: SimpleTableColumn<ChannelSyncHold>[] = [
    { key: 'room', label: 'channel-sync.holdRoom', width: '5rem', format: (value) => (value ? String(value) : this.translate.instant('channel-sync.holdUnassigned')) },
    { key: 'code', label: 'channel-sync.holdCode', width: '8.5rem' },
    { key: 'guest', label: 'channel-sync.holdGuest', ellipsis: true },
    { key: 'stay', label: 'channel-sync.holdStay', width: '7.5rem' },
    { key: 'status', label: 'channel-sync.holdStatus', width: '8rem', value: (hold) => (hold.channelOrder ? HOLD_CHANNEL_ORDER : hold.status), cell: cellPill(HOLD_PILL) },
  ];
  readonly trackHold = (_: number, hold: ChannelSyncHold): number => hold.id;
}
