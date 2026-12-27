// parts/ops-dash-kpi-tiles.component.ts — HÀNG Ô CHỈ SỐ GỌN của Dashboard gói một màn: Công suất · ADR · RevPAR · Tổng doanh thu (doc-v3 `cards/cards-stat-ribbon`; ô bấm được theo `cards/cards-a11y-clickable`).
// Cùng số, cùng luật với hàng ô đang có (`buildKpis` của module — so ngày trước D2, ẩn khối tiền D3); chỉ đổi TRÌNH BÀY cho vừa một màn:
//   · «n trên N phòng» đứng cạnh số lớn;
//   · dưới số còn tối đa hai dòng (ngày liền trước · lũy kế tháng), mỗi dòng «nhãn | số» — số căn phải và KHÔNG bao giờ bị cắt, nhãn dài thì cắt «…» (rê chuột ra đủ câu);
//   · ghi chú mẫu số (phòng khoá / số chốt) vào chú giải ⓘ cạnh nhãn ô;
//   · không còn hàng «Xem chi tiết»: CẢ Ô là nút mở hộp chi tiết (R-15-10-47; chỉ khi vai trò mở được báo cáo doanh thu).
// Khối thuần Input / Output.
import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type {
  KpiCell, KpiId, KpiLine, OperationsReportDashboardDTO, OperationsReportDashboardPreviousDTO, OperationsReportDashboardRevenueDTO,
} from './operations-dashboard.model';
import { buildKpis } from './operations-dashboard.util';
import { injectDashFmt } from './ops-dash-fmt';
import type { DashLink } from './ops-dash-compact.model';

/** Khoá của dòng «n trên N phòng» (đưa lên cạnh số lớn). */
const SOLD_OF = 'operations-report.dashboard.soldOf';

/** Một dòng «nhãn | số» dưới số lớn. */
interface KpiRow { label: string; value: string; full: string; tone: '' | 'warn' | 'error'; muted: boolean; }

/** Một ô đã xếp cho bản gọn. */
interface KpiTile {
  cell: KpiCell;
  /** Chữ nhỏ cạnh số lớn (đã dịch). */
  aside: string;
  rows: KpiRow[];
  /** Chú giải ⓘ đã dịch: công thức + ghi chú mẫu số, mỗi ý một dòng. */
  help: string;
  link: DashLink | null;
}

