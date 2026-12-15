// einvoice-provider-form.component.ts — M2 «Hộp cấu hình» (screens.yaml EInvoiceProviderForm, form-dialog lg, một hộp thêm + sửa; F-09-04). Gen bởi fe-developer.
// KHOÁ (R-09-04-9 / 38, A-100): ô khoá LUÔN mở trống, máy chủ không bao giờ trả giá trị; để trống gửi null (giữ), «Xoá giá trị» gửi "" (xoá). Giá trị gõ vào chỉ nằm trong form của hộp: xoá khi lưu xong và khi đóng hộp;
// không vào kho trình duyệt (dấu nội dung chỉ ghi VIỆC làm với khoá), URL, log hay câu thông báo.
// `requestId` (R-09-04-33): `RequestIntent` theo người dùng + khách sạn + việc (thêm / sửa dòng). Sửa luôn gửi `expectedIsActive` / `expectedEffectiveTo` của bản chi tiết đang mở (dòng bị đóng giữa chừng ⇒ ERR-STATE).
// Máy chủ đòi xác nhận (CONFIRM_CLOSE_REQUIRED / REMOVE_VALUE_CONFIRM_REQUIRED) ⇒ hộp M3 / M4 rồi gửi lại. Đang lưu / nạp ⇒ form `inert`.
// BỐ CỤC (dev chốt UI 2026-12-15, ui-design.md): ① Nhà cung cấp (lưới 4 cột) → ② «Tài khoản và khoá» — tên đăng nhập, khoá và khoá riêng gom MỘT bảng gọn, trạng thái cạnh ô (`rows`) → ③ Tuỳ chọn khác (chỉ khi Sửa).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnDestroy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, ValidatorFn, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom, forkJoin, of } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { RequestAttempt, RequestIntent, isSameDuplicate, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import {
  EINVOICE_ENVIRONMENT, EINVOICE_PROVIDER_CODES, EINVOICE_PROVIDER_MAX,
  CreateEInvoiceProviderPayload, EInvoiceCloseConfirmDTO, EInvoiceProviderAdapterDTO, EInvoiceProviderConfigDTO, EInvoiceProviderConfigDetailDTO, EInvoiceProviderSaveResultDTO,
  EInvoiceRemoveConfirmDTO, EditEInvoiceProviderPayload,
} from '../einvoice-provider.model';
import { EInvoiceProviderService } from '../einvoice-provider.service';
import {
  KeyFieldState, adapterOf, buildCreatePayload, buildEditPayload, canClearSecret, carriesSecret, credentialStatus, displayMoment, isProviderAllowed, isRangeInvalid, isSecretMissing, keyControlName, keyFields,
  lockedControls, matchesItem, nowMinute, prefillOf, providerFingerprint, providerOptions, serverFieldControl, storedValuesCount, textOf, toPickerMoment,
} from '../einvoice-provider.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { EInvoiceProviderCredentialsComponent } from './einvoice-provider-credentials.component';
import type { CredentialRow } from './einvoice-provider-credentials.component';

/** Dữ liệu mở hộp: `dto` = dòng lưới khi sửa; `onRecorded` = nạp lại lưới khi máy chủ báo lần trước đã ghi. */
export interface EInvoiceProviderFormData {
  dto: EInvoiceProviderConfigDTO | null;
  modulePrefix: string;
  moduleName?: string;
  roleKey: any;
  onRecorded?: () => void;
}

interface TopNote {
  tone: 'warn' | 'error';
  text: string;
  reload: boolean;
}

/** Chữ bắt buộc (chỉ khoảng trắng coi như trống). */
const notBlank: ValidatorFn = (c: AbstractControl) => (textOf(c.value) === '' ? { required: true } : null);

