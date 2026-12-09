/**
 * notification-template-edit.component.ts — M2 «Hộp thêm / sửa mẫu thông báo» (F-14-01, dialog-lg hai nhóm ô). Ô phụ thuộc: Kênh theo Loại; Tiêu đề khoá khi SMS; Nội dung đếm ký tự theo kênh; chip biến chèn tại con trỏ.
 * Xem trước (M3) và hai cảnh báo (M6) do MÁY CHỦ trả; sửa mẫu người khác đã đổi ⇒ dải lỗi + «Nạp lại» (R-14-01-17). Xoá: đang hoạt động / còn tham chiếu ⇒ báo, không hỏi (M4).
 */
import { Component, DestroyRef, ElementRef, Inject, Injector, OnInit, ChangeDetectionStrategy, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, type ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import {
  NotificationChannelRule, NotificationTemplateCommand, NotificationTemplateDTO, NotificationTemplatePreview, NotificationTriggerCatalog, NotificationVariable,
} from '../notification-template.model';
import { NotificationTemplateService } from '../notification-template.service';
import {
  CODE_PATTERN, ConfirmKind, ERROR_CODE_KEY, VariableTarget, allowedVariables, bodyError, buildCreatePayload, buildEditPayload, buildPreviewPayload, canPreview,
  channelAfterTriggerChange, channelOptions, channelRule, countCharacters, insertAt, isSubjectLocked, numberOrNull, saveBlockedKey, saveWithConfirmations,
  subjectError, triggerOptions, variableTarget, variableToken, writeGuard,
} from '../notification-template-form.util';
import { NotificationTemplatePreviewComponent } from '../preview/notification-template-preview.component';

@Component({
  selector: 'app-notification-template-edit',
  templateUrl: './notification-template-edit.component.html',
  imports: [SharedModule],
  providers: [NotificationTemplateService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationTemplateEditComponent
  extends BaseDialogModuleComponent<NotificationTemplateDTO, NotificationTemplateCommand, NotificationTemplateService>
  implements OnInit {

  override modulePrefix = 'notification-template';

  private readonly destroyRef = inject(DestroyRef);
  private readonly host: ElementRef<HTMLElement> = inject(ElementRef);
  private readonly refConfirm = createCountConfirm();

  catalog: NotificationTriggerCatalog[] = [];
  triggerList: { id: number; name: string }[] = [];
  channelList: { id: number; name: string }[] = [];
  variables: NotificationVariable[] = [];
  /** Câu của máy chủ khi bản đang sửa đã bị người khác đổi; rỗng = không. */
  staleMessage = '';
  /** Đã nạp được bản đầy đủ (GetById) khi sửa — dòng lưới không mang nội dung nên chưa nạp được thì không cho lưu. */
  detailLoaded = false;
  previewBusy = false;
  /** Ô nhập vừa đứng — chip biến chèn vào đó. */
  focused: VariableTarget = 'bodyTemplate';

  /** Hộp đã đóng: việc đang chờ (hộp cảnh báo, lượt gửi lại kèm cờ) không được gửi tiếp (lessons #25). */
  private closed = false;
  /** Đơn vị của vai trò lúc mở hộp: đổi ⇒ khách sạn khác (A-83), hộp Thêm sẽ tạo mẫu ở khách sạn MỚI ⇒ không được gửi (lessons #25, A-140 C7 — khuôn notification-rule). */
  private readonly openedDepartment = this.roleContext.currentDepartment;
  hotelChanged = false;

  /** Dựng form bảy ô và nối các ô phụ thuộc (loại → kênh → tiêu đề / nội dung); mã tự đổi chữ hoa. */
  constructor(
    dialogRef: MatDialogRef<NotificationTemplateEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: NotificationTemplateCommand; dto: NotificationTemplateDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, NotificationTemplateService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      triggerCode: [null, [Validators.required]],                                                            // R-14-01-5
      channel: [null, [Validators.required]],                                                                // R-14-01-6
      code: [null, [Validators.required, notBlank, patternWithMessage(CODE_PATTERN, ERROR_CODE_KEY)]],       // R-14-01-2 · khoảng trắng hai đầu máy chủ cắt nên không chặn
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                              // R-14-01-4
      isActive: [true],                                                                                      // R-14-01-13 · bật sẵn CHỈ khi Thêm
      subject: [null],                                                                                       // R-14-01-7 · luật theo kênh — applySubjectRule
      bodyTemplate: [null, [(c: AbstractControl) => bodyError(c.value, this.currentRule)]],                  // R-14-01-8 · một câu của đặc tả cho cả trống lẫn quá dài
    });
    this.form.get('triggerCode')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onTriggerChanged(v));
    this.form.get('channel')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.refreshDependents());
    this.form.get('code')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.upperCode(v));
    this.destroyRef.onDestroy(() => (this.closed = true));
  }

  /** Khoá Mã / Loại / Kênh khi sửa, đổ bản ghi (nạp lại theo Id) rồi nạp danh mục loại (gọi API). */
  ngOnInit() {
    if (this.isEdit) {
      // Mã, Loại, Kênh không đổi được (R-14-01-2, -5, -6) — khoá TRƯỚC initFormWithDto.
      for (const name of ['code', 'triggerCode', 'channel']) this.form.get(name)?.disable({ emitEvent: false });
    }
    this.initFormWithDto(
      undefined,
      (_form, rs) => {   // chạy cả ở lượt «Nạp lại»
        this.detailLoaded = this.responseAdapter.mutation(rs).ok && !!this.responseAdapter.payload(rs);
      },
      NotificationTemplateCommand,
    );
    // Ô Nội dung không dùng Validators.required (để hiện đúng câu của đặc tả) ⇒ dấu * nằm ở nhãn.
    this.controlOptions.bodyTemplate.label = 'notification-template.bodyTemplateRequired';
    this.refreshDependents();
    this.loadCatalog();
  }

  /** Sau mỗi lần đổ bản ghi vào form: dựng lại các ô phụ thuộc. */
  afterSetFormFromDto(): void {
    this.refreshDependents();
  }

  /** Id bản đang sửa; 0 khi thêm. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Đang sửa một mẫu đã lưu hay đang thêm. */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  /** Luật của kênh đang chọn (giới hạn nội dung, có tiêu đề); null khi chưa đủ loại / kênh hoặc danh mục chưa về. */
  get currentRule(): NotificationChannelRule | null {
    const raw = this.form?.getRawValue();
    return raw ? channelRule(this.catalog, raw.triggerCode, raw.channel) : null;
  }

  /** Ô Tiêu đề bị khoá vì kênh SMS. */
  get subjectLocked(): boolean {
    return isSubjectLocked(this.form?.getRawValue()?.channel);
  }

  /** Số ký tự Unicode đang có ở ô Nội dung (bộ đếm dưới ô). */
  get bodyCount(): number {
    return countCharacters(this.form?.get('bodyTemplate')?.value);
  }

  /** Nút Xem trước khoá khi đang gọi hoặc chưa đủ loại, kênh, nội dung. */
  get previewDisabled(): boolean {
    return this.previewBusy || !canPreview(this.form.getRawValue());
  }

  /** Nạp danh mục loại / kênh / biến của máy chủ (GET Catalog) rồi dựng lại các ô phụ thuộc. */
  private loadCatalog(): void {
    this.service.catalog().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        if (!result.ok) { this.gSnack.warn({ title: result.message || this.translate.instant('base.msg-not-data') }); return; }
        this.catalog = this.responseAdapter.payload<NotificationTriggerCatalog[]>(res) ?? [];
        this.triggerList = triggerOptions(this.catalog);
        this.refreshDependents();
        this.cdr.markForCheck();
      },
      error: () => { /* interceptor chung đã báo; ô Loại để trống, không lưu được khi Thêm */ },
    });
  }

  /** Người dùng đổi loại: bỏ kênh không còn hợp lệ rồi dựng lại các ô phụ thuộc. */
  private onTriggerChanged(value: unknown): void {
    const channel = this.form.get('channel');
    // Chỉ khi NGƯỜI DÙNG đổi loại (đổ bản ghi vào form không đụng kênh đã lưu).
    if (this.form.get('triggerCode')?.dirty) {
      const next = channelAfterTriggerChange(this.catalog, value, channel?.value);
      if (next !== numberOrNull(channel?.value)) channel?.setValue(next);
    }
    this.refreshDependents();
  }

  /** Dựng lại mọi thứ phụ thuộc Loại / Kênh: danh sách kênh, luật Tiêu đề, giới hạn Nội dung, chip biến. */
  private refreshDependents(): void {
    const raw = this.form.getRawValue();
    this.channelList = channelOptions(this.catalog, raw.triggerCode, this.categoryData?.notificationChannels);
    this.variables = allowedVariables(this.catalog, raw.triggerCode, raw.channel);
    this.applySubjectRule();
    this.form.get('bodyTemplate')?.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Khoá và xoá Tiêu đề khi SMS; kênh khác thì mở và bắt buộc (một dòng, ≤ 200). */
  private applySubjectRule(): void {
    const control = this.form.get('subject');
    if (!control) return;
    if (this.subjectLocked) {
      control.setValidators([]);
      if (control.value) control.setValue(null, { emitEvent: false });
      control.disable({ emitEvent: false });
    } else {
      control.setValidators([(c: AbstractControl) => subjectError(c.value)]);
      control.enable({ emitEvent: false });
    }
    control.updateValueAndValidity({ emitEvent: false });
    if (!this.controlOptions) return;
    this.updateControlOptionsValueByName('subject');
    if (!this.subjectLocked) this.controlOptions.subject.label = 'notification-template.subjectRequired';
  }

  /** Đổi chữ gõ ở ô Mã sang chữ hoa (không phát sự kiện đổi giá trị). */
  private upperCode(value: unknown): void {
    if (typeof value !== 'string') return;
    const upper = value.toUpperCase();
    if (upper !== value) this.form.get('code')?.setValue(upper, { emitEvent: false });
  }

  /** Chữ biến hiện trên chip. */
  readonly tokenOf = variableToken;

  /** Chèn biến vào vị trí con trỏ của ô đang nhập (UI-14-01-6). */
  insertVariable(variable: NotificationVariable): void {
    const target = variableTarget(variable, this.focused, this.subjectLocked);
    const control = this.form.get(target);
    if (!control) return;
    const input = this.host.nativeElement.querySelector<HTMLInputElement | HTMLTextAreaElement>(`[data-field="${target}"] input, [data-field="${target}"] textarea`);
    const next = insertAt(control.value, variableToken(variable.name), input?.selectionStart, input?.selectionEnd);
    control.setValue(next.value);
    control.markAsDirty();
    control.markAsTouched();
    setTimeout(() => { input?.focus(); input?.setSelectionRange(next.caret, next.caret); });
    this.cdr.markForCheck();
  }

  /** M3 — máy chủ kiểm biến như khi lưu rồi dựng; lỗi thì đặt dưới đúng ô, không mở hộp. */
  async preview(): Promise<void> {
    if (this.previewDisabled) return;
    this.previewBusy = true;
    try {
      const res = await firstValueFrom(this.service.preview(buildPreviewPayload(this.form.getRawValue())));
      const result = this.responseAdapter.mutation(res);
      if (!result.ok) {
        if (!placeServerFieldError(this.form, result.field, result.message)) this.gSnack.warn({ title: result.message || this.translate.instant('base.msg-not-data') });
        return;
      }
      const view = this.responseAdapter.payload<NotificationTemplatePreview>(res);
      this.dialog.open(NotificationTemplatePreviewComponent, {
        data: { preview: view, hasSubject: !this.subjectLocked, modulePrefix: this.modulePrefix },
        autoFocus: false,
        panelClass: 'dialog-lg',
      });
    } catch {
      // interceptor chung đã báo lỗi mạng
    } finally {
      this.previewBusy = false;
      this.cdr.markForCheck();
    }
  }

  /** Ngữ cảnh đổi khi hộp đang mở: đơn vị khác lúc mở ⇒ khách sạn khác ⇒ KHÔNG gửi gì nữa (lessons #25); đóng hộp rồi mở lại. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && this.roleContext.currentDepartment !== this.openedDepartment) {
      this.hotelChanged = true;
      this.cdr.markForCheck();
    }
  }

  override saveApi = (isEdit: boolean): any => {
    const blocked = saveBlockedKey(isEdit, this.detailLoaded, this.hotelChanged);
    if (blocked) return this.errorResult(this.translate.instant(blocked));
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.submit(isEdit);
  };

  /**
   * Ghi mẫu qua vòng lưu có hỏi lại (`saveWithConfirmations`: máy chủ đòi cờ ⇒ hỏi M6 rồi gửi lại; «đã bị người khác sửa» ⇒ dải lỗi + «Nạp lại»).
   * Trả về phong bì cuối (footer đặt lỗi dưới đúng ô / báo thành công), hoặc null khi người dùng từ chối / cần nạp lại (giữ hộp, không ghi).
   */
  private async submit(isEdit: boolean): Promise<unknown> {
    const raw = this.form.getRawValue();
    const outcome = await saveWithConfirmations<unknown>({
      send: (flags) => {
        // Hộp đóng / khách sạn đổi trong lúc hộp cảnh báo M6 mở ⇒ đồng ý cũng KHÔNG gửi (lessons #25).
        if (this.closed || this.hotelChanged) return Promise.resolve(null);
        return firstValueFrom(isEdit
          ? this.service.edit(buildEditPayload(raw, this.recordId, this.data?.dto?.rowVersion, flags) as unknown as NotificationTemplateCommand)
          : this.service.create(buildCreatePayload(raw, flags) as unknown as NotificationTemplateCommand));
      },
      read: (response) => (response ? this.responseAdapter.mutation(response) : { ok: true }),
      ask: (kind, message) => this.askWarning(kind, message),
    });
    if (this.closed || this.hotelChanged) return null;
    if (outcome.stale !== undefined) {
      this.staleMessage = outcome.stale;
      this.cdr.markForCheck();
    }
    return outcome.response;
  }

  /** M6 «Xác nhận cảnh báo» (nút Xác nhận / Từ chối). `message` = câu của máy chủ. */
  private async askWarning(kind: ConfirmKind, message: string | undefined): Promise<boolean> {
    const t = (key: string) => this.translate.instant(`notification-template.confirm.${key}`);
    const title = kind === 'missingOptOut' ? t('optOut.title') : t('deactivate.title');
    const data: ConfirmationDialogData = { title, message: message ?? '', variant: 'warn', okLabel: t('ok'), cancelLabel: t('cancel') };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, ...countConfirmDialogConfig() });
    return (await firstValueFrom(ref.afterClosed(), { defaultValue: false })) === true;
  }

  /** «Nạp lại» (bị báo sửa đồng thời, hoặc lần nạp đầu lỗi): bỏ chữ đang gõ, lấy bản mới nhất kèm phiên bản hàng mới. */
  async reload(): Promise<void> {
    this.form.markAsPristine();
    const outcome = await this.reloadDetailAfterCreate();
    if (outcome === 'loaded') this.staleMessage = '';
    this.cdr.markForCheck();
  }

  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    const guard = writeGuard({ closed: this.closed, hotelChanged: this.hotelChanged });
    if (guard) return { ok: false, message: guard === 'hotelChanged' ? this.translate.instant('notification-template.error.hotelChanged') : undefined };   // khách sạn đã đổi / hộp đã đóng ⇒ không hỏi, không xoá
    // R-14-01-14: mẫu đang hoạt động không xoá được — báo ngay, không hỏi (máy chủ vẫn chặn).
    if (this.data?.dto?.isActive === true) return { ok: false, message: this.translate.instant('notification-template.deleteActive') };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'notification-template.deleteBlocked' });
  };

  /** Xoá mẫu đang sửa: đã đóng hộp hoặc đã đổi khách sạn (hộp «Tôi hiểu…» đang mở lúc đổi) ⇒ KHÔNG gửi (nhả nút Xoá); còn lại gọi service.delete như lớp nền (lessons #25). */
  override deleteApi = (done: (res: any) => void): void => {
    if (writeGuard({ closed: this.closed, hotelChanged: this.hotelChanged })) { done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /** Tiêu đề và tông của hộp xác nhận xoá (M4), nêu mã mẫu. */
  get deleteConfirmData(): Partial<ConfirmationDialogData> {
    return {
      title: this.translate.instant('notification-template.confirm.delete.title', { code: this.data?.dto?.code ?? '' }),
      variant: 'danger',
    };
  }
}