@Component({
  selector: 'ops-dash-kpi-tiles',
  standalone: true,
  imports: [SharedModule, NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-kpi-tiles.component.scss',
  template: `
    <div [ngClass]="tiles().length === 4 ? 'g-grid-4' : 'g-grid-2'" role="group" [attr.aria-label]="'operations-report.dashboard.metrics' | translate" [attr.aria-busy]="loading()">
      @for (t of tiles(); track t.cell.id) {
        @if (t.link) {
          <button type="button" class="g-link-bare opsc-kpi__link" aria-haspopup="dialog" [attr.aria-description]="t.help || null" (click)="detail.emit(t.cell.id)">
            <ng-container [ngTemplateOutlet]="card" [ngTemplateOutletContext]="{ $implicit: t, linked: true }" />
          </button>
        } @else {
          <ng-container [ngTemplateOutlet]="card" [ngTemplateOutletContext]="{ $implicit: t, linked: false }" />
        }
      }
    </div>
    <ng-template #card let-t let-linked="linked">
      <mat-card appearance="outlined" class="card-stat card-stat--ribbon opsc-kpi" [class.is-hoverable]="linked">
        <div class="card-stat__ribbon card-stat__ribbon--primary opsc-kpi__ribbon">
          <mat-icon aria-hidden="true">{{ t.cell.icon }}</mat-icon> {{ t.cell.labelKey | translate }}
          @if (t.help) {
            <mat-icon class="opsc-kpi__help" [attr.role]="linked ? null : 'img'" [attr.tabindex]="linked ? null : 0" [attr.aria-hidden]="linked" [attr.aria-label]="linked ? null : t.help" [matTooltip]="t.help" matTooltipClass="g-tooltip--multiline">help_outline</mat-icon>
          }
          @if (linked) { <mat-icon class="opsc-kpi__go" aria-hidden="true">chevron_right</mat-icon> }
        </div>
        <div class="card-stat__body opsc-kpi__body">
          <p class="card-stat__value g-cluster g-cluster--baseline opsc-kpi__value">
            <span>{{ t.cell.value }}</span>
            @if (t.cell.unit) { <span class="g-text--sm g-text--muted">{{ unitText(t.cell) }}</span> }
            @if (t.aside) { <span class="g-text--sm g-text--muted opsc-kpi__aside">{{ t.aside }}</span> }
          </p>
          @if (t.cell.progress !== null) {
            <mat-progress-bar mode="determinate" [value]="t.cell.progress" [attr.aria-label]="t.cell.labelKey | translate" />
          }
          @if (t.cell.delta; as dl) {
            <p class="card-stat__label opsc-kpi__delta" [matTooltip]="deltaHint(t.cell, dl.dir) | translate">
              <mat-icon class="g-icon-baseline" aria-hidden="true">{{ dl.dir === 'up' ? 'trending_up' : dl.dir === 'down' ? 'trending_down' : dl.dir === 'flat' ? 'trending_flat' : 'remove' }}</mat-icon>
              <span class="g-text--truncate" [class.g-text--muted]="dl.dir === 'na'">{{ dl.key | translate: dl.params }}</span>
            </p>
          }
          @for (r of t.rows; track $index) {
            <p class="card-stat__label opsc-kpi__row" [class.g-text--warn]="r.tone === 'warn'" [class.g-text--error]="r.tone === 'error'" [attr.title]="r.full">
              <span class="g-flex-1 g-text--truncate" [class.g-text--muted]="r.muted">{{ r.label }}</span>
              @if (r.value) { <span class="g-num opsc-kpi__num">{{ r.value }}</span> }
            </p>
          }
          @if (t.cell.failed) {
            <div><g-button size="sm" type="text" icon="refresh" (click)="retry.emit(t.cell.id)">{{ 'operations-report.retry' | translate }}</g-button></div>
          }
        </div>
      </mat-card>
    </ng-template>
  `,
})
export class OpsDashKpiTilesComponent {
  readonly dashboard = input<OperationsReportDashboardDTO | null>(null);
  readonly dashboardFailed = input(false);
  readonly previous = input<OperationsReportDashboardPreviousDTO | null>(null);
  readonly revenue = input<OperationsReportDashboardRevenueDTO | null>(null);
  /** Đang nạp lần đầu: vẽ đủ ô, số «—». */
  readonly loading = input(false);
  /** Ngày hệ thống D (chọn chữ «Hôm qua» hay «Ngày liền trước dd/MM»). */
  readonly systemDate = input<string | null>(null);
  /** Vai trò CÓ quyền Doanh thu (D3): false ⇒ hai ô (Công suất · Phòng trống đêm mai). */
  readonly showMoney = input(true);
  /** Khách sạn đã có số liệu: false ⇒ không so ngày trước. */
  readonly hasData = input(true);
  /** Báo cáo đầy đủ của từng ô (mở từ hộp chi tiết); ô không có đích (thiếu quyền, đang nạp, lỗi) thì không bấm được. */
  readonly links = input<Partial<Record<KpiId, DashLink>>>({});
  /** Bấm một ô: trang mở hộp chi tiết. */
  readonly detail = output<KpiId>();
  /** «Thử lại» của ô lỗi (id ô). */
  readonly retry = output<KpiId>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly tiles = computed<KpiTile[]>(() => {
    const f = this.fmt();
    const links = this.links();
    const live = !this.loading();
    const t = (key: string, params?: Record<string, string>): string => this.translate.instant(key, params);
    /** Tách câu «nhãn {{value}}» thành nhãn và số (số căn phải, không bị cắt); câu không có số thì cả câu là nhãn. */
    const row = (line: KpiLine, muted: boolean): KpiRow => {
      const full = t(line.key, line.params);
      const value = line.params?.['value'] ?? '';
      const label = value ? t(line.key, { ...line.params, value: '' }).trim().replace(/:$/, '') : full;
      return { label, value, full, tone: line.tone ?? '', muted };
    };
    return buildKpis({
      dashboard: this.dashboard(), dashboardFailed: this.dashboardFailed(), previous: this.previous(), revenue: this.revenue(), revenueFailed: this.dashboardFailed(), loading: this.loading(),
      systemDate: this.systemDate(), showMoney: this.showMoney(), hasData: this.hasData(), moneyUnit: t('operations-report.dashboard.unit.money'),
    }, f).map((cell) => {
      const soldOf = cell.lines.find((l) => l.key === SOLD_OF) ?? null;
      const notes = cell.lines.filter((l) => l.small && !l.tone);
      const rest = cell.lines.filter((l) => l !== soldOf && !notes.includes(l));
      return {
        cell,
        aside: soldOf ? t(soldOf.key, soldOf.params) : '',
        rows: [...(cell.prevRef ? [row(cell.prevRef, true)] : []), ...rest.map((l) => row(l, false))],
        help: [cell.helpKey ? t(cell.helpKey) : '', ...notes.map((n) => t(n.key, n.params))].filter(Boolean).join('\n'),
        link: live && !cell.failed ? links[cell.id] ?? null : null,
      };
    });
  });

  /** Chữ đơn vị cạnh số lớn. */
  protected unitText(c: KpiCell): string {
    if (c.unit === 'money') return this.translate.instant('operations-report.dashboard.unit.money');
    if (c.unit === 'rooms') return this.translate.instant('operations-report.dashboard.unit.rooms');
    return c.unit;
  }

  /** Gợi ý của dòng so ngày trước: điểm % cho Công suất, % cho ô còn lại, «không so được» khi ngày trước ≤ 0. */
  protected deltaHint(c: KpiCell, dir: 'up' | 'down' | 'flat' | 'na'): string {
    if (dir === 'na') return 'operations-report.dashboard.kpi.deltaNaHint';
    return c.id === 'occupancy' ? 'operations-report.dashboard.kpi.vsPreviousPoints' : 'operations-report.dashboard.kpi.vsPrevious';
  }
}
