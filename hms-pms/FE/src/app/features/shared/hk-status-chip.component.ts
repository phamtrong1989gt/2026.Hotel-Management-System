// hk-status-chip.component.ts — ô «Buồng phòng» của danh sách Buồng phòng / Phòng: nhãn trạng thái tô đúng bảng màu của Sơ đồ phòng (K4-6, A-237 mục 7). Ô pill của lõi không có các sắc này nên tự vẽ.
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { housekeepingPalette } from './room-tones';

@Component({
  selector: 'pms-hk-status',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './hk-status-chip.component.scss',
  template: `
    @if (label()) {
      <span class="rp-chip" [ngClass]="tone()" [attr.title]="label()"><mat-icon aria-hidden="true">{{ icon() }}</mat-icon>{{ label() }}</span>
    } @else {
      <span class="g-text--muted">—</span>
    }
  `,
})
export class HkStatusChipComponent {
  readonly status = input<number | null | undefined>(null);
  /** Chữ trạng thái (danh mục `housekeepingStatuses`); trống ⇒ «—». */
  readonly label = input<string | null | undefined>(null);
  readonly icon = input<string | null | undefined>(null);

  protected readonly tone = computed(() => `rp-tone--${housekeepingPalette(this.status())}`);
}
