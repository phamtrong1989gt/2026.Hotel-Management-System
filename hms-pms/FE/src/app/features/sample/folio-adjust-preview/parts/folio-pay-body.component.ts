// parts/folio-pay-body.component.ts — THÂN hộp «Thanh toán · Đặt cọc · Hoàn tiền» (form-dialog create-only, dialog-lg 720; ui-design.md v2.5.8). Thân THUẦN: Input / Output, KHÔNG gọi API.
// Quy tắc dev «Folio đang chọn là nơi ghi»: bỏ ô «Folio đích» + «Trang» (dải ngữ cảnh chỉ đọc). Giảm input: SỐ TIỀN điền sẵn = số còn nợ (Thanh toán) / số đang thừa (Hoàn tiền), Đặt cọc để trống;
// PHƯƠNG THỨC mặc định = dùng gần nhất trong phiên (chỉ FE) và ẨN thành chữ khi chỉ có một; «Mã tham chiếu · Ghi chú» thu gọn. Nút «Tính số dư về 0» chỉ hiện khi số tiền KHÁC số điền sẵn (nút «điền lại»).
// Số dư «hiện tại / sau khi ghi» là phép cộng trừ đơn giản của hộp thật (không phải toán thuế phí) — giữ như hiện trạng. Bản mẫu: dev «chốt UI» ⇒ `git mv` sang `features/main/folio/payment/parts/`.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import type { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import { balanceState, folioMoney } from '../../../main/folio/folio.util';
import { FolioContextStripComponent } from './folio-context-strip.component';
import type { FolioMethodOption, FolioWriteCtx } from './folio-write.model';

@Component({
  selector: 'app-folio-pay-body',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, FolioContextStripComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-pay-body.component.html',
  styleUrl: './folio-pay-body.component.scss',
})
export class FolioPayBodyComponent {
  private readonly translate = inject(TranslateService);
  readonly phase = input<'ready' | 'error'>('ready');
  /** 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền. */
  readonly kind = input<0 | 1 | 2>(0);
  readonly ctx = input.required<FolioWriteCtx>();
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly methods = input<FolioMethodOption[]>([]);
  /** Số dư bill hiện tại: + = khách còn nợ, − = đang thừa (máy chủ trả; FE chỉ định dạng). */
  readonly balance = input(0);
  /** Số tiền điền sẵn khi mở (null = để trống) — nút «Tính số dư về 0» chỉ hiện khi số đang nhập khác số này. */
  readonly prefill = input<number | null>(null);
  readonly moreOpen = input(false);
  /** Lần ghi vừa xong («Lưu và thêm mới»): báo đã ghi bao nhiêu, số dư còn lại. */
  readonly done = input<{ amount: string; balance: number } | null>(null);
  readonly moreChange = output<boolean>();
  /** «Tính số dư về 0» / «điền lại»: đưa số tiền về số điền sẵn. */
  readonly refill = output<void>();
  readonly retry = output<void>();

  /** Số dư bằng chữ: «Còn nợ 100.000» · «Thừa 300.000» · «Đã đủ». */
  balanceWords(v: number): string {
    const word = this.translate.instant(`folio.list.chip.${balanceState(v)}`);
    return v === 0 ? word : `${word} ${folioMoney(Math.abs(v))}`;
  }

  /** Số tiền đang nhập (số; rỗng = 0). */
  get amount(): number { const v = this.form().get('amount')?.value; return v === null || v === '' || v === undefined ? 0 : Number(v); }

  /** Số dư sau khi ghi: Thanh toán / Đặt cọc làm nợ GIẢM; Hoàn tiền làm số thừa GIẢM (số dư tăng về 0). */
  get after(): number { return this.kind() === 2 ? this.balance() + this.amount : this.balance() - this.amount; }

  /** Nút «Tính số dư về 0» (điền lại): chỉ khi có số điền sẵn và người dùng đã đổi khỏi số đó. */
  get showRefill(): boolean { const p = this.prefill(); return p !== null && this.amount !== p; }

  /** Chỉ MỘT phương thức ⇒ ô ẩn, hiện chữ. */
  readonly oneMethod = computed(() => (this.methods().length === 1 ? this.methods()[0] : null));
}
