// parts/ops-dash-status-band.component.ts — NHÃN TRẠNG THÁI SỐ LIỆU ở cuối hàng lọc (dev 2026-12-16: dải cam «Tạm tính» chiếm chỗ — chọn nhãn nhỏ thay dải).
// Trả lời «số này đã chốt hay còn tạm tính»: một nhãn + «Số liệu lúc …». Câu giải thích và lý do nằm ở chú giải khi rê chuột / đưa con trỏ tới nhãn. Ngày xem đã có ở ô lọc, ngày hệ thống đã có ở đầu trang.
// MÀU THEO NGHĨA: Đã chốt = xanh · Tạm tính = trung tính · CAM chỉ khi bất thường (`statusBandView`): «Chưa có số chốt» · chưa cấu hình tiền phòng theo ngày · ngày hệ thống trễ từ 2 ngày ·
// chưa ghi tiền phòng của một ngày KHÁC ngày hệ thống (ngày hệ thống chưa ghi là bình thường và đã có hàng ở «Cần chú ý»). Lý do về tiền chỉ nói khi vai trò THẤY tiền (D3).
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { dataStateView } from '../operations-report.util';
import type { DashPhase, OperationsReportDashboardDTO } from './operations-dashboard.model';
import { StatusBandView, statusBandView } from './operations-dashboard.util';
import { injectDashFmt } from './ops-dash-fmt';

@Component({
  selector: 'ops-dash-status-band',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="g-cluster g-text--xs g-text--muted" role="status" [attr.aria-busy]="phase() === 'loading' || phase() === 'pending'">
      <!-- «pending»: đang nạp nhưng chưa quá ngưỡng trễ — chưa vẽ gì (không nháy). -->
      @switch (phase()) {
        @case ('loading') { <span>{{ 'operations-report.dashboard.band.loading' | translate }}</span> }
        @case ('error') {
          <span class="g-badge g-badge--error">{{ 'operations-report.dashboard.band.failed' | translate }}</span>
          <g-button size="sm" type="text" color="neutral" icon="refresh" (click)="retry.emit()">{{ 'operations-report.retry' | translate }}</g-button>
        }
        @case ('ready') {
          @if (dashboard(); as d) {
            <span class="g-badge opsd-state" [class.g-badge--success]="level() === 'ok'" [class.g-badge--warn]="level() === 'warn'" role="note" tabindex="0"
              [matTooltip]="detail()" matTooltipClass="g-tooltip--multiline" [attr.aria-label]="(labelKey() | translate) + '. ' + detail()">
              <mat-icon>{{ icon() }}</mat-icon>
              {{ labelKey() | translate }}
            </span>
            <span>{{ 'operations-report.dataAtLine' | translate: { at: (d.dataAt | date: 'dd/MM/yyyy HH:mm') } }}</span>
          }
        }
      }
    </div>
  `,
  styles: `
    :host { display: block; margin-inline-start: auto; }
    .opsd-state { cursor: help; }
  `,
})
export class OpsDashStatusBandComponent {
  /** GetDashboard của Ngày xem; null khi đang nạp / lỗi. */
  readonly dashboard = input<OperationsReportDashboardDTO | null>(null);
  readonly phase = input<DashPhase>('ready');
  /** Số ngày ngày hệ thống trễ so với ngày thực tế (NightAudit/CurrentDate.lagDays — nguồn Gói B); null = không biết ⇒ dải không nói chuyện đóng ngày. */
  readonly lagDays = input<number | null>(null);
  /** Vai trò CÓ quyền Doanh thu: false ⇒ không nói chuyện tiền ở lý do (D3). */
  readonly showMoney = input(true);
  /** Khách sạn đã có số liệu; false ⇒ «Chưa có số liệu» thay cho «Tạm tính» của ngày hệ thống. */
  readonly hasData = input(true);
  readonly retry = output<void>();

  protected readonly fmt = injectDashFmt();
  protected readonly state = computed(() => dataStateView(this.dashboard()?.dataState));

  /** Nội dung nhãn khi đã có phản hồi (luật ở `statusBandView`); đang nạp / lỗi ⇒ null. */
  private readonly view = computed<StatusBandView | null>(() => {
    const d = this.dashboard();
    return d && this.phase() === 'ready' ? statusBandView(d, { hasData: this.hasData(), showMoney: this.showMoney(), lagDays: this.lagDays() }, this.fmt()) : null;
  });
  /** Lý do cam (mỗi lý do một dòng): chỉ khi có thật. */
  protected readonly reasons = computed(() => this.view()?.reasons ?? []);
  protected readonly noData = computed(() => this.view()?.noData ?? false);
  private readonly translate = inject(TranslateService);
  /** Chữ trên nhãn: khách sạn mới chưa có số liệu ⇒ «Chưa có số liệu», còn lại là trạng thái chốt của Ngày xem. */
  protected readonly labelKey = computed(() => (this.noData() ? 'operations-report.dashboard.band.noData' : this.state().key));
  /** Chú giải của nhãn: câu giải thích rồi mỗi lý do một dòng. */
  protected readonly detail = computed(() => {
    this.fmt();   // đổi ngôn ngữ thì dịch lại
    const d = this.dashboard();
    const note = this.noData() ? this.translate.instant('operations-report.dashboard.band.noDataNote') : d?.stateNote;
    return [note, ...this.reasons().map((r) => this.translate.instant(r.key, r.params))].filter(Boolean).join('\n');
  });

  /** Mức màu: Đã chốt ⇒ xanh · «Chưa có số chốt» hoặc có lý do cam ⇒ cam · «Tạm tính» thường ⇒ trung tính (không class mức) · lỗi ⇒ đỏ · đang nạp ⇒ trung tính. */
  protected readonly level = computed<'ok' | 'warn' | 'error' | null>(() => (this.phase() === 'error' ? 'error' : this.view()?.level ?? null));
  protected readonly icon = computed(() => {
    switch (this.level()) {
      case 'ok': return 'verified';
      case 'warn': return 'warning';
      case 'error': return 'error';
      default: return this.phase() === 'loading' ? 'hourglass_empty' : this.noData() ? 'inbox' : 'schedule';
    }
  });
}
