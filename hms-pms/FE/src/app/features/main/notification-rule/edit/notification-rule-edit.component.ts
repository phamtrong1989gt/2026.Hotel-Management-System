/**
 * notification-rule-edit.component.ts — M2 «Hộp thêm / sửa quy tắc thông báo» (F-14-02, dialog-lg hai nhóm ô). Ô phụ thuộc: Kênh theo Loại; Số nhắc và Giờ gửi LUÔN hiện, khoá + trống kèm ghi chú khi loại không dùng, điền sẵn theo loại (UI-14-02-4);
 * Mẫu nạp theo Loại + Kênh (TemplateOptions) — rỗng ⇒ câu «Chưa có mẫu hoạt động phù hợp…» và không lưu được. Cảnh báo (M6) do MÁY CHỦ trả (Field = ConfirmWarnings), hỏi MỘT hộp rồi gửi lại kèm cờ.
 * Trước khi Lưu bản SỬA đọc lại quy tắc: ô người dùng chưa chạm lấy giá trị mới của máy chủ (lessons #20); đổi khách sạn giữa chừng thì không gửi (lessons #25). Xoá: đang hoạt động ⇒ báo, không hỏi (M3).
 */
import { Component, DestroyRef, Inject, Injector, OnInit, ChangeDetectionStrategy, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, type ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import {
  NotificationRuleCatalog, NotificationRuleCommand, NotificationRuleDTO, NotificationRuleTemplateOption,
} from '../notification-rule.model';
import { NotificationRuleService } from '../notification-rule.service';
import {
  TimingRule, buildCreatePayload, buildEditPayload, channelAfterTriggerChange, channelOptions, findTrigger, leadError, leadLabelKey, leadRequired, mergeWithFresh,
  noTemplateAvailable, numberOrNull, saveBlockedKey, writeGuard, saveWithConfirmations, sendAtError, sendAtRequired, templateAfterOptions, templateChoices, timingDefaults, timingRule, triggerOptions,
} from '../notification-rule-form.util';

@Component({
  selector: 'app-notification-rule-edit',
  templateUrl: './notification-rule-edit.component.html',
  imports: [SharedModule],
  providers: [NotificationRuleService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationRuleEditComponent
  extends BaseDialogModuleComponent<NotificationRuleDTO, NotificationRuleCommand, NotificationRuleService>
  implements OnInit {

  override modulePrefix = 'notification-rule';

  private readonly destroyRef = inject(DestroyRef);

  catalog: NotificationRuleCatalog[] = [];
  triggerList: { id: number; name: string }[] = [];
  channelList: { id: number; name: string }[] = [];
  templateList: { id: number; name: string }[] = [];
  /** Luật số nhắc / giờ gửi của loại đang chọn. */
  timing: TimingRule = timingRule([], null);
  /** Đã nạp được bản đầy đủ (GetById) khi sửa. */
  detailLoaded = false;
  /** Câu ERR-STATE của máy chủ khi bản đang sửa đã bị người khác đổi; rỗng = không (dải «Nạp lại», A-145 — khuôn notification-template). */
  staleMessage = '';
  /** Đã nạp xong danh sách mẫu của (loại, kênh) hiện tại. */
  templatesLoaded = false;

  /** Mẫu đang gắn của quy tắc đang sửa (hiện trong danh sách cả khi đã ngừng — R-14-02-72). */
  private originalTemplateId: number | null = null;
  private templateSeq = 0;
  private closed = false;
  /** Đơn vị của vai trò lúc mở hộp: đổi ⇒ khách sạn khác, không được gửi (lessons #25). */
  private readonly openedDepartment = this.roleContext.currentDepartment;
  hotelChanged = false;

  /** Dựng form sáu ô và nối các ô phụ thuộc (loại → kênh → mẫu; loại → số nhắc / giờ gửi). */
  constructor(
    dialogRef: MatDialogRef<NotificationRuleEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: NotificationRuleCommand; dto: NotificationRuleDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, NotificationRuleService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      triggerCode: [null, [Validators.required]],                                              // R-14-02-3
      channel: [null, [Validators.required]],                                                  // R-14-02-4
      isActive: [true],                                                                        // R-14-02-10 · bật sẵn CHỈ khi Thêm
      templateId: [null, [Validators.required]],                                               // R-14-02-5
      leadOffset: [null, [(c: AbstractControl) => leadRequired(this.timing, c.value), (c: AbstractControl) => leadError(this.timing, c.value)]],       // R-14-02-7 · khoá `required` mang câu của đặc tả ⇒ lõi vẽ dấu * (ô khoá không có)
      sendAtTime: [null, [(c: AbstractControl) => sendAtRequired(this.timing, c.value), (c: AbstractControl) => sendAtError(this.timing, c.value)]],   // R-14-02-8
    });
    this.destroyRef.onDestroy(() => (this.closed = true));
    this.form.get('triggerCode')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onTriggerChanged(v));
    this.form.get('channel')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onChannelChanged());
  }

  /** Khoá Loại / Kênh khi sửa, đổ bản ghi (nạp lại theo Id) rồi nạp danh mục loại (gọi API). */
  ngOnInit() {
    if (this.isEdit) {
      // Loại và Kênh không đổi được (R-14-02-3) — khoá TRƯỚC initFormWithDto.
      for (const name of ['triggerCode', 'channel']) this.form.get(name)?.disable({ emitEvent: false });
    }
    this.initFormWithDto(
      undefined,
      (_form, rs) => {   // chạy cả ở lượt «Nạp lại»
        this.detailLoaded = this.responseAdapter.mutation(rs).ok && !!this.responseAdapter.payload(rs);
      },
      NotificationRuleCommand,
    );
    this.refreshDependents();
    this.loadCatalog();
  }

  /** Sau mỗi lần đổ bản ghi vào form: nhớ mẫu đang gắn, dựng lại ô phụ thuộc và nạp danh sách mẫu. */
  afterSetFormFromDto(): void {
    this.originalTemplateId = numberOrNull(this.form.get('templateId')?.value);
    this.refreshDependents();
    this.loadTemplates(false);
  }

  /** Id bản đang sửa; 0 khi thêm. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Đang sửa một quy tắc đã lưu hay đang thêm. */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  /** Chọn đủ loại + kênh mà không có mẫu hoạt động nào (R-14-02-6): hiện câu và khoá Lưu. */
  get noTemplate(): boolean {
    const raw = this.form?.getRawValue();
    return !!raw && noTemplateAvailable(raw.triggerCode, raw.channel, this.templateList, this.templatesLoaded);
  }

  /** Nạp danh mục loại / kênh / luật số nhắc của máy chủ (GET Catalog) rồi dựng lại các ô phụ thuộc. */
  private loadCatalog(): void {
    this.service.catalog().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        if (!result.ok) { this.gSnack.warn({ title: result.message || this.translate.instant('base.msg-not-data') }); return; }
        this.catalog = this.responseAdapter.payload<NotificationRuleCatalog[]>(res) ?? [];
        this.triggerList = triggerOptions(this.catalog);
        this.refreshDependents();
        this.loadTemplates(false);
        this.cdr.markForCheck();
      },
      error: () => { /* interceptor chung đã báo; ô Loại để trống, không lưu được khi Thêm */ },
    });
  }

  /** Người dùng đổi loại: bỏ kênh không còn hợp lệ, điền sẵn số nhắc / giờ gửi của loại, đặt lại mẫu rồi dựng lại các ô phụ thuộc. */
  private onTriggerChanged(value: unknown): void {
    if (this.form.get('triggerCode')?.dirty) {   // chỉ khi NGƯỜI DÙNG đổi loại (đổ bản ghi vào form không đụng giá trị đã lưu)
      const channel = this.form.get('channel');
      const next = channelAfterTriggerChange(this.catalog, value, channel?.value);
      if (next !== numberOrNull(channel?.value)) channel?.setValue(next);
      const defaults = timingDefaults(this.catalog, value);
      this.form.get('leadOffset')?.setValue(defaults.leadOffset, { emitEvent: false });
      this.form.get('sendAtTime')?.setValue(defaults.sendAtTime, { emitEvent: false });
      this.form.get('templateId')?.setValue(null, { emitEvent: false });
    }
    this.refreshDependents();
    this.loadTemplates(true);
  }

  /** Người dùng đổi kênh: nạp lại mẫu của (loại, kênh) mới; mẫu đang chọn không còn trong danh sách thì bỏ. */
  private onChannelChanged(): void {
    this.loadTemplates(this.form.get('channel')?.dirty === true);
  }

  /** Dựng lại mọi thứ phụ thuộc Loại: danh sách kênh, luật số nhắc / giờ gửi (khoá, nhãn, kiểm). */
  private refreshDependents(): void {
    const raw = this.form.getRawValue();
    this.channelList = channelOptions(this.catalog, raw.triggerCode, this.categoryData?.notificationChannels);
    this.timing = timingRule(this.catalog, raw.triggerCode);
    this.applyLock('leadOffset', this.timing.leadLocked);
    this.applyLock('sendAtTime', this.timing.sendAtLocked);
    if (this.controlOptions) {
      this.controlOptions.leadOffset.label = `notification-rule.${this.timing.leadLocked ? 'leadOffset' : leadLabelKey(this.timing.leadUnit)}`;
      this.controlOptions.sendAtTime.label = 'notification-rule.sendAtTime';
    }
    this.cdr.markForCheck();
  }

  /** Khoá và xoá giá trị khi loại không dùng ô; ngược lại mở ô. */
  private applyLock(name: 'leadOffset' | 'sendAtTime', locked: boolean): void {
    const control = this.form.get(name);
    if (!control) return;
    if (locked) {
      if (control.value !== null && control.value !== undefined && control.value !== '') control.setValue(null, { emitEvent: false });
      control.disable({ emitEvent: false });
    } else {
      control.enable({ emitEvent: false });
    }
    control.updateValueAndValidity({ emitEvent: false });
    if (this.controlOptions) this.updateControlOptionsValueByName(name);
  }

  /**
   * Nạp danh sách mẫu của (loại, kênh) đang chọn; lượt về muộn sau khi người dùng đã đổi tiếp (hoặc hộp đã đóng) bị bỏ. `reset` = người dùng vừa đổi loại / kênh ⇒ mẫu đang chọn không còn trong danh sách thì đặt lại về trống.
   */
  private loadTemplates(reset: boolean): void {
    const raw = this.form.getRawValue();
    const trigger = numberOrNull(raw.triggerCode);
    const channel = numberOrNull(raw.channel);
    const seq = ++this.templateSeq;
    this.templatesLoaded = false;
    if (trigger === null || channel === null) {
      this.templateList = [];
      this.cdr.markForCheck();
      return;
    }
    this.service.templateOptions(trigger, channel, this.originalTemplateId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (seq !== this.templateSeq || this.closed) return;
        const result = this.responseAdapter.mutation(res);
        const options = result.ok ? this.responseAdapter.payload<NotificationRuleTemplateOption[]>(res) ?? [] : [];
        this.templateList = templateChoices(options, this.translate.instant('notification-rule.templateInactive'));
        this.templatesLoaded = result.ok;
        if (reset) {
          const control = this.form.get('templateId');
          const kept = templateAfterOptions(control?.value, this.templateList);
          if (kept !== numberOrNull(control?.value)) control?.setValue(kept);
        }
        this.cdr.markForCheck();
      },
      error: () => { /* interceptor chung đã báo */ },
    });
  }

  /** Ngữ cảnh đổi khi hộp đang mở: đơn vị khác lúc mở ⇒ khách sạn khác ⇒ KHÔNG gửi gì nữa (lessons #25); đóng hộp rồi mở lại. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && this.roleContext.currentDepartment !== this.openedDepartment) {
      this.hotelChanged = true;
      this.cdr.markForCheck();
    }
  }

  override saveApi = (isEdit: boolean): any => {
    const blocked = saveBlockedKey(isEdit, this.detailLoaded, this.hotelChanged, this.noTemplate);
    if (blocked) return this.errorResult(this.translate.instant(blocked));
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.submit(isEdit);
  };

  /**
   * Ghi quy tắc qua vòng lưu có hỏi lại (`saveWithConfirmations`: máy chủ đòi cờ ⇒ hỏi M6 rồi gửi lại). Bản SỬA đọc lại quy tắc trước, ô chưa chạm lấy giá trị mới (lessons #20).
   * Trả về phong bì cuối (footer đặt lỗi dưới đúng ô / báo thành công), hoặc null khi người dùng từ chối (giữ hộp, không ghi).
   */
  private async submit(isEdit: boolean): Promise<unknown> {
    let raw = this.form.getRawValue();
    if (isEdit) {
      const fresh = await firstValueFrom(this.service.getById(this.recordId));
      if (this.closed || this.hotelChanged) return null;   // hộp đã đóng / khách sạn đã đổi trong lúc đọc lại ⇒ không gửi
      const reply = this.responseAdapter.mutation(fresh);
      const payload = reply.ok ? this.responseAdapter.payload<NotificationRuleDTO>(fresh) : null;
      if (!payload) return fresh;   // «Dữ liệu không tồn tại» / lỗi — footer hiện lời của máy chủ
      const touched = new Set(['templateId', 'leadOffset', 'sendAtTime', 'isActive'].filter((name) => this.form.get(name)?.dirty));
      raw = { ...raw, ...mergeWithFresh(raw, touched, payload) };
    }
    const outcome = await saveWithConfirmations<unknown>({
      send: (flags) => {
        if (this.closed || this.hotelChanged) return Promise.resolve(null);
        return firstValueFrom(isEdit
          ? this.service.edit(buildEditPayload(raw, this.recordId, flags) as unknown as NotificationRuleCommand)
          : this.service.create(buildCreatePayload(raw, flags) as unknown as NotificationRuleCommand));
      },
      read: (response) => (response ? this.responseAdapter.mutation(response) : { ok: true }),
      ask: (message) => this.askWarnings(message),
    });
    if (this.closed || this.hotelChanged) return null;
    if (outcome.stale !== undefined) {
      this.staleMessage = outcome.stale;
      this.cdr.markForCheck();
    }
    return outcome.response;
  }

  /** M6 «Xác nhận cảnh báo» (nút Xác nhận / Từ chối). `message` = các câu của máy chủ, mỗi câu một dòng. */
  private async askWarnings(message: string | undefined): Promise<boolean> {
    const t = (key: string) => this.translate.instant(`notification-rule.confirm.${key}`);
    const data: ConfirmationDialogData = { title: t('warnings.title'), message: message ?? '', variant: 'warn', okLabel: t('ok'), cancelLabel: t('cancel') };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, ...countConfirmDialogConfig() });
    return (await firstValueFrom(ref.afterClosed(), { defaultValue: false })) === true;
  }

  /** «Nạp lại» (bị báo ERR-STATE, hoặc lần nạp đầu lỗi): bỏ chữ đang gõ, lấy bản mới nhất kèm mốc mới. */
  async reload(): Promise<void> {
    this.form.markAsPristine();
    const outcome = await this.reloadDetailAfterCreate();
    if (outcome === 'loaded') this.staleMessage = '';
    this.cdr.markForCheck();
  }

  /** M3: đọc lại quy tắc; đang hoạt động ⇒ báo ngay, không hỏi (R-14-02-12; máy chủ vẫn chặn). Còn lại ⇒ cho footer mở hộp xác nhận. */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    const guard = writeGuard({ closed: this.closed, hotelChanged: this.hotelChanged });
    if (guard) return { ok: false, message: guard === 'hotelChanged' ? this.translate.instant('notification-rule.error.hotelChanged') : undefined };   // khách sạn đã đổi / hộp đã đóng ⇒ không hỏi, không xoá
    const fresh = await firstValueFrom(this.service.getById(id));
    if (this.closed || this.hotelChanged) return { ok: false };
    const payload = this.responseAdapter.mutation(fresh).ok ? this.responseAdapter.payload<NotificationRuleDTO>(fresh) : null;
    if (!payload) return { ok: false };   // lỗi / không còn: interceptor hoặc footer báo
    if (payload.isActive) return { ok: false, message: this.translate.instant('notification-rule.deleteActive') };
    return { ok: true };
  };

  /** Xoá quy tắc đang sửa: đã đóng hộp hoặc đã đổi khách sạn ⇒ KHÔNG gửi (nhả nút Xoá); còn lại gọi service.delete như lớp nền (lessons #25). */
  override deleteApi = (done: (res: any) => void): void => {
    if (writeGuard({ closed: this.closed, hotelChanged: this.hotelChanged })) { done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /** Tiêu đề và tông của hộp xác nhận xoá (M3): «Xoá quy tắc [Loại] — [Kênh]?». */
  get deleteConfirmData(): Partial<ConfirmationDialogData> {
    const raw = this.form?.getRawValue();
    const trigger = findTrigger(this.catalog, raw?.triggerCode)?.name ?? '';
    const channel = this.channelList.find((c) => c.id === numberOrNull(raw?.channel))?.name ?? '';
    return { title: this.translate.instant('notification-rule.confirm.delete.title', { trigger, channel }), variant: 'danger' };
  }
}
