// parts/folio-discount-box.component.ts — HỘP «GIẢM GIÁ» (đợt 1; theo màn thật `main/folio/discount`: dịch vụ giảm giá bắt buộc, phòng theo dịch vụ, chọn «Theo % · Số tiền» như khối Chiết khấu (dòng 55) — phần trăm chỉ cho dịch vụ giá đã gồm
// thuế phí, lý do bắt buộc ≤ 500 (kiểu % ≤ 450), cảnh báo MỀM khi giảm vượt số nợ). Khác màn thật (dev «1a»): bỏ «Folio đích» + «Trang». Tên «Giảm giá» (thay «Giảm giá toàn đơn») là ĐỀ XUẤT CHỜ DEV.
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { discountExceedsDebt, discountReasonMax } from '../../../main/folio/folio.util';
import { BOX_ROOMS, DISCOUNT_CASES, negative } from '../folio-box.sample-data';
import type { DiscountService, DiscountState } from '../folio-box.sample-data';
import { fakeAmount } from '../folio-write.sample-data';
import type { SampleDialogData } from '../folio-sample.nav';
import { FolioMoneyBlockComponent } from './folio-money-block.component';
import { FolioSampleBarComponent } from './folio-sample-bar.component';
import { FolioWriteBoxBase } from './folio-write-box.base';
import { FolioWriteShellComponent } from './folio-write-shell.component';
import type { FolioAmountRow, FolioWriteCtx } from './folio-write.model';

export interface FolioDiscountBoxData extends SampleDialogData {
  state: DiscountState;
  ctx?: FolioWriteCtx;
  balance?: number;
  rooms?: { id: number; name: string }[];
}

@Component({
  selector: 'app-folio-discount-box',
  standalone: true,
  imports: [SharedModule, FolioWriteShellComponent, FolioMoneyBlockComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-discount-box.component.html',
})
export class FolioDiscountBoxComponent extends FolioWriteBoxBase<FolioDiscountBoxData> implements OnInit {
  ctx!: FolioWriteCtx;
  balance = 0;
  blocked: string | null = null;
  rooms: { id: number; name: string }[] = [];
  services: DiscountService[] = [];
  amount: FolioAmountRow | null = null;
  softWarn = false;
  kinds: { id: boolean; name: string }[] = [];

  ngOnInit(): void {
    const c = DISCOUNT_CASES[this.data.state];
    this.ctx = this.data.ctx ?? c.ctx;
    this.balance = this.data.balance ?? c.balance;
    this.blocked = c.blockedKey ? this.translate.instant(c.blockedKey) : null;
    this.rooms = this.data.rooms ?? BOX_ROOMS;
    this.services = c.services;
    this.form = this.fb.group({
      serviceId: [this.services.length === 1 ? this.services[0].id : null, [Validators.required]],
      useReservationRoomId: [this.ctx.roomId ?? null, [Validators.required]],
      amount: [null, [(x: AbstractControl) => this.valueRule(x, false)]],
      percent: [null, [(x: AbstractControl) => this.valueRule(x, true)]],
      isPercent: [false],
      reason: [null, [Validators.required, (x: AbstractControl) => this.reasonRule(x)]],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'folio');
    this.options['isPercent'].label = '';
    this.kinds = [{ id: true, name: this.translate.instant('folio.write.discountField.byPercent') }, { id: false, name: this.translate.instant('folio.write.discountField.byAmount') }];
    this.syncKind();
    this.form.get('isPercent')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncKind());
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncKind());
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.recompute());
    if (c.typed) this.typeIn(c.typed);
    this.recompute();
  }

  get selected(): DiscountService | null { return this.services.find((s) => s.id === this.form.get('serviceId')!.value) ?? null; }
  get isPercent(): boolean { return this.form.get('isPercent')!.value === true; }
  get percentLocked(): boolean { return !!this.selected && !this.selected.isNET; }

  /** Kiểu kia khoá và xoá giá trị; dịch vụ giá chưa gồm thuế phí ⇒ chỉ giảm theo số tiền. */
  private syncKind(): void {
    const toggle = this.form.get('isPercent')!;
    if (this.percentLocked) { toggle.setValue(false, { emitEvent: false }); toggle.disable({ emitEvent: false }); }
    else if (toggle.disabled) toggle.enable({ emitEvent: false });
    const [on, off] = this.isPercent ? ['percent', 'amount'] : ['amount', 'percent'];
    this.form.get(off)!.setValue(null, { emitEvent: false });
    this.form.get(off)!.disable({ emitEvent: false });
    this.form.get(on)!.enable({ emitEvent: false });
    this.form.get('reason')!.updateValueAndValidity({ emitEvent: false });
    this.recompute();
  }

  private valueRule(control: AbstractControl, percent: boolean): { [key: string]: unknown } | null {
    const v = control.value;
    if (v === null || v === undefined || v === '') return { required: true };
    const n = Number(v);
    if (percent) return n > 0 && n <= 100 ? null : { percent: { messageKey: 'folio.err.percent' } };
    return Number.isInteger(n) && n > 0 ? null : { amount: { messageKey: 'folio.err.amount' } };
  }

  private reasonRule(control: AbstractControl): { [key: string]: unknown } | null {
    const max = discountReasonMax(control.parent?.get('isPercent')?.value === true);
    const length = String(control.value ?? '').length;
    return length > max ? { maxlength: { requiredLength: max, actualLength: length } } : null;
  }

  private recompute(): void {
    const control = this.form.get(this.isPercent ? 'percent' : 'amount')!;
    const net = this.selected?.isNET ?? false;
    const value = control.enabled && control.valid ? Number(control.value) : null;
    const cut = value === null ? null : this.isPercent ? Math.round((Math.max(this.balance, 0) * value) / 100) : value;
    this.amount = cut === null || !this.selected ? null : negative(fakeAmount(cut, 1, null, null, 5, 10, net));
    this.softWarn = !this.isPercent && value !== null && discountExceedsDebt(value, this.balance);
  }

  get after(): number | null { return this.amount ? this.balance + this.amount.total : null; }

  readonly saveApi = () => (this.asking ? null : this.submit());

  private async submit(): Promise<{ status: boolean; message: string; data: object } | null> {
    const action = this.translate.instant('folio.write.action.discount');
    const after = this.after ?? this.balance;
    if (!(await this.confirmWrite(action, `${action} · ${this.selected?.name ?? ''}`, this.amount?.total ?? 0, this.ctx))) return null;
    return { status: true, message: this.translate.instant('folio.posted', { balance: this.money(after) }), data: {} };
  }
}
