// write-frame/folio-balance-strip.component.ts — dải số dư của KHUÔN HỘP GHI (đợt 1, dev 2026-12-11). Chỉ Input; số dư do hộp đọc từ ngữ cảnh máy chủ.
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { balanceWords } from '../folio.util';

@Component({
  selector: 'app-folio-balance-strip',
  templateUrl: './folio-balance-strip.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioBalanceStripComponent {
  /** Số dư hiện tại của bill đang ghi (+ còn nợ, − thừa). */
  readonly now = input<number | null>(null);
  /** Số dư sau khi ghi; chưa đủ dữ liệu ⇒ null («—»). */
  readonly after = input<number | null>(null);
  /** Câu «Đã ghi …» sau «Lưu và thêm mới». */
  readonly done = input<string | null>(null);

  private readonly translate = inject(TranslateService);

  /** Số dư viết bằng chữ («Còn nợ …», «Thừa …», «Đã cân»); chưa có số ⇒ «—». */
  words(value: number | null): string {
    return value === null ? '—' : balanceWords(value, (key) => this.translate.instant(key));
  }
}
