// reservation-detail.dialog.sample.component.ts — VỎ hộp «Chi tiết đơn» của bản mẫu: đầu hộp, dải tóm tắt, lưới phòng rút gọn theo hộp thật (`main/reservation/detail`, dùng chung tệp scss của hộp thật).
// Phần MỚI duy nhất là khối thật `app-today-work` cạnh tên đơn. Chỉ FE: không API; bấm nút của một việc thì đơn giả đổi trạng thái như đã làm xong.
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GTabDirective } from '@ui/tabs/g-tab.directive';
import { GTabDef, GTabsComponent } from '@ui/tabs/g-tabs.component';
import { TodayWorkComponent } from '../../main/reservation/detail/parts/today-work.component';
import { TodayWorkItem, workRow } from '../../main/reservation/detail/parts/today-work.util';
import { RESERVATION_STATUS } from '../../main/reservation/reservation.model';
import { dayShort, systemDayText } from '../../main/reservation/reservation.detail.util';
import { balanceView, moneyText, statusIconName, statusToneClass } from '../../main/reservation/reservation.list.util';
import { SAMPLE_BAR, SAMPLE_CASES, SYSTEM_DATE, SampleCase, SampleRoom, orderOf, perform, workOf } from './reservation-today-work.sample-data';

export interface ReservationDetailSampleData { state: SampleCase }

@Component({
  selector: 'app-reservation-detail-dialog-sample',
  standalone: true,
  imports: [SharedModule, GTabDirective, GTabsComponent, TodayWorkComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reservation-detail.dialog.sample.component.html',
  styleUrl: '../../main/reservation/detail/reservation-detail.component.scss',
})
export class ReservationDetailDialogSampleComponent {
  readonly data = inject<ReservationDetailSampleData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<unknown, SampleCase>>(MatDialogRef);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly t = (key: string, params?: Record<string, unknown>): string => this.translate.instant(key, params);

  readonly bar = SAMPLE_BAR;
  readonly cases = SAMPLE_CASES;
  readonly status = RESERVATION_STATUS;
  readonly caseName = SAMPLE_CASES.find((c) => c.id === this.data.state)?.name ?? '';
  readonly systemDay = systemDayText(SYSTEM_DATE, (i) => this.t(`reservation.grid.dow.${i}`));
  readonly today = { dow: this.systemDay?.split(' ')[0] ?? '', day: dayShort(SYSTEM_DATE) };
  readonly tabs: GTabDef[] = [
    { id: 'rooms', label: this.t('reservation.tab.rooms'), icon: 'bed' }, { id: 'transactions', label: this.t('reservation.tab.transactions'), icon: 'receipt_long' },
    { id: 'info', label: this.t('reservation.tab.info'), icon: 'description' }, { id: 'history', label: this.t('reservation.tab.history'), icon: 'history' },
  ];

  readonly loadState = signal<'loading' | 'ready' | 'error'>(this.data.state === 'loading' ? 'loading' : this.data.state === 'fail' ? 'error' : 'ready');
  readonly order = signal(orderOf(this.data.state));
  readonly work = computed(() => workOf(this.order(), this.data.state));
  readonly picked = signal(this.order().rooms[0].id);
  readonly room = computed(() => this.order().rooms.find((r) => r.id === this.picked()) ?? this.order().rooms[0]);
  readonly orderStatus = computed(() => {
    const has = (s: number): boolean => this.order().rooms.some((r) => r.status === s);
    return has(RESERVATION_STATUS.Checkin) ? RESERVATION_STATUS.Checkin : has(RESERVATION_STATUS.Booked) ? RESERVATION_STATUS.Booked : RESERVATION_STATUS.Checkout;
  });
  readonly sums = computed(() => {
    const rooms = this.order().rooms;
    const service = rooms.reduce((s, r) => s + r.service, 0);
    const paid = rooms.reduce((s, r) => s + r.paid, 0);
    return { service: moneyText(service), paid: moneyText(paid), balance: balanceView(service - paid), guests: rooms.reduce((s, r) => s + r.guests, 0) };
  });

  readonly columns: SimpleTableColumn<SampleRoom>[] = [
    { key: 'code', label: 'reservation.grid.colRoom', width: '132px' },
    { key: 'status', label: 'reservation.grid.colStatus', width: '128px' },
    { key: 'type', label: 'reservation.grid.colType', width: '116px', ellipsis: true },
    { key: 'guests', label: 'reservation.grid.colGuests', width: '84px', align: 'end' },
    { key: 'times', label: 'reservation.grid.colTimes', width: '132px' },
    { key: 'price', label: { key: 'reservation.grid.todayHead', params: this.today }, width: '174px', align: 'end', headerClass: 'g-simple-table__tone--muted' },
    { key: 'service', label: 'reservation.grid.colService', width: '96px', align: 'end' },
    { key: 'paid', label: 'reservation.grid.colPaid', width: '136px', align: 'end' },
    { key: 'due', label: 'reservation.grid.colDue', width: '112px', align: 'end' },
  ];
  readonly trackRoom = (_: number, r: SampleRoom): number => r.id;

  readonly money = moneyText;
  readonly day = dayShort;
  readonly tone = statusToneClass;
  readonly icon = statusIconName;
  readonly due = (r: SampleRoom) => balanceView(r.service - r.paid, undefined, !r.service && !r.paid);
  statusText(status: number): string {
    const key = ({ [RESERVATION_STATUS.Checkin]: 'checkin', [RESERVATION_STATUS.Checkout]: 'checkout', [RESERVATION_STATUS.NoShow]: 'noShow' } as Record<number, string>)[status] ?? 'booked';
    return this.t(`reservation.chip.${key}`);
  }
  hasTonight(r: SampleRoom): boolean { return r.from <= SYSTEM_DATE && r.to > SYSTEM_DATE; }

  act(item: TodayWorkItem): void {
    const row = workRow(item, SYSTEM_DATE, this.t);
    this.order.update((o) => perform(o, item));
    this.snack.info({ title: `${this.bar.done}: ${row.actionAria}` });
  }

  go(state: SampleCase): void { this.dialogRef.close(state); }
  reset(): void { this.order.set(orderOf(this.data.state)); }
  readonly close = (): void => this.dialogRef.close();
}
