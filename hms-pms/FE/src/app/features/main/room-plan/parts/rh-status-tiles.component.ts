// parts/rh-status-tiles.component.ts — NĂM Ô TRẠNG THÁI buồng phòng, chạm một lần là chọn (thứ tự Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền, R-05-03-14).
// Tông + icon trùng ô phòng và hộp Chi tiết phòng; ô ĐANG LƯU Ở MÁY CHỦ ghi «đang hiện» (cùng chữ menu của sơ đồ); ô đang chọn có viền, nền và dấu tích (không chỉ màu) + `aria-pressed`. Chỉ Input / Output.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { displayTone } from '../room-plan.util';
import { HK_DISPLAY_BASE, HK_NAME_KEYS, HK_VALUES } from './room-plan-hk.util';
import { displayPalette } from './room-plan-tones';

@Component({
  selector: 'app-rh-status-tiles',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="rh-tiles" role="group" [attr.aria-label]="'room-plan.hk.dialog.status' | translate">
      @for (t of tiles; track t.value) {
        @let on = value() === t.value;
        <button type="button" [class]="'g-card g-card--compact g-card--pick rh-tile rp-tone--' + t.tone" [class.is-selected]="on" [attr.aria-pressed]="on" [disabled]="disabled()" (click)="pick.emit(t.value)">
          <span class="rh-tile__dot"><mat-icon aria-hidden="true">{{ t.icon }}</mat-icon></span>
          <span class="rh-tile__name">{{ t.key | translate }}</span>
          <span class="rh-tile__now">@if (current() === t.value) { {{ 'room-plan.hk.current' | translate }} } @else { &nbsp; }</span>
          @if (on) { <span class="rh-tile__tick"><mat-icon aria-hidden="true">check</mat-icon></span> }
        </button>
      }
    </div>
  `,
  styleUrl: './rh-status-tiles.component.scss',
})
export class RhStatusTilesComponent {
  /** Giá trị đang chọn (0..4). */
  readonly value = input.required<number>();
  /** Giá trị đang lưu ở máy chủ. */
  readonly current = input.required<number>();
  readonly disabled = input(false);
  readonly pick = output<number>();

  readonly tiles = HK_VALUES.map((value) => ({
    value, key: `room-plan.tile.${HK_NAME_KEYS[value]}`, icon: displayTone(HK_DISPLAY_BASE + value).icon, tone: displayPalette(HK_DISPLAY_BASE + value),
  }));
}
