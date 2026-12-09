// parts/rsv-band.component.ts — DẢI ĐẦU ĐƠN (khe [summary-band] của g-dialog-header): 8 ô NHƯ MÀN THẬT (#111; dev 2026-12-08 «quay về 8 ô»). Khác màn thật duy nhất: «Dự kiến còn thu» in đậm.
// Hàm chữ = hàm thuần THẬT của màn (reservation.detail.util / reservation.list.util / reservation.satellite.util).
import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { formatDateTime } from '@core/utils/date.util';
import type { ReservationDetailDTO, ReservationRoomCountsDTO } from '../../../main/reservation/reservation.model';
import type { ReservationMoneySummaryDTO } from '../../../main/reservation/reservation.detail.model';
import { RESERVATION_STATUS_PILL, moneyText, signedMoneyText, statusIconName, statusToneClass, totalView } from '../../../main/reservation/reservation.list.util';
import { createdBandSub, moneySubLines, ordererBandSub, partnerBandSub, serviceBand, stayBand, statusLineShown } from '../../../main/reservation/reservation.detail.util';
import { roomStatusCounts } from '../../../main/reservation/reservation.satellite.util';
import type { BandText, StayBand } from '../../../main/reservation/reservation.detail.util';

@Component({
  selector: 'app-rsv-band',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-band.component.html',
  styleUrl: './rsv-band.component.scss',
  host: { class: 'g-card g-card--band' },
})
export class RsvBandComponent {
  private readonly translate = inject(TranslateService);

  readonly head = input.required<ReservationDetailDTO>();
  readonly counts = input.required<ReservationRoomCountsDTO>();
  readonly money = input.required<ReservationMoneySummaryDTO>();
  /** true = tải số tiền lỗi ⇒ ba ô tiền «—» và nút tải lại ở ô Số dư Folio. */
  readonly moneyFailed = input(false);
  readonly retryMoney = output<void>();

  readonly plain = moneyText;

  /** Đếm phòng-đơn theo trạng thái (khi ≥ 2 trạng thái) — tooltip của pill trạng thái, như màn thật. */
  get statusCountText(): string {
    const parts = roomStatusCounts(this.counts());
    return statusLineShown(parts) ? parts.map((x) => this.translate.instant(`reservation.band.statusCount.${x.key}`, { n: x.n })).join(' · ') : '';
  }

  private readonly bandText: BandText = {
    t: (key, params) => this.translate.instant(key, params),
    stamp: (value) => (value ? formatDateTime(value, 'dd/MM/yyyy HH:mm') || null : null),
    time: (value) => formatDateTime(value, 'HH:mm') ?? '',
    dow: (index) => this.translate.instant(`reservation.grid.dow.${index}`),
  };

  get statusText(): string { const p = RESERVATION_STATUS_PILL[this.head().status]; return p ? this.translate.instant(p.textKey) : '—'; }
  get statusClass(): string { return statusToneClass(this.head().status); }
  get statusIcon(): string { return statusIconName(this.head().status) || 'help'; }
  get createdSub(): string { return createdBandSub(this.head().createdDate, this.bandText); }
  get partnerSub(): string { return partnerBandSub(this.head().partnerName, this.head().partnerGroupName); }
  get ordererSub(): string { return ordererBandSub(this.head().ordererPhone, this.head().ordererAnonymized); }
  get stay(): StayBand { return stayBand(this.head(), this.counts(), this.bandText); }
  get service(): { text: string; sub: string } {
    const s = this.moneyFailed() ? null : serviceBand(this.money());
    return s ? { text: signedMoneyText(s.total), sub: s.roomPosted === null ? '' : this.translate.instant('reservation.band.serviceSub', { v: signedMoneyText(s.roomPosted) }) } : { text: '—', sub: '' };
  }
  get subs(): { planned: string; paid: string; balance: string; expected: boolean } {
    if (this.moneyFailed()) return { planned: '', paid: '', balance: '', expected: false };
    const m = moneySubLines(this.money());
    const b = m.balance;
    return {
      planned: m.planned !== null ? this.translate.instant('reservation.band.plannedSub', { v: moneyText(m.planned) }) : '',
      paid: m.deposit !== null ? this.translate.instant('reservation.band.paidSub', { v: moneyText(m.deposit) }) : '',
      balance: !b ? '' : b.key === 'expected' ? this.translate.instant('reservation.band.balance.expected', { v: moneyText(b.v) }) : this.translate.instant(`reservation.band.balance.${b.key}`),
      expected: b?.key === 'expected',
    };
  }
  get balance() { return totalView(this.money().balance); }
}
