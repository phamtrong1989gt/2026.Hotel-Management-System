// parts/rsv-sample-bar.component.ts — THANH DEV MỎNG của bản mẫu: nhãn «Bản mẫu» + chọn khung nhìn + chọn ca + «Đặt lại ca». CHỈ bản mẫu có (xoá khi dev «chốt UI»; không đi theo parts khi chuyển sang màn thật).
// Chữ cứng tiếng Việt có chủ đích: công cụ của dev, không phải giao diện sản phẩm. `?bar=0` ẩn thanh (chụp ảnh đo đúng chiều cao).
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { SAMPLE_STATES, SAMPLE_VIEWS } from '../reservation-sample.nav';
import type { SampleNav, SampleView } from '../reservation-sample.nav';

@Component({
  selector: 'app-rsv-sample-bar',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    @if (nav().bar) {
      <div class="rsbar" role="group" aria-label="Bản mẫu">
        <span class="g-badge g-badge--warn"><mat-icon aria-hidden="true">science</mat-icon>Bản mẫu</span>
        <g-button type="outlined" color="neutral" size="sm" shape="pill" icon="expand_more" iconPosition="end" [matMenuTriggerFor]="viewMenu">Màn: {{ viewLabel }}</g-button>
        <mat-menu #viewMenu="matMenu" class="g-action-menu">
          @for (v of views; track v.id) { <button mat-menu-item type="button" (click)="nav().go(v.id, first(v.id))"><span>{{ v.label }}</span></button> }
        </mat-menu>
        <g-button type="outlined" color="neutral" size="sm" shape="pill" icon="expand_more" iconPosition="end" [matMenuTriggerFor]="stateMenu">Ca: {{ stateLabel }}</g-button>
        <mat-menu #stateMenu="matMenu" class="g-action-menu">
          @for (s of states; track s.id) { <button mat-menu-item type="button" (click)="nav().go(nav().view, s.id)"><span>{{ s.label }}</span></button> }
        </mat-menu>
        <g-button type="text" color="neutral" size="sm" shape="pill" icon="restart_alt" (click)="nav().reset()">Đặt lại ca</g-button>
      </div>
    }
  `,
  styles: [`
    :host { display: block; flex: 0 0 auto; }
    .rsbar { display: flex; flex-wrap: wrap; align-items: center; gap: var(--g-space-2); padding: var(--g-space-1) var(--g-space-3);
      border-block-start: 1px dashed var(--g-color-outline-variant); background: var(--g-color-surface-container-low); }
  `],
})
export class RsvSampleBarComponent {
  readonly nav = input.required<SampleNav>();
  readonly views = SAMPLE_VIEWS;
  get states(): readonly { id: string; label: string }[] { return SAMPLE_STATES[this.nav().view]; }
  get viewLabel(): string { return this.views.find((v) => v.id === this.nav().view)?.label ?? ''; }
  get stateLabel(): string { return this.states.find((s) => s.id === this.nav().state)?.label ?? ''; }
  first(view: SampleView): string { return SAMPLE_STATES[view][0].id; }
}
