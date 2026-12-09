// parts/rsv-detail-tabs.component.ts — BA TAB CÒN LẠI (Thanh toán · Thông tin đơn · Lịch sử): đúng khối của màn thật (V2-11…18, #109). `kind` chọn tab.
// Đợt 2 — «nhật ký thao tác hàng loạt» (F-06-11 M4) = tab Lịch sử như màn thật (#92): thêm hàng lọc loại / phòng, mục HÀNG LOẠT có huy hiệu trạng thái lô và nút «Xem kết quả lô».
import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent } from '@ui/states';
import { formatDateTime } from '@core/utils/date.util';
import { BATCH_OP_KEYS, BATCH_STATUS_KEYS } from '../../../main/reservation/reservation.batch.model';
import { batchHistoryView } from '../../../main/reservation/reservation.detail.util';
import type { ReservationDetailDTO, ReservationRoomCountsDTO } from '../../../main/reservation/reservation.model';
import type { ReservationHistoryItemDTO, ReservationPaymentDTO } from '../../../main/reservation/reservation.detail.model';
import { signedMoneyText } from '../../../main/reservation/reservation.list.util';
import { RsvInfoTabComponent } from './rsv-info-tab.component';

const KIND_ICON: Record<string, string> = { LOG: 'edit_note', PRICE: 'price_change', MOVE: 'swap_horiz', BATCH: 'checklist' };

