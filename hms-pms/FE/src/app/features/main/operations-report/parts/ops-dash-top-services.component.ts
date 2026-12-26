// parts/ops-dash-top-services.component.ts — KHỐI «Dịch vụ doanh thu cao» của Ngày xem (vòng 4, S3; cùng nguồn `GetDailyFlash.topServices`, R-15-07-19): xếp theo SỐ TIỀN (không theo số lượng) của NĂM dịch vụ bán thêm lớn nhất.
// Loại các giao dịch mang mã gán ROOM_DAY, EAL_IN, EAL_OUT (tiền phòng), ROOM_HOUR (thuê giờ) và CANCEL_FEE (phí huỷ không phải dịch vụ bán) — nên KHÔNG bao giờ có «Tiền phòng đêm» ở đây; dịch vụ tổng ≤ 0 không vào; ít hơn năm thì hiện đúng số có.
// Mỗi dịch vụ một hàng: tên (dài thì cắt «…», rê chuột ra đủ) · số tiền · thanh so với dịch vụ cao nhất. BỎ cột «%» (mẫu số chưa có luật trong spec). KHÔNG hiện mã dịch vụ trên màn (mã kỹ thuật). Khối tiền: chỉ vai trò có quyền Doanh thu (D3) — trang không vẽ khối khi thiếu quyền.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { DashPhase, OperationsReportTopServiceDTO } from './operations-dashboard.model';
import { percentOf } from './operations-dashboard.util';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';

interface TopRow { id: number; name: string; total: string; bar: number; }

@Component({
  selector: 'ops-dash-top-services',
  standalone: true,
  imports: [SharedModule, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-top-services.component.scss',
  template: `
    <ops-dash-card title="operations-report.dashboard.top.title" icon="sell" [phase]="phase()" [empty]="rows().length === 0" emptyIcon="sell" emptyKey="operations-report.flash.topEmpty" [skeletonRows]="5" (retry)="retry.emit()">
      @if (phase() === 'ready') {
        <span card-action class="g-text--xs g-text--muted" [matTooltip]="subtitle()">{{ 'operations-report.dashboard.compact.topKind' | translate }}</span>
      }
      @if (phase() === 'ready' && rows().length) {
        <ol class="opsd-top g-m-0">
          @for (r of rows(); track r.id) {
            <li class="opsd-top__row">
              <span class="opsd-top__line">
                <span class="g-flex-1 g-text--sm g-text--truncate g-text--strong" [attr.title]="r.name">{{ r.name }}</span>
                <span class="g-num g-text--sm">{{ r.total }} <span class="g-text--xs g-text--muted">{{ 'operations-report.dashboard.unit.money' | translate }}</span></span>
              </span>
              <mat-progress-bar mode="determinate" [value]="r.bar" [attr.aria-label]="r.name" />
            </li>
          }
        </ol>
      }
    </ops-dash-card>
  `,
})
export class OpsDashTopServicesComponent {
  readonly services = input<OperationsReportTopServiceDTO[] | null>(null);
  /** Ngày xem (yyyy-MM-dd). */
  readonly date = input<string | null>(null);
  readonly phase = input<DashPhase>('ready');
  readonly retry = output<void>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly subtitle = computed(() => {
    const f = this.fmt();
    const day = this.date();
    return day ? this.translate.instant('operations-report.dashboard.top.subtitleDay', { day: f.dmy(day) }) : '';
  });

  protected readonly rows = computed<TopRow[]>(() => {
    const list = (this.services() ?? []).filter((s) => s.total > 0);
    const f = this.fmt();
    const top = Math.max(0, ...list.map((s) => s.total));
    return list.map((s) => ({ id: s.serviceId, name: s.name, total: f.num(s.total), bar: Math.max(0, Math.min(100, percentOf(s.total, top) ?? 0)) }));
  });
}
