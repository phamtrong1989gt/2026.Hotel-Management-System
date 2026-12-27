// parts/ops-dash-room-tiles.component.ts — KHỐI «Tình trạng phòng» dạng BẢNG SỐ của Dashboard gói một màn (TẠI THỜI ĐIỂM XEM — không theo Ngày xem): tám ô số trong lưới bốn cột.
// Hàng trên = bốn trạng thái loại trừ nhau, cộng lại bằng tổng: Đang ở · Sắp trả · Đã đặt · Trống. Hàng dưới: Tổng phòng khả dụng · Hỏng (ngoài tổng) · Bẩn · Đang dọn (đếm theo buồng phòng).
// Câu «Đếm theo Sơ đồ phòng (khác Due in / Due out …)» là gợi ý của ô Tổng (không chiếm một dòng). Số, nhãn và gợi ý từng ô giữ nguyên khối đang có (`roomMix` của GetOverview — R-15-10-37; nhãn = nhãn Sơ đồ phòng). «Xem sơ đồ phòng» là liên kết ở tiêu đề thẻ, chỉ khi vai trò mở được.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { DashPhase, OverviewRoomMixDTO } from './operations-dashboard.model';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';
import type { DashLink } from './ops-dash-compact.model';
import { displayPalette } from '../../../shared/room-tones';

const P = 'operations-report.dashboard.mix';

/** Trạng thái hiển thị của Sơ đồ phòng ứng với từng ô — chấm màu lấy CÙNG bảng (K4-6, A-237 mục 7). */
const MIX_DISPLAY = { outOfOrder: 0, dueOut: 1, occupied: 2, reserved: 3, dirty: 4, cleaning: 5 } as const;
const dot = (display: number): string => `rp-tone--${displayPalette(display)}`;

interface RoomCell { id: string; label: string; value: string; tip: string; dot: string; }

@Component({
  selector: 'ops-dash-room-tiles',
  standalone: true,
  imports: [SharedModule, RouterLink, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-room-tiles.component.scss',
  template: `
    <ops-dash-card title="operations-report.dashboard.mix.title" icon="bed" basis="operations-report.dashboard.basis.current" [phase]="phase()" [empty]="isEmpty()" emptyIcon="bed"
      emptyKey="operations-report.dashboard.mix.empty" [skeletonRows]="4" (retry)="retry.emit()">
      @if (phase() === 'ready' && !isEmpty() && link(); as l) {
        <a card-action class="g-link-bare g-cluster g-text--sm g-text--primary opsc-mix__open" [routerLink]="l.commands" [queryParams]="l.query ?? null" [attr.aria-label]="'operations-report.dashboard.mix.open' | translate">
          <span>{{ 'operations-report.dashboard.compact.mixOpen' | translate }}</span><mat-icon class="g-icon-baseline" aria-hidden="true">chevron_right</mat-icon>
        </a>
      }
      @if (phase() === 'ready' && cells().length) {
        <ul class="g-grid-4 opsc-mix g-m-0">
          @for (c of cells(); track c.id) {
            <li class="opsc-mix__cell" [matTooltip]="c.tip">
              <span class="g-stat-value g-stat-value--sm">{{ c.value }}</span>
              <span class="opsc-mix__name g-text--sm">
                @if (c.dot) { <span class="opsc-dot" [ngClass]="c.dot" aria-hidden="true"></span> }
                <span class="g-text--truncate">{{ c.label }}</span>
              </span>
            </li>
          }
        </ul>
      }
    </ops-dash-card>
  `,
})
export class OpsDashRoomTilesComponent {
  readonly mix = input<OverviewRoomMixDTO | null>(null);
  readonly phase = input<DashPhase>('ready');
  /** Sơ đồ phòng — có ⇒ hiện liên kết «Xem sơ đồ phòng». */
  readonly link = input<DashLink | null>(null);
  readonly retry = output<void>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly isEmpty = computed(() => {
    const m = this.mix();
    return !m || (m.total === 0 && m.outOfOrder === 0);
  });

  protected readonly cells = computed<RoomCell[]>(() => {
    const m = this.mix();
    if (!m) return [];
    const f = this.fmt();
    const t = (key: string): string => this.translate.instant(key);
    const status = (id: 'occupied' | 'dueOut' | 'reserved' | 'outOfOrder'): RoomCell =>
      ({ id, label: t(`${P}.${id}`), value: f.num(m[id]), tip: t(`${P}.tip.${id}`), dot: dot(MIX_DISPLAY[id]) });
    const housekeeping = (id: 'dirty' | 'cleaning'): RoomCell => ({ id, label: t(`${P}.${id}`), value: f.num(m[id]), tip: t(`${P}.housekeeping`), dot: dot(MIX_DISPLAY[id]) });
    // «Trống» gồm cả phòng bẩn / đang dọn ⇒ chấm trung tính, không mượn màu «Trống sạch».
    const vacant: RoomCell = { id: 'vacant', label: t(`${P}.vacant`), value: f.num(m.vacant), tip: t(`${P}.tip.vacant`), dot: 'opsc-dot--neutral' };
    return [
      status('occupied'), status('dueOut'), status('reserved'), vacant,
      { id: 'total', label: t('operations-report.dashboard.compact.mixTotal'), value: f.num(m.total), tip: t(`${P}.note`), dot: '' },
      status('outOfOrder'), housekeeping('dirty'), housekeeping('cleaning'),
    ];
  });
}
