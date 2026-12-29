// channel-order-detail.dialog.sample.component.ts — BẢN MẪU «Chi tiết đơn kênh»: xếp dọc, không tab — Đơn → Khách → Phòng và giá từng đêm → Lịch sử xử lý. Chỉ đọc; hành động ở đầu hộp.
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { cellDate, cellDateTime } from '@ui/base/table-builders';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { ORDER_STATUS, ORDER_STATUS_PILL, ORDER_TYPE_PILL } from './channel-order.sample-data';
import type { SampleOrderLog, SampleOrderNight, SampleOrderRoom, SampleOrderRow } from './channel-order.sample-data';

export interface SampleOrderDetailData { row: SampleOrderRow; viewer: boolean; }
export type SampleOrderDetailResult = 'retry' | 'overbook' | 'handled' | 'ignore' | 'reservation';

@Component({
  selector: 'app-channel-order-detail-dialog-sample',
  standalone: true,
  imports: [SharedModule, DatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-order-detail.dialog.sample.component.html',
})
export class ChannelOrderDetailDialogSampleComponent {
  readonly data = inject<SampleOrderDetailData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ChannelOrderDetailDialogSampleComponent, SampleOrderDetailResult>);
  private readonly translate = inject(TranslateService);

  readonly row = this.data.row;
  readonly pill = ORDER_STATUS_PILL[this.row.status as keyof typeof ORDER_STATUS_PILL];
  readonly typeKey = ORDER_TYPE_PILL[this.row.type as keyof typeof ORDER_TYPE_PILL].textKey;
  readonly pending = this.row.status === ORDER_STATUS.NeedAction || this.row.status === ORDER_STATUS.Failed;
  readonly title: string = this.translate.instant('channel-order.detailTitle', { code: this.row.code });

  readonly roomColumns: SimpleTableColumn<SampleOrderRoom>[] = [
    { key: 'channelRoom', label: 'channel-order.channelRoom', width: '14rem', ellipsis: true },
    { key: 'roomType', label: 'channel-order.roomType', ellipsis: true },
    { key: 'arrival', label: 'channel-order.arrival', width: '8rem', cell: cellDate() },
    { key: 'departure', label: 'channel-order.departure', width: '8rem', cell: cellDate() },
    { key: 'adults', label: 'channel-order.adults', width: '6rem', type: 'number', decimals: 0 },
    { key: 'children', label: 'channel-order.children', width: '6rem', type: 'number', decimals: 0 },
    { key: 'quantity', label: 'channel-order.quantity', width: '6rem', type: 'number', decimals: 0 },
    { key: 'amount', label: 'channel-order.amount', width: '9rem', type: 'number', decimals: 0 },
  ];
  readonly nightColumns: SimpleTableColumn<SampleOrderNight>[] = [
    { key: 'night', label: 'channel-order.night', width: '10rem', cell: cellDate() },
    { key: 'channelRoom', label: 'channel-order.channelRoom', ellipsis: true },
    { key: 'price', label: 'channel-order.price', width: '10rem', type: 'number', decimals: 0 },
  ];
  readonly logColumns: SimpleTableColumn<SampleOrderLog>[] = [
    { key: 'at', label: 'channel-order.logAt', width: '11rem', cell: cellDateTime() },
    { key: 'action', label: 'channel-order.logAction', width: '18rem', ellipsis: true },
    { key: 'result', label: 'channel-order.logResult', ellipsis: true },
  ];

  readonly actions: DialogHeaderAction[] = this.buildActions();

  readonly trackId = (_: number, row: { id: number }): number => row.id;

  private buildActions(): DialogHeaderAction[] {
    const t = (key: string): string => this.translate.instant(key);
    const open: DialogHeaderAction[] = this.row.reservationCode
      ? [{ label: t('channel-order.openReservation'), icon: 'open_in_new', out: true, click: () => this.ref.close('reservation') }]
      : [];
    if (this.data.viewer || !this.pending) return open;
    const overbook: DialogHeaderAction[] = this.row.noRoom ? [{ label: t('channel-order.overbook'), icon: 'hotel_class', out: true, click: () => this.ref.close('overbook') }] : [];
    return [
      ...open,
      { label: t('channel-order.ignore'), icon: 'block', out: true, click: () => this.ref.close('ignore') },
      { label: t('channel-order.markHandled'), icon: 'done_all', out: true, click: () => this.ref.close('handled') },
      ...overbook,
      { label: t('channel-order.retry'), icon: 'replay', out: true, primary: true, click: () => this.ref.close('retry') },
    ];
  }

  readonly closeFn = (): void => this.ref.close();
}
