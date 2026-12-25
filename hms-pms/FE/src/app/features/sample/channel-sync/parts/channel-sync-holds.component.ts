// parts/channel-sync-holds.component.ts — «VÌ SAO CÒN N PHÒNG»: nội dung khung nổi khi rê chuột 3 giây vào một ô lịch (decisions A-206).
// Phép trừ như PMS đang tính tồn (quỹ phòng − khoá − Booked − In-house = còn trống; − giữ lại = số mặc định đẩy) + danh sách phòng đang giữ chỗ đêm đó.
// KHỐI HIỂN THỊ THUẦN, sẽ chuyển sang màn thật (màn thật nạp danh sách khi khung mở).
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { cellPill } from '@ui/base/table-builders';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { RESERVATION_STATUS } from '../../../main/reservation/reservation.model';
import { RESERVATION_STATUS_PILL } from '../../../main/reservation/reservation.list.util';
import type { ChannelSyncCell } from './channel-sync-board.component';

/** Trạng thái của một dòng giữ chỗ: hai trạng thái phòng-đơn của PMS, thêm «khoá phòng». */
export const HOLD_BLOCKED = 99;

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
}

const HOLD_PILL = {
  [RESERVATION_STATUS.Booked]: RESERVATION_STATUS_PILL[RESERVATION_STATUS.Booked],
  [RESERVATION_STATUS.Checkin]: RESERVATION_STATUS_PILL[RESERVATION_STATUS.Checkin],
  [HOLD_BLOCKED]: { icon: 'build', text: 'Khoá phòng', textKey: 'channel-sync.holdBlocked', color: 'warn' as const },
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
    @if (cell().push !== cell().base) {
      <p class="g-text--sm g-text--warn mb-0">{{ 'channel-sync.holdTyped' | translate: { n: cell().push } }}</p>
    }
    <g-simple-table dense [columns]="columns" [rows]="holds()" [trackBy]="trackHold" ariaLabel="channel-sync.holdList" emptyText="channel-sync.holdNone" />
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: var(--g-space-2); }
    .csh__sum { display: flex; flex-wrap: wrap; align-items: center; gap: var(--g-space-3); }
    .csh__part { display: flex; flex-direction: column; align-items: center; }
  `,
})
export class ChannelSyncHoldsComponent {
  readonly cell = input.required<ChannelSyncCell>();
  readonly reserve = input(0);
  readonly holds = input<ChannelSyncHold[]>([]);

  private readonly translate = inject(TranslateService);

  private count(status: number): number { return this.holds().filter((h) => h.status === status).length; }

  readonly parts = computed(() => [
    { op: '', value: this.cell().total, label: 'channel-sync.totalRooms' },
    { op: '−', value: this.count(HOLD_BLOCKED), label: 'channel-sync.sumBlocked' },
    { op: '−', value: this.count(RESERVATION_STATUS.Booked), label: 'channel-sync.sumBooked' },
    { op: '−', value: this.count(RESERVATION_STATUS.Checkin), label: 'channel-sync.sumInHouse' },
    { op: '=', value: this.cell().free, label: 'channel-sync.sumFree' },
    { op: '−', value: this.reserve(), label: 'channel-sync.sumReserve' },
    { op: '=', value: this.cell().base, label: 'channel-sync.sumPush' },
  ]);

  readonly columns: SimpleTableColumn<ChannelSyncHold>[] = [
    { key: 'room', label: 'channel-sync.holdRoom', width: '5rem', format: (value) => (value ? String(value) : this.translate.instant('channel-sync.holdUnassigned')) },
    { key: 'code', label: 'channel-sync.holdCode', width: '8.5rem' },
    { key: 'guest', label: 'channel-sync.holdGuest', ellipsis: true },
    { key: 'stay', label: 'channel-sync.holdStay', width: '7.5rem' },
    { key: 'status', label: 'channel-sync.holdStatus', width: '8rem', cell: cellPill(HOLD_PILL) },
  ];
  readonly trackHold = (_: number, hold: ChannelSyncHold): number => hold.id;
}