@Component({
  selector: 'app-einvoice-provider-form',
  templateUrl: './einvoice-provider-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, EInvoiceProviderCredentialsComponent],
  providers: [EInvoiceProviderService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceProviderFormComponent extends BaseDialogModuleComponent<EInvoiceProviderConfigDTO, unknown, EInvoiceProviderService> implements OnInit, OnDestroy {
  override modulePrefix = 'einvoice-provider';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: TopNote | null = null;
  adapters: EInvoiceProviderAdapterDTO[] = [];
  /** Chi tiết đang mở (null = hộp Thêm) — nguồn của mốc đối chiếu, ô khoá, trạng thái «Đã đặt». */
  detail: EInvoiceProviderConfigDetailDTO | null = null;
  /** Ô khoá riêng của nhà cung cấp đang chọn. */
  fields: KeyFieldState[] = [];
  /** Các dòng của bảng «Tài khoản và khoá»: Tên đăng nhập, Khoá, rồi từng khoá riêng của nhà cung cấp (dựng lại cùng `controlOptions`). */
  rows: CredentialRow[] = [];
  /** Control đã bấm «Xoá giá trị». */
  readonly cleared = new Set<string>();
  providerChoices: { id: string; name: string }[] = [];
  environmentChoices: { id: number; name: string }[] = [];
  readonly keyControl = keyControlName;

  /** Mã ý định + các lần chờ (R-09-04-33). */
  private readonly intent: RequestIntent;
  private loadSubscription?: Subscription;
  /** Hộp đã đóng: không gửi tiếp (form đã xoá khoá) và không mở thêm hộp xác nhận. */
  private destroyed = false;
  /** «Hiệu lực từ» hộp Thêm điền sẵn (null = hộp Sửa) — để dấu của ý định không phụ thuộc phút mở hộp. */
  private prefilledFrom: string | null = null;
  /** Hộp vừa xoá chọn bộ chỉ dùng thử vì Môi trường đổi sang Thật ⇒ ô «Nhà cung cấp» trống báo câu riêng thay «bắt buộc» (decisions #33). */
  private testOnlyCleared = false;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form phẳng và ý định gửi theo việc (thêm / sửa dòng); giá trị đổ ở `load()`. */
  constructor(
    dialogRef: MatDialogRef<EInvoiceProviderFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: EInvoiceProviderFormData,
    injector: Injector,
  ) {
    super(injector, EInvoiceProviderService, dialogRef);
    this.intent = new RequestIntent(appSessionStorage, pendingKey(
      'einvoice-provider', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, data.dto ? `edit:${data.dto.id}` : 'create'));
    this.form = this.fb.group({
      providerCode: [null, [(c: AbstractControl) => (textOf(c.value) === '' ? { required: this.testOnlyCleared ? { messageKey: 'einvoice-provider.simulatorRealCleared' } : true } : null)]],
      environmentLabel: [null, [Validators.required]],
      templateNo: [null, [notBlank, Validators.maxLength(EINVOICE_PROVIDER_MAX.templateNo)]],
      seriesSymbol: [null, [notBlank, Validators.maxLength(EINVOICE_PROVIDER_MAX.seriesSymbol)]],
      apiEndpoint: [null, [notBlank, Validators.maxLength(EINVOICE_PROVIDER_MAX.apiEndpoint)]],
      apiUsername: [null, [(c: AbstractControl) => (this.adapter?.requiresUsername && textOf(c.value) === '' ? { required: true } : null), Validators.maxLength(EINVOICE_PROVIDER_MAX.apiUsername)]],
      apiSecret: [null, [(c: AbstractControl) => (this.secretMissing(c) ? { required: true } : null), Validators.maxLength(EINVOICE_PROVIDER_MAX.apiSecret)]],
      effectiveFrom: [null, [Validators.required]],
      effectiveTo: [null, [(c: AbstractControl) => (isRangeInvalid(c.parent?.get('effectiveFrom')?.value, c.value) ? { range: { messageKey: 'einvoice-provider.effectiveToInvalid' } } : null)]],
      isActive: [true],
    });
  }

  /** Hộp đang sửa một dòng đã có. */
  get isEdit(): boolean { return !!this.data.dto; }

  /** Bộ chuyển đổi của nhà cung cấp đang chọn. */
  get adapter(): EInvoiceProviderAdapterDTO | null { return adapterOf(this.adapters, this.form?.get('providerCode')?.value); }

  /** Mã nhà cung cấp đang chọn ở form. */
  get providerCode(): string { return textOf(this.form.get('providerCode')?.value); }

  /** Tiêu đề hộp: thêm, hoặc sửa kèm nhà cung cấp · mẫu số · ký hiệu của dòng. */
  get headerTitle(): string {
    const row = this.data.dto;
    return row ? this.t('editTitle', { provider: row.providerCode, template: row.templateNo, series: row.seriesSymbol }) : this.t('createTitle');
  }

  /** Có dòng đã đặt hoặc đã khoá (sửa, không đổi nhà cung cấp) ⇒ hiện chú «để trống là giữ nguyên» dưới bảng (UI-09-04-15). */
  get anyStored(): boolean { return this.rows.some((r) => r.status === 'set' || r.status === 'locked'); }

  /** Biểu tượng khoá cuối ô chữ bị khoá khi dòng đã dùng (R-09-04-16): theme lõi tô ô khoá giống ô nhập được, nên cách của lõi là `suffixIcon` + `suffixTooltip`. */
  lockIcon(control: string): string { return lockedControls(this.detail?.lockedFields).includes(control) ? 'lock' : ''; }

  /** Dựng ô chọn, nối đổi nhà cung cấp / «Hiệu lực từ» rồi nạp dữ liệu hộp. */
  ngOnInit(): void {
    this.environmentChoices = this.buildEnvironmentChoices();
    this.rebuildOptions();
    this.form.get('providerCode')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onProviderChanged());
    this.form.get('environmentLabel')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onEnvironmentChanged());
    this.form.get('effectiveFrom')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('effectiveTo')!.updateValueAndValidity());
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onLangChanged());
    this.load();
  }

  /** Hai mục «Thử» / «Thật» của ô Môi trường, chữ theo ngôn ngữ hiện tại. */
  private buildEnvironmentChoices(): { id: number; name: string }[] {
    return [
      { id: EINVOICE_ENVIRONMENT.Thu, name: this.t('environment.trial') },
      { id: EINVOICE_ENVIRONMENT.That, name: this.t('environment.real') },
    ];
  }

  /** Đổi ngôn ngữ lúc hộp đang mở: dựng lại chữ đã dịch sẵn (tên mục của ô Môi trường, nhãn cột «Mục» của bảng khoá). Giá trị đang gõ, ô bị khoá và dòng chờ xoá giữ nguyên (ô trỏ vào control của form). Không gọi API. */
  private onLangChanged(): void {
    this.environmentChoices = this.buildEnvironmentChoices();
    this.rebuildOptions();
    this.cdr.markForCheck();
  }

  /** Đóng hộp: huỷ lượt nạp và xoá mọi giá trị khoá khỏi bộ nhớ form. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
    this.clearSecrets();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Nạp bộ chuyển đổi và (khi sửa) chi tiết dòng; cũng là nút «Tải lại» sau ERR-STATE — nạp lại bỏ mọi khoá đang gõ. */
  load(): void {
    this.loadSubscription?.unsubscribe();
    this.state = 'loading';
    this.topNote = null;
    this.loadSubscription = forkJoin({
      adapters: this.service.adapters(),
      detail: this.data.dto ? this.service.detail(this.data.dto.id) : of(null),
    }).subscribe({
      next: (res) => {
        const adapters = this.responseAdapter.mutation(res.adapters).ok ? this.responseAdapter.payload<EInvoiceProviderAdapterDTO[]>(res.adapters) : null;
        const outcome = res.detail ? this.responseAdapter.mutation(res.detail) : null;
        const detail = res.detail && outcome?.ok ? this.responseAdapter.payload<EInvoiceProviderConfigDetailDTO>(res.detail) : null;
        if (!adapters || (this.data.dto && !detail)) {
          this.state = 'failed';
          if (outcome?.message && !outcome.ok) this.gSnack.warn({ title: outcome.message });
        } else {
          this.adapters = adapters;
          this.apply(detail);
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** «Xoá giá trị» / «Hoàn tác» của một dòng khoá: đánh dấu thì ô khoá lại và gửi "" khi lưu. */
  toggleClear(row: CredentialRow): void {
    const name = row.key;
    const control = this.form.get(name);
    if (!control) return;
    if (this.cleared.has(name)) {
      this.cleared.delete(name);
      control.enable({ emitEvent: false });
    } else {
      this.cleared.add(name);
      control.setValue(null, { emitEvent: false });
      control.disable({ emitEvent: false });
    }
    control.updateValueAndValidity();
    this.rebuildOptions();
  }

  /** Bỏ «Hiệu lực đến» (mở lại dòng — máy chủ kiểm giao nhau). */
  clearEffectiveTo(): void {
    this.form.get('effectiveTo')!.setValue(null);
    this.form.markAsDirty();
  }

  /** Lưu chuẩn của hộp cho `g-dialog-footer`. */
  override saveApi = (_isEdit: boolean): any => {
    if (this.state !== 'ready' || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Bật cờ đang lưu quanh một lượt gửi (kể cả các lần gửi lại sau xác nhận). */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    try {
      return await this.send(null, false);
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Gửi MỘT lần: lấy mã của ý định (ghi lần chờ trước khi gọi) → đọc kết cục → khép / bỏ lần chờ → xác nhận, lỗi hoặc thành công. Lỗi mạng ném cho footer; lần chờ được giữ. */
  private async send(confirmCloseId: number | null, confirmRemove: boolean): Promise<any> {
    if (this.destroyed) return null;
    const raw = this.form.getRawValue();
    const detail = this.detail;
    const draft: CreateEInvoiceProviderPayload | EditEInvoiceProviderPayload = this.isEdit
      ? buildEditPayload(raw, this.fields, this.cleared, '', detail!, confirmRemove)
      : buildCreatePayload(raw, this.fields, this.cleared, '', confirmCloseId);
    const attempt = this.intent.next(providerFingerprint(draft, this.prefilledFrom));
    const payload = { ...draft, requestId: attempt.requestId };
    const res = await firstValueFrom('id' in payload ? this.service.editConfig(payload) : this.service.createConfig(payload));
    const outcome = readCommandOutcome(res);
    if (outcome.settled) this.intent.settle(attempt.requestId);
    else if (outcome.rejected) this.intent.reject(attempt.requestId);
    if (this.destroyed) {   // hộp đóng giữa chừng: lần chờ đã khép / bỏ ở trên; đã ghi thì nạp lại lưới
      if (outcome.ok) this.data.onRecorded?.();
      return null;
    }
    const result = this.responseAdapter.payload<EInvoiceProviderSaveResultDTO>(res);

    if (outcome.duplicate) return this.showDuplicate(res, attempt, payload, result);
    if (outcome.ok) {
      this.clearSecrets();
      return { ...res, message: this.t('saved') };
    }
    if (outcome.code === EINVOICE_PROVIDER_CODES.ConfirmClose && result?.confirmClose) {
      return (await this.askClose(result.confirmClose)) ? this.send(result.confirmClose.openConfigId, confirmRemove) : null;
    }
    if (outcome.code === EINVOICE_PROVIDER_CODES.ConfirmRemove && result?.confirmRemove) {
      return (await this.askRemove(result.confirmRemove)) ? this.send(confirmCloseId, true) : null;
    }
    const control = serverFieldControl(outcome.field, this.fields);
    if (control && this.form.get(control)?.enabled) return { ...(res as object), field: control };
    const stale = outcome.code === EINVOICE_PROVIDER_CODES.ErrState;
    this.topNote = { tone: stale ? 'warn' : 'error', text: outcome.message || this.t('saveFailed'), reload: stale && this.isEdit };
    return null;
  }

  /** ERR-DUP: chỉ báo «đã ghi» khi chắc là chính nội dung đang gửi (không có khoá mới); còn lại giữ hộp, cảnh báo kiểm lại và nạp lại lưới. */
  private showDuplicate(res: any, attempt: RequestAttempt, payload: CreateEInvoiceProviderPayload | EditEInvoiceProviderPayload, result: EInvoiceProviderSaveResultDTO | null): any {
    if (isSameDuplicate(attempt, carriesSecret(payload), matchesItem(result?.item, payload))) {
      this.clearSecrets();
      return { ...res, message: this.t('saved') };
    }
    this.data.onRecorded?.();
    this.topNote = { tone: 'warn', text: this.t('duplicateCheck'), reload: this.isEdit };
    return null;
  }

  /** M3 — xác nhận đóng dòng cũ (R-09-04-12 / 14). */
  private askClose(confirm: EInvoiceCloseConfirmDTO): Promise<boolean> {
    const lines = [this.t('closeNote', { id: confirm.openConfigId, provider: confirm.openProviderCode, at: displayMoment(confirm.closeAt) })];
    if (confirm.warning) lines.push(confirm.warning, this.t('closeUnissuedTotal', { total: confirm.unissuedTotal }));   // câu máy chủ đã liệt kê tối đa 20 mã (R-09-04-14)
    return this.ask({ title: this.t('closeTitle'), message: lines.join('\n\n'), okLabel: this.t('closeOk'), cancelLabel: this.t('cancel'), variant: 'warn' });
  }

  /** M4 — xác nhận xoá giá trị khoá của dòng đã được hoá đơn dùng (R-09-04-10). */
  private askRemove(confirm: EInvoiceRemoveConfirmDTO): Promise<boolean> {
    return this.ask({
      title: this.t('removeTitle', { names: confirm.keyNames.join(', ') }), message: confirm.message,
      okLabel: this.t('removeOk'), cancelLabel: this.t('cancel'), variant: 'danger',
    });
  }

  /** Mở hộp xác nhận chồng lên hộp cấu hình; true khi người dùng đồng ý. */
  private ask(data: ConfirmationDialogData): Promise<boolean> {
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return firstValueFrom(ref.afterClosed()).then((ok) => !!ok);
  }

  /** Đổ bản chi tiết (hoặc giá trị hộp Thêm) vào form: ô khoá luôn trống. */
  private apply(detail: EInvoiceProviderConfigDetailDTO | null): void {
    this.detail = detail;
    this.cleared.clear();
    this.prefilledFrom = detail ? null : nowMinute(new Date());
    this.testOnlyCleared = false;
    this.providerChoices = providerOptions(this.adapters, detail?.providerCode, detail?.environmentLabel);
    this.form.enable({ emitEvent: false });
    this.form.reset({
      providerCode: detail?.providerCode ?? null,
      environmentLabel: detail?.environmentLabel ?? null,
      templateNo: detail?.templateNo ?? null,
      seriesSymbol: detail?.seriesSymbol ?? null,
      apiEndpoint: detail?.apiEndpoint ?? null,
      apiUsername: detail?.apiUsername ?? null,
      apiSecret: null,
      effectiveFrom: toPickerMoment(detail?.effectiveFrom ?? this.prefilledFrom),   // ô ngày giờ chỉ đọc chuỗi ISO có «T»: dạng dấu cách hiện TRỐNG
      effectiveTo: toPickerMoment(detail?.effectiveTo),
      isActive: detail?.isActive ?? true,
    }, { emitEvent: false });
    this.rebuildKeys();
  }

  /** Đổi nhà cung cấp: giá trị khoá đã gõ cho bộ cũ bị bỏ (kể cả khoá bí mật), ô khoá riêng đổi theo. */
  private onProviderChanged(): void {
    if (this.providerCode) this.testOnlyCleared = false;
    this.cleared.clear();
    const secret = this.form.get('apiSecret')!;
    secret.enable({ emitEvent: false });
    secret.setValue(null, { emitEvent: false });
    this.rebuildKeys();
    this.cdr.markForCheck();
  }

  /**
   * Đổi Môi trường: dựng lại mục «Nhà cung cấp» (Thật ⇒ bỏ bộ chỉ dùng thử); đang chọn bộ chỉ dùng thử mà sang Thật ⇒ xoá chọn và báo dưới ô (decisions #33).
   * Ô «Nhà cung cấp» đang khoá (dòng đã dùng) thì giữ nguyên cả mục lẫn giá trị — máy chủ chặn SIMULATOR_REAL_ENVIRONMENT, câu hiện dưới ô Môi trường.
   */
  private onEnvironmentChanged(): void {
    const environment = this.form.get('environmentLabel')!.value;
    const provider = this.form.get('providerCode')!;
    this.providerChoices = providerOptions(this.adapters, this.detail?.providerCode, provider.disabled ? null : environment);
    if (provider.enabled && !isProviderAllowed(provider.value, environment)) {
      this.testOnlyCleared = true;
      provider.setValue(null);
      provider.markAsTouched();
    } else if (this.testOnlyCleared && !this.providerCode) {
      this.testOnlyCleared = false;
      provider.updateValueAndValidity();
    }
    this.cdr.markForCheck();
  }

  /** Bỏ ô khoá riêng cũ, dựng ô của nhà cung cấp đang chọn (trống, hoặc mặc định khi giá trị cũ không tính) và khoá ô theo `lockedFields`. */
  private rebuildKeys(): void {
    this.fields = keyFields(this.adapter, this.detail);
    const wanted = new Set(this.fields.map((f) => keyControlName(f.keyName)));
    for (const name of Object.keys(this.form.controls)) if (name.startsWith(keyControlName('')) && !wanted.has(name)) this.form.removeControl(name, { emitEvent: false });
    const counts = storedValuesCount(this.detail, this.providerCode);
    for (const field of this.fields) {
      const name = keyControlName(field.keyName);
      const kept = this.form.get(name);
      // Khoá trùng tên giữa hai lượt (đổi nhà cung cấp, «Tải lại»): ô trên màn còn đó nên PHẢI dùng lại control cũ — thay control thì ô vẫn gắn vào bản cũ, chữ gõ không tới form.
      if (kept) {
        kept.enable({ emitEvent: false });
        kept.reset(prefillOf(field, counts), { emitEvent: false });
      } else {
        this.form.addControl(name, new FormControl(prefillOf(field, counts), [
          (c: AbstractControl) => (this.keyMissing(field.keyName, c) ? { required: true } : null), Validators.maxLength(EINVOICE_PROVIDER_MAX.keyValue),
        ]), { emitEvent: false });
      }
    }
    for (const name of lockedControls(this.detail?.lockedFields)) this.form.get(name)?.disable({ emitEvent: false });
    for (const name of wanted) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    this.form.get('apiUsername')!.updateValueAndValidity({ emitEvent: false });
    this.form.get('apiSecret')!.updateValueAndValidity({ emitEvent: false });
    this.form.get('effectiveTo')!.updateValueAndValidity({ emitEvent: false });
    this.rebuildOptions();
    this.form.updateValueAndValidity();
  }

  /** Khoá bí mật bắt buộc đang thiếu. */
  private secretMissing(control: AbstractControl): boolean {
    return isSecretMissing({
      required: !!this.adapter?.requiresSecret, storedSet: !!this.detail?.hasApiSecret, storedCounts: storedValuesCount(this.detail, control.parent?.get('providerCode')?.value),
      typed: control.value, cleared: this.cleared.has('apiSecret'),
    });
  }

  /** Một khoá riêng bắt buộc đang thiếu (ô đã khoá không tính). */
  private keyMissing(keyName: string, control: AbstractControl): boolean {
    const field = this.fields.find((f) => f.keyName === keyName);
    return !!field && !field.locked && isSecretMissing({
      required: field.required, storedSet: field.isSet, storedCounts: storedValuesCount(this.detail, this.providerCode),
      typed: control.value, cleared: this.cleared.has(keyControlName(keyName)),
    });
  }

  /**
   * Tuỳ chọn của mọi ô + các dòng của bảng khoá. Dấu * chỉ khi để trống là thiếu; `disabled` chép từ control (control của lõi tự bật lại nếu tuỳ chọn không khai).
   * Ô trong bảng KHÔNG nhãn (tên mục nằm ở cột «Mục», dấu * ở đó) nên không đặt `required` cho ô.
   */
  private rebuildOptions(): void {
    const counts = storedValuesCount(this.detail, this.providerCode);
    const secretSet = counts && !!this.detail?.hasApiSecret;
    const required: Record<string, boolean> = {
      providerCode: true, environmentLabel: true, templateNo: true, seriesSymbol: true, apiEndpoint: true, effectiveFrom: true,
      apiUsername: !!this.adapter?.requiresUsername,
      apiSecret: !!this.adapter?.requiresSecret && !secretSet,
    };
    for (const field of this.fields) required[keyControlName(field.keyName)] = field.required && !field.locked && !(counts && field.isSet);
    const options: Record<string, ControlOptions> = {};
    for (const name of Object.keys(this.form.controls)) {
      const inTable = name === 'apiUsername' || name === 'apiSecret' || name.startsWith(keyControlName(''));
      const isKey = name.startsWith(keyControlName(''));
      options[name] = new ControlOptions({
        form: this.form, key: name, label: inTable ? '' : `${this.modulePrefix}.${name}`, required: !inTable && !!required[name], disabled: this.form.get(name)!.disabled,
        maxLength: isKey ? EINVOICE_PROVIDER_MAX.keyValue : (EINVOICE_PROVIDER_MAX as Record<string, number>)[name],   // chặn gõ quá dài (ô mật khẩu của lõi bỏ qua, validator báo)
      });
    }
    this.controlOptions = options;
    this.rows = [
      {
        key: 'apiUsername', label: this.t('apiUsername'), required: required['apiUsername'], secret: false, options: options['apiUsername'],
        status: 'none', canClear: false,
      },
      {
        key: 'apiSecret', label: this.t('apiSecret'), required: required['apiSecret'], secret: true, options: options['apiSecret'],
        status: credentialStatus({ storedCounts: counts, isSet: secretSet, locked: false, cleared: this.cleared.has('apiSecret') }),
        canClear: canClearSecret(this.detail, this.adapter, this.providerCode),
      },
      ...this.fields.map((field): CredentialRow => {
        const name = keyControlName(field.keyName);
        return {
          key: name, label: field.keyName, required: required[name], secret: false, options: options[name],
          status: credentialStatus({ storedCounts: counts, isSet: field.isSet, locked: field.locked, cleared: this.cleared.has(name) }),
          canClear: field.canClear,
        };
      }),
    ];
  }

  /** Xoá giá trị khoá khỏi form (sau khi lưu xong và khi đóng hộp). */
  private clearSecrets(): void {
    for (const name of Object.keys(this.form.controls)) {
      if (name === 'apiSecret' || name.startsWith(keyControlName(''))) this.form.get(name)!.setValue(null, { emitEvent: false });
    }
    this.cleared.clear();
  }

  /** Dịch một khoá i18n của module (tự nối `modulePrefix`). */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
