// parts/folio-compensation-box.component.ts — HỘP «GHI ĐỀN BÙ CHO KHÁCH» (đợt 1; theo màn thật `main/folio/compensation`: phòng bắt buộc, số tiền nguyên đồng ≤ số khách còn nợ của bill, lý do bắt buộc ≤ 500,
// không «Lưu và thêm mới»). Khác màn thật (dev «1a»): bỏ «Folio đích» + «Trang» — ghi vào chỗ đang đứng; chỗ đó không nợ mà bill khác có ⇒ tự chọn bill còn nợ, kèm «Đổi bill».
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { compensationCap } from '../../../main/folio/folio.util';
import { BOX_ROOMS, COMP_CASES, debtTarget, negative } from '../folio-box.sample-data';
import type { BoxCase, CompState } from '../folio-box.sample-data';
import { fakeAmount } from '../folio-write.sample-data';
import type { SampleDialogData } from '../folio-sample.nav';
import { FolioMoneyBlockComponent } from './folio-money-block.component';
import { FolioSampleBarComponent } from './folio-sample-bar.component';
import { FolioWriteBoxBase } from './folio-write-box.base';
import { FolioWriteShellComponent } from './folio-write-shell.component';
import type { FolioAmountRow, FolioDebtBill, FolioWriteCtx } from './folio-write.model';

export interface FolioCompensationBoxData extends SampleDialogData {
  state: CompState;
  ctx?: FolioWriteCtx;
  balance?: number;
  /** Các bill còn nợ của đơn (Màn Folio gom). */
  bills?: FolioDebtBill[];
  rooms?: { id: number; name: string }[];
}

@Component({
  selector: 'app-folio-compensation-box',
  standalone: true,
  imports: [SharedModule, FolioWriteShellComponent, FolioMoneyBlockComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-compensation-box.component.html',
})
export class FolioCompensationBoxComponent extends FolioWriteBoxBase<FolioCompensationBoxData> implements OnInit {
  phase: BoxCase['phase'] = 'ready';
  ctx!: FolioWriteCtx;
  balance = 0;
  autoBills: FolioDebtBill[] | null = null;
  blocked: string | null = null;
  rooms: { id: number; name: string }[] = [];
  amount: FolioAmountRow | null = null;

  ngOnInit(): void { this.boot(this.data.state); }

  private boot(state: CompState): void {
    const c = COMP_CASES[state];
    const target = debtTarget({ ctx: this.data.ctx ?? c.ctx, balance: this.data.balance ?? c.balance, bills: this.data.bills ?? c.bills });
    this.phase = c.phase;
    this.ctx = target.ctx;
    this.balance = target.balance;
    this.autoBills = target.autoBills;
    this.blocked = target.noDebt ? this.translate.instant('folio.write.noDebt.compensation') : null;
    this.rooms = this.data.rooms ?? BOX_ROOMS;
    this.form = this.fb.group({
      amount: [null, [(x: AbstractControl) => this.amountRule(x)]],
      useReservationRoomId: [target.ctx.roomId ?? null, [Validators.required]],
      reason: [null, [Validators.required, Validators.maxLength(500)]],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'folio');
    this.options['amount'].label = this.translate.instant('folio.post.compensation.amount');
    this.form.get('amount')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.recompute());
    if (c.typed) this.typeIn(c.typed);
    this.recompute();
  }

  /** Số tiền: bắt buộc, nguyên đồng dương, không quá số khách còn nợ của bill (lỗi CỦA ô, lõi hiện dưới ô). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const v = control.value;
    if (v === null || v === undefined || v === '') return { required: true };
    const n = Number(v);
    if (!Number.isInteger(n) || n <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    return n > compensationCap(this.balance) ? { cap: { messageKey: 'folio.err.compensationCap', params: { balance: this.money(this.balance) } } } : null;
  }

  private recompute(): void {
    const control = this.form.get('amount')!;
    this.amount = control.valid ? negative(fakeAmount(Number(control.value), 1, null, null, 5, 10, true)) : null;
  }

  get after(): number | null { return this.amount ? this.balance + this.amount.total : null; }

  /** «Đổi bill»: chuyển nơi ghi sang bill còn nợ khác (phòng theo bill nếu chưa ai chọn). */
  pickBill(bill: FolioDebtBill): void {
    this.ctx = bill.ctx;
    this.balance = bill.balance;
    const room = this.form.get('useReservationRoomId')!;
    if (room.pristine) room.setValue(bill.ctx.roomId ?? null);
    this.form.get('amount')!.updateValueAndValidity();
  }

  retry(): void { this.boot('default'); }

  readonly saveApi = () => (this.asking ? null : this.submit());

  private async submit(): Promise<{ status: boolean; message: string; data: object } | null> {
    const action = this.translate.instant('folio.write.action.compensation');
    const room = this.rooms.find((r) => r.id === this.form.get('useReservationRoomId')!.value)?.name ?? '';
    const total = this.amount?.total ?? 0;
    const after = this.after ?? this.balance;
    if (!(await this.confirmWrite(action, `${action} · ${room}`, total, this.ctx))) return null;
    return { status: true, message: this.translate.instant('folio.posted', { balance: this.money(after) }), data: {} };
  }
}
