// write-frame/folio-auto-bill.component.ts — dòng «đã tự chọn bill còn nợ» của KHUÔN HỘP GHI (đợt 1, dev 2026-12-11). Chỉ Input / Output.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

/** Một bill còn nợ chọn được trong menu «Đổi bill»; `label` đã dịch sẵn. */
export interface FolioBillChoice { folioKey: number; page: number; balance: number; label: string }

@Component({
  selector: 'app-folio-auto-bill',
  templateUrl: './folio-auto-bill.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioAutoBillComponent {
  /** Các bill còn nợ của đơn. */
  readonly bills = input.required<readonly FolioBillChoice[]>();
  /** Bill đang ghi. */
  readonly folioKey = input<number | null>(null);
  readonly page = input<number | null>(null);
  readonly pick = output<FolioBillChoice>();
}
