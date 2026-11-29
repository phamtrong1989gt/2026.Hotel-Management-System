// einvoice-tax-rate-map-edit.component.ts — M2 «Hộp ánh xạ» (screens.yaml EInvoiceTaxRateMapForm, form-dialog md, một hộp thêm + sửa; F-09-05) + xác nhận xoá M3 của footer lõi. Gen bởi fe-developer.
// Sửa chỉ đổi loại thuế suất (mức thuế khoá — R-09-05-13). Xoá chỉ có trong hộp Sửa (R-09-05-14).
// `requestId` (R-09-05-19): `RequestIntent` RIÊNG cho lưu và cho xoá (hai lệnh khác nhau không dùng chung một mã). Đang gửi ⇒ form `inert`.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import {
  CreateEInvoiceTaxRateMapPayload, EINVOICE_TAX_RATE_MAP_CODES, EInvoiceTaxRateMapDTO, EditEInvoiceTaxRateMapPayload, TAX_RATE_TYPES,
} from '../einvoice-tax-rate-map.model';
import { EInvoiceTaxRateMapService } from '../einvoice-tax-rate-map.service';
import {
  buildCreatePayload, buildEditPayload, deleteFingerprint, formatRate, isTaxRateInvalid, isZeroRate, saveFingerprint,
} from '../einvoice-tax-rate-map.util';

/** Dữ liệu mở hộp: `dto` + `command` = dòng đang sửa; `presetRate` = mức điền sẵn từ khung «chưa ánh xạ»; `onRecorded` = nạp lại màn. */
export interface EInvoiceTaxRateMapEditData {
  dto: EInvoiceTaxRateMapDTO | null;
  command: { id: number } | null;
  presetRate?: number | null;
  modulePrefix: string;
  moduleName?: string;
  roleKey: any;
  onRecorded?: () => void;
}

