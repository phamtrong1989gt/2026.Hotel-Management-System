// parts/folio-write-shell.component.ts — KHUÔN MỘT HỘP GHI dùng chung (đợt 1, dev 2026-12-10 «1a, 2b»): đầu hộp «tiêu đề · Đơn … · Ghi vào … › Trang n» (chỉ đọc, không còn ô Folio đích / Trang) →
// bị chặn = MỘT câu + «Đóng» → thân (chiếu vào, lưới 4 phần) → MỘT dải «Số dư bill · Sau khi ghi» → chân «Đóng · [Lưu và thêm mới] · nút gọi đúng tên việc».
// `display: contents` ⇒ header / content / footer vẫn là con của mặt hộp (thân cuộn, đầu và chân đứng yên như hộp lõi). Chỉ Input / Output.
import { ChangeDetectionStrategy, Component, booleanAttribute, computed, inject, input, output } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { balanceState, folioMoney } from '../../../main/folio/folio.util';
import type { FolioDebtBill, FolioWriteCtx } from './folio-write.model';

@Component({
  selector: 'app-folio-write-shell',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-write-shell.component.html',
  styleUrl: './folio-write-shell.component.scss',
})
export class FolioWriteShellComponent {
  private readonly translate = inject(TranslateService);

  readonly data = input<unknown>();
  readonly title = input.required<string>();
  readonly icon = input.required<string>();
  readonly closeFn = input.required<() => void>();
  readonly canClose = input<(() => boolean | Promise<boolean>) | undefined>(undefined);
  readonly bookingRef = input('BK-2026-00018');
  /** Nơi ghi = Folio + bill người dùng đang đứng (hoặc bill còn nợ được tự chọn). */
  readonly ctx = input.required<FolioWriteCtx>();
  readonly phase = input<'ready' | 'loading' | 'error'>('ready');
  /** Hộp bị chặn: MỘT câu, chỉ còn «Đóng». */
  readonly blocked = input<string | null>(null);
  /** Câu «Đã ghi …» sau «Lưu và thêm mới». */
  readonly done = input<string | null>(null);
  /** Số dư của bill đang ghi (+ còn nợ, − thừa); null ⇒ không vẽ dải. */
  readonly balance = input<number | null>(null);
  readonly after = input<number | null>(null);
  /** Chỉ Đền bù / Thu thay: chỗ đang đứng không nợ nên đã tự chọn bill còn nợ — danh sách bill để «Đổi». null ⇒ không vẽ dòng. */
  readonly autoBills = input<FolioDebtBill[] | null>(null);
  readonly form = input.required<FormGroup>();
  readonly saveApi = input.required<() => unknown>();
  readonly saveLabel = input.required<string>();
  readonly saveIcon = input('check');
  /** Có «Lưu và thêm mới» (Thêm dịch vụ · Thanh toán / Đặt cọc / Hoàn tiền / Công nợ — như màn thật). */
  readonly saveNew = input(false, { transform: booleanAttribute });
  readonly loading = input(false);
  readonly afterResetForNext = input<(() => void) | undefined>(undefined);
  readonly footerClose = input.required<(result?: unknown) => void>();

  readonly retry = output<void>();
  readonly pickBill = output<FolioDebtBill>();

  /** «P.103 › Folio 10 › Trang 1» — cùng định dạng với tiêu đề panel của màn Folio. */
  readonly path = computed(() => [...this.ctx().folioLabel.split(' · '), this.translate.instant('folio.ctx.page', { n: this.ctx().page })].join(' › '));

  words(value: number | null): string {
    if (value === null) return '—';
    const word = this.translate.instant(`folio.list.chip.${balanceState(value)}`);
    return value === 0 ? word : `${word} ${folioMoney(Math.abs(value))}`;
  }

  billName(bill: FolioDebtBill): string {
    return this.translate.instant('folio.write.billOption', { target: bill.ctx.folioLabel, page: bill.page, balance: folioMoney(bill.balance) });
  }

  isPicked(bill: FolioDebtBill): boolean { return bill.ctx.folioLabel === this.ctx().folioLabel && bill.page === this.ctx().page; }
}