@Component({
  selector: 'app-rsv-detail-tabs',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, RsvInfoTabComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    @switch (kind()) {
      @case ('payments') {
        <div class="g-table-wrap pms-table-m3 pms-table-m3--rows">
          <g-simple-table [columns]="paymentColumns" [rows]="payments()" caption="reservation.pay.caption" dense [framed]="false">
            <ng-template gSimpleCell="kind" let-row><span class="g-status g-status--sm g-status--success"><mat-icon aria-hidden="true">{{ row.kind === 1 ? 'savings' : 'payments' }}</mat-icon>{{ 'reservation.pay.kind.' + row.kind | translate }}</span></ng-template>
          </g-simple-table>
        </div>
        <span class="g-text--xs g-text--muted">{{ 'reservation.pay.readOnlyShort' | translate }}</span>
      }
      @case ('info') { <app-rsv-info-tab [head]="head()" [counts]="counts()" /> }
      @default {
        <div class="g-cluster rsdt-filter" role="toolbar" [attr.aria-label]="'reservation.history.toolbar' | translate">
          <ct-choice-group size="sm" [stretch]="false" [hideLabel]="true" [ariaLabel]="'reservation.history.kindAria' | translate" [dataSource]="kindOptions" [ngModel]="filter" (ngModelChange)="picked = $event" />
          <ct-select-for-storage plain class="input-sm mb-0 rsdt-room" [dataSource]="roomChoices" [ngModel]="0" [label]="'reservation.history.room' | translate" />
          <span class="g-flex-1"></span>
          <g-button type="text" size="sm" icon="open_in_new" [matTooltip]="'reservation.history.fullLogTip' | translate">{{ 'reservation.history.fullLog' | translate }}</g-button>
        </div>
        @if (rows.length) {
          <div class="g-table-wrap pms-table-m3 pms-table-m3--rows">
            <g-simple-table [columns]="historyColumns" [rows]="rows" caption="reservation.history.caption" dense [framed]="false">
              <ng-template gSimpleCell="what" let-row>
                <span class="g-stack">
                  <span class="g-cluster">
                    <mat-icon class="g-icon-baseline pms-icon-inline g-text--muted" aria-hidden="true">{{ iconOf(row.kind) }}</mat-icon>
                    <span class="g-text--strong">{{ titleOf(row) }}</span>
                    @if (row.kind === 'BATCH') { <span class="g-status g-status--sm" [class.g-status--success]="row.batchStatus === 2" [class.g-status--warn]="row.batchStatus === 3 || row.batchStatus === 4"><mat-icon aria-hidden="true">{{ row.batchStatus === 2 ? 'check_circle' : 'warning' }}</mat-icon>{{ statusOf(row) | translate }}</span> }
                  </span>
                  <span class="g-text--xs g-text--muted">{{ lineOf(row) }}</span>
                </span>
              </ng-template>
              <ng-template gSimpleCell="act" let-row>
                @if (row.kind === 'BATCH') { <g-button type="outlined" size="sm" icon="open_in_new" (click)="open(row)">{{ 'reservation.history.openBatch' | translate }}</g-button> }
              </ng-template>
            </g-simple-table>
          </div>
        } @else {
          <g-empty-state icon="history" title="reservation.history.empty" [compact]="true" />
        }
      }
    }
  `,
  // .rsdt-filter: nhãn nổi của ô viền nhô lên trên ô — thân tab cuộn nên chừa đệm trên kẻo nhãn «Phòng» bị cắt (như .rv-hfilter của màn thật).
  styles: [`:host { display: flex; flex-direction: column; gap: var(--g-space-2); } .rsdt-filter { padding-block-start: var(--g-space-2); } .rsdt-room { inline-size: calc(var(--g-space-8) * 6); }`],
})
export class RsvDetailTabsComponent {
  private readonly translate = inject(TranslateService);
  readonly kind = input.required<'payments' | 'info' | 'history'>();
  readonly head = input.required<ReservationDetailDTO>();
  readonly counts = input.required<ReservationRoomCountsDTO>();
  readonly payments = input<ReservationPaymentDTO[]>([]);
  readonly history = input<ReservationHistoryItemDTO[]>([]);
  /** Loại mục đang lọc lúc mở (`BATCH` = nhật ký lô). */
  readonly historyKind = input('all');
  readonly openBatch = output<{ op: number; errors: number }>();

  picked: string | null = null;
  readonly kindOptions = ['all', 'LOG', 'PRICE', 'MOVE', 'BATCH'].map((id) => ({ id, name: this.translate.instant(`reservation.history.kind.${id}`) }));
  readonly roomChoices = [{ id: 0, name: this.translate.instant('reservation.history.allRooms') }];

  get filter(): string { return this.picked ?? this.historyKind(); }
  get rows(): ReservationHistoryItemDTO[] { return this.filter === 'all' ? this.history() : this.history().filter((h) => h.kind === this.filter); }
  iconOf(kind: string): string { return KIND_ICON[kind] ?? 'history'; }
  titleOf(item: ReservationHistoryItemDTO): string {
    const view = batchHistoryView(item);
    return view ? this.translate.instant('reservation.history.batchTitle', { op: this.translate.instant(`reservation.batch.op.${BATCH_OP_KEYS[view.op]}`) }) : item.title;
  }
  lineOf(item: ReservationHistoryItemDTO): string {
    const view = batchHistoryView(item);
    return view ? this.translate.instant('reservation.history.batchLine', { total: view.total, ok: view.ok, errors: view.errors }) : `${item.detail}${item.reason ? ' · ' + item.reason : ''}`;
  }
  statusOf(item: ReservationHistoryItemDTO): string { return `reservation.batch.status.${BATCH_STATUS_KEYS[item.batchStatus ?? 2]}`; }
  open(item: ReservationHistoryItemDTO): void {
    const view = batchHistoryView(item);
    if (view) this.openBatch.emit({ op: view.op, errors: view.errors });
  }

  readonly paymentColumns: SimpleTableColumn<ReservationPaymentDTO>[] = [
    { key: 'dateSystem', label: 'reservation.pay.col.dateSystem', width: '104px', value: (r) => formatDateTime(r.dateSystem, 'dd/MM/yyyy') },
    { key: 'createdDate', label: 'reservation.pay.col.createdDate', width: '160px', muted: true, value: (r) => formatDateTime(r.createdDate, 'dd/MM/yyyy HH:mm') },
    { key: 'kind', label: 'reservation.pay.col.kind', width: '150px' },
    { key: 'serviceName', label: 'reservation.pay.col.method' },
    { key: 'folioLabel', label: 'reservation.pay.col.folio', width: '150px', value: (r) => r.folioLabel },
    { key: 'paymentRef', label: 'reservation.pay.col.ref', width: '128px', value: (r) => r.paymentRef ?? '—' },
    { key: 'amount', label: 'reservation.pay.col.amount', width: '128px', align: 'end', value: (r) => signedMoneyText(r.amount) },
    { key: 'user', label: 'reservation.pay.col.user', width: '140px', value: (r) => r.createdUserObject?.displayName ?? '—' },
    { key: 'note', label: 'reservation.pay.col.note', value: (r) => r.note ?? '—' },
  ];
  readonly historyColumns: SimpleTableColumn<ReservationHistoryItemDTO>[] = [
    { key: 'at', label: 'reservation.history.col.at', width: '160px', value: (r) => formatDateTime(r.at, 'dd/MM/yyyy HH:mm') },
    { key: 'roomLabel', label: 'reservation.history.col.room', width: '96px', value: (r) => r.roomLabel || '—' },
    { key: 'what', label: 'reservation.history.col.what' },
    { key: 'user', label: 'reservation.history.col.user', width: '168px', value: (r) => r.createdUserObject?.displayName ?? '—' },
    { key: 'act', label: 'reservation.history.col.act', hideLabel: true, width: '180px', align: 'end' },
  ];
}
