// parts/rsv-info-tab.component.ts — TAB «THÔNG TIN ĐƠN» chia THẺ (dev 2026-12-09: «nên chia các box tốt hơn»). NỘI DUNG và ĐIỀU KIỆN (khách đoàn · tạm giữ · ẩn danh…) lấy nguyên
// từ hàm thật `infoLines`; ở đây CHỈ xếp các dòng vào thẻ theo khoá nhãn. Tên thẻ, icon và kiểu thẻ = như hộp Tạo đơn (dev đã chốt). Ghép từ doc-v3: card (titled) · info (inline) · grid.
import { ChangeDetectionStrategy, Component, OnInit, inject, input } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { cellPill } from '@ui/base/base-main-module.component';
import { formatDateTime } from '@core/utils/date.util';
import type { ReservationDetailDTO, ReservationRoomCountsDTO } from '../../../main/reservation/reservation.model';
import { RESERVATION_STATUS_PILL } from '../../../main/reservation/reservation.list.util';
import { infoLines } from '../../../main/reservation/reservation.detail.util';

interface BoxDef { title: string; icon: string; labels: readonly string[] }
interface Box { title: string; icon: string; options: CtInfoOption[] }

/** Ba cột; thứ tự khoá trong thẻ lấy theo thứ tự dòng của `infoLines`. */
const COLUMNS: readonly (readonly BoxDef[])[] = [
  [
    { title: 'reservation.create.step.stay', icon: 'event', labels: ['reservation.rentalType', 'reservation.info.arrival', 'reservation.info.departure', 'reservation.info.roomCount', 'reservation.info.guestCount', 'reservation.info.breakfast', 'reservation.isHold', 'reservation.holdUntil'] },
  ],
  [
    { title: 'reservation.create.step.source', icon: 'handshake', labels: ['reservation.partnerGroupName', 'reservation.partnerName', 'reservation.bookingStatusName', 'reservation.onlineCode', 'reservation.paymentName'] },
    { title: 'reservation.info.section.order', icon: 'description', labels: ['reservation.bookingReference', 'reservation.status', 'reservation.isVisitors', 'reservation.bookingName', 'reservation.info.colorVisitors', 'reservation.info.autoMoveToMain'] },
  ],
  [
    { title: 'reservation.info.section.orderer', icon: 'person', labels: ['reservation.fullName', 'reservation.ordererPhone', 'reservation.ordererEmail'] },
    { title: 'reservation.info.section.audit', icon: 'manage_history', labels: ['reservation.createdDate', 'reservation.createdUser', 'reservation.info.updatedDate', 'reservation.info.updatedUser'] },
  ],
];
const STATUS_CELL = cellPill(RESERVATION_STATUS_PILL);

@Component({
  selector: 'app-rsv-info-tab',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-info-tab.component.html',
  styleUrl: './rsv-info-tab.component.scss',
})
export class RsvInfoTabComponent implements OnInit {
  private readonly translate = inject(TranslateService);

  readonly head = input.required<ReservationDetailDTO>();
  readonly counts = input.required<ReservationRoomCountsDTO>();

  columns: Box[][] = [];
  note = '—';

  ngOnInit(): void {
    const lines = infoLines(this.head(), this.counts(), {
      t: (key, params) => this.translate.instant(key, params),
      stamp: (value) => (value ? formatDateTime(value, 'dd/MM/yyyy HH:mm') || null : null),
    }).filter((l) => !l.header);

    this.columns = COLUMNS.map((column) => column.map((def): Box => ({
      title: def.title,
      icon: def.icon,
      options: lines.filter((l) => def.labels.includes(l.label ?? '')).map((l): CtInfoOption => ({
        label: this.translate.instant(l.label ?? ''), isTranslate: false, value: l.value ?? null,
        ...(l.kind === 'status' ? { cell: STATUS_CELL } : {}), ...(l.valueClass ? { valueClass: l.valueClass } : {}),
      })),
    })));
    this.note = String(lines.find((l) => l.label === 'reservation.note')?.value ?? '—');
  }
}