@Component({
  selector: 'app-einvoice-tax-rate-map-edit',
  templateUrl: './einvoice-tax-rate-map-edit.component.html',
  imports: [SharedModule],
  providers: [EInvoiceTaxRateMapService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceTaxRateMapEditComponent extends BaseDialogModuleComponent<EInvoiceTaxRateMapDTO, unknown, EInvoiceTaxRateMapService> implements OnInit, OnDestroy {
  override modulePrefix = 'einvoice-tax-rate-map';

  saving = false;
  /** Hộp đã đóng: không đụng hộp nữa, chỉ nạp lại màn khi lệnh đã ghi. */
  private destroyed = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  typeChoices: { id: number; name: string }[] = [];

  private readonly saveIntent: RequestIntent;
  private readonly removeIntent: RequestIntent;

  /** Dựng hai ô (mức khoá khi sửa; loại không chọn sẵn khi thêm) và hai ý định gửi riêng cho lưu và xoá. */
  constructor(
    dialogRef: MatDialogRef<EInvoiceTaxRateMapEditComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: EInvoiceTaxRateMapEditData,
    injector: Injector,
  ) {
    super(injector, EInvoiceTaxRateMapService, dialogRef);
    const row = data.dto;
    this.saveIntent = this.newIntent(row ? `edit:${row.id}` : 'create');
    this.removeIntent = this.newIntent(`delete:${row?.id ?? 0}`);
    this.form = this.fb.group({
      taxRate: [row?.taxRate ?? data.presetRate ?? null,
        [Validators.required, (c: AbstractControl) => (isTaxRateInvalid(c.value) ? { taxRate: { messageKey: 'einvoice-tax-rate-map.taxRateInvalid' } } : null)]],
      taxRateType: [row?.taxRateType ?? null, [Validators.required]],
    });
    if (row) this.form.get('taxRate')!.disable({ emitEvent: false });
  }

  /** Hộp đang sửa một dòng đã có. */
  get isEdit(): boolean { return !!this.data.dto; }

  /** Tiêu đề hộp: thêm, hoặc sửa kèm mức thuế. */
  get headerTitle(): string {
    return this.data.dto ? this.t('editTitle', { rate: formatRate(this.data.dto.taxRate) }) : this.t('createTitle');
  }

  /** Ghi chú dưới ô mức thuế. */
  get rateNote(): string { return this.t(this.isEdit ? 'taxRateLockedNote' : 'taxRateNote'); }

  /** Mức đang nhập đúng bằng 0 (hiện dải cảnh báo). */
  get zeroRate(): boolean { return isZeroRate(this.form.getRawValue().taxRate); }

  /** Nội dung hộp xác nhận xoá của footer lõi (M3): dòng đầu là câu hỏi, dòng sau là hậu quả. */
  get deleteMessage(): string {
    return `${this.t('deleteTitle', { rate: formatRate(this.data.dto?.taxRate) })}\n${this.t('deleteMessage')}`;
  }

  /** Dựng danh mục sáu loại và tuỳ chọn của hai ô. */
  ngOnInit(): void {
    this.typeChoices = TAX_RATE_TYPES.map((id) => ({ id, name: this.t(`type.${id}`) }));
    this.controlOptions = {
      taxRate: new ControlOptions({ form: this.form, key: 'taxRate', label: `${this.modulePrefix}.taxRate`, required: true, disabled: this.isEdit }),
      taxRateType: new ControlOptions({ form: this.form, key: 'taxRateType', label: `${this.modulePrefix}.taxRateType`, required: true }),
    };
  }

  /** Ghi nhớ hộp đã đóng. */
  ngOnDestroy(): void { this.destroyed = true; }

  /** Đổi vai trò (khách sạn khác): đóng hộp, không cho ghi nhầm. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.close();
  }

  /** Lưu chuẩn của hộp cho `g-dialog-footer`. */
  override saveApi = (_isEdit: boolean): any => {
    if (!this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.send();
  };

  /** Xoá (footer lõi đã hỏi xác nhận). Thành công / dòng không còn ⇒ báo rồi đóng (lưới tải lại); bị từ chối ⇒ footer báo câu máy chủ, giữ hộp. */
  override deleteApi = (done: (res: any) => void): void => {
    const row = this.data.dto;
    if (!row) { done(null); return; }
    const attempt = this.removeIntent.next(deleteFingerprint(row.id));
    this.saving = true;
    this.service.removeMap(row.id, attempt.requestId).subscribe({
      next: (res) => {
        const outcome = readCommandOutcome(res);
        if (outcome.settled) this.removeIntent.settle(attempt.requestId);
        else if (outcome.rejected) this.removeIntent.reject(attempt.requestId);
        this.saving = false;
        if (this.destroyed) {
          if (outcome.ok) this.data.onRecorded?.();
          return;
        }
        if (outcome.ok) {
          done(() => { this.gSnack.success({ title: this.t('deleted', { rate: formatRate(row.taxRate) }) }); this.close(res); });
        } else if (outcome.code === EINVOICE_TAX_RATE_MAP_CODES.NotFound) {
          done(() => { this.gSnack.warn({ title: outcome.message }); this.close(res); });
        } else {
          done(res);
        }
        this.cdr.markForCheck();
      },
      error: () => { this.saving = false; done(null); this.cdr.markForCheck(); },
    });
  };

  /** Gửi lệnh thêm / sửa một lần theo `requestId` của ý định; trả phong bì để footer đóng hộp, null = giữ hộp (câu ở đầu thân). */
  private async send(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    try {
      const raw = this.form.getRawValue();
      const row = this.data.dto;
      const draft: CreateEInvoiceTaxRateMapPayload | EditEInvoiceTaxRateMapPayload = row ? buildEditPayload(row, raw, '') : buildCreatePayload(raw, '');
      const attempt = this.saveIntent.next(saveFingerprint(draft));
      const payload = { ...draft, requestId: attempt.requestId };
      const res = await firstValueFrom(row ? this.service.editMap(payload as EditEInvoiceTaxRateMapPayload) : this.service.createMap(payload));
      const outcome = readCommandOutcome(res);
      if (outcome.settled) this.saveIntent.settle(attempt.requestId);
      else if (outcome.rejected) this.saveIntent.reject(attempt.requestId);
      const saved = { ...res, message: this.t(row ? 'edited' : 'added', { rate: formatRate(payload.taxRate) }) };
      if (this.destroyed) {   // hộp đóng giữa lúc gửi: lần chờ đã khép / bỏ ở trên; đã ghi thì nạp lại màn
        if (outcome.ok) this.data.onRecorded?.();
        return null;
      }
      if (outcome.duplicate) {
        // Kết quả cũ là ẢNH CHỤP lúc ghi, có thể khác dữ liệu hiện tại ⇒ không báo «đã lưu»: cảnh báo, giữ hộp, nạp lại màn.
        this.data.onRecorded?.();
        this.topNote = { tone: 'warn', text: this.t('duplicateCheck') };
        return null;
      }
      if (outcome.ok) return saved;
      // ô số và ô chọn của lõi không hiện lỗi máy chủ dưới ô ⇒ mọi câu chặn nằm ở đầu thân, giữ giá trị đã nhập
      if (outcome.code === EINVOICE_TAX_RATE_MAP_CODES.NotFound) this.data.onRecorded?.();
      this.topNote = { tone: 'error', text: outcome.message || this.t('saveFailed') };
      return null;
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Ý định gửi theo người dùng + khách sạn + việc. */
  private newIntent(scope: string): RequestIntent {
    return new RequestIntent(appSessionStorage, pendingKey('einvoice-tax-rate-map', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope));
  }

  /** Dịch một khoá i18n của module (tự nối `modulePrefix`). */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
