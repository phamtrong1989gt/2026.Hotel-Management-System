// einvoice-tax-rate-map-edit.component.ts — M2 «Hộp ánh xạ» (screens.yaml EInvoiceTaxRateMapForm, form-dialog md, một hộp thêm + sửa; F-09-05) + xác nhận xoá M3 của footer lõi. Gen bởi fe-developer.
// Sửa chỉ đổi loại thuế suất (mức thuế khoá — R-09-05-13). Xoá chỉ có trong hộp Sửa (R-09-05-14).
// `requestId` (R-09-05-19): `RequestIntent` RIÊNG cho lưu và cho xoá (hai lệnh khác nhau không dùng chung một mã). Đang gửi ⇒ form `inert`.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import {
  CreateEInvoiceTaxRateMapPayload, EINVOICE_TAX_RATE_MAP_CODES, EInvoiceTaxRateMapDTO, EInvoiceTaxRateMapSaveResultDTO, EditEInvoiceTaxRateMapPayload,
} from '../einvoice-tax-rate-map.model';
import { EInvoiceTaxRateMapService } from '../einvoice-tax-rate-map.service';
import {
  allowedTaxRateTypes, buildCreatePayload, buildEditPayload, deleteFingerprint, formatRate, isTaxRateUnmappable, isZeroRate, pickTaxRateType, saveFingerprint,
} from '../einvoice-tax-rate-map.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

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
  /** Chỉ những loại gán được cho mức đang nhập (R-09-05-6). */
  typeChoices: { id: number; name: string }[] = [];
  private rateSub?: Subscription;
  private langSub?: Subscription;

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
        [Validators.required, (c: AbstractControl) => (isTaxRateUnmappable(c.value) ? { taxRate: { messageKey: 'einvoice-tax-rate-map.taxRateUnmappable' } } : null)]],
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

  /** Ghi chú dưới ô mức thuế khi Thêm. */
  get rateNote(): string { return this.t('taxRateNote'); }

  /** Khi Sửa: mức thuế hiện bằng chữ chỉ đọc (không dựng ô khoá) kèm lý do không đổi được. Là TRƯỜNG dựng ở `buildRateInfo` (lúc mở và khi đổi ngôn ngữ) để `ct-info` không nhận mảng mới mỗi lần kiểm thay đổi. */
  rateInfo: CtInfoOption[] = [];

  /** Mức đang nhập đúng bằng 0 (hiện dải cảnh báo). */
  get zeroRate(): boolean { return isZeroRate(this.form.getRawValue().taxRate); }

  /** Nội dung hộp xác nhận xoá của footer lõi (M3): dòng đầu là câu hỏi, dòng sau là hậu quả. */
  get deleteMessage(): string {
    return `${this.t('deleteTitle', { rate: formatRate(this.data.dto?.taxRate) })}\n${this.t('deleteMessage')}`;
  }

  /** Lọc loại theo mức đang có và dựng tuỳ chọn của hai ô. */
  ngOnInit(): void {
    // Lọc TRƯỚC khi footer chụp giá trị lúc mở (dùng cho «Lưu và thêm mới»).
    this.syncTypes();
    this.buildRateInfo();
    this.rateSub = this.form.get('taxRate')!.valueChanges.subscribe(() => this.syncTypes());
    // Chữ dựng sẵn (tên loại, ghi chú mức khoá) dịch theo ngôn ngữ LÚC DỰNG ⇒ đổi ngôn ngữ khi hộp đang mở thì dựng lại.
    this.langSub = this.translate.onLangChange.subscribe(() => { this.syncTypes(); this.buildRateInfo(); this.cdr.markForCheck(); });
    this.controlOptions = {
      taxRate: new ControlOptions({ form: this.form, key: 'taxRate', label: `${this.modulePrefix}.taxRate`, required: true, disabled: this.isEdit }),
      taxRateType: new ControlOptions({ form: this.form, key: 'taxRateType', label: `${this.modulePrefix}.taxRateType`, required: true }),
    };
  }

  /** Ghi nhớ hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.rateSub?.unsubscribe();
    this.langSub?.unsubscribe();
  }

  /** «Lưu và thêm mới»: mức điền sẵn đã ánh xạ xong ⇒ bỏ trống mức cho bản ghi kế. */
  afterResetForNext(): void {
    this.topNote = null;
    this.form.get('taxRate')!.reset(null);
  }

  /** Dựng dòng chữ chỉ đọc «Mức thuế» của hộp Sửa (mức không đổi khi sửa; chữ dịch theo ngôn ngữ hiện tại). Hộp Thêm ⇒ rỗng. */
  private buildRateInfo(): void {
    const row = this.data.dto;
    this.rateInfo = row ? [{ label: `${this.modulePrefix}.taxRate`, value: formatRate(row.taxRate), hint: this.t('taxRateLockedNote') }] : [];
  }

  /** Danh sách loại theo mức đang nhập: chỉ một loại thì chọn sẵn; loại đang chọn không còn hợp thì bỏ. */
  private syncTypes(): void {
    const allowed = allowedTaxRateTypes(this.form.getRawValue().taxRate);
    this.typeChoices = allowed.map((id) => ({ id, name: this.t(`type.${id}`) }));
    const type = this.form.get('taxRateType')!;
    const next = pickTaxRateType(allowed, type.value);
    if (next !== type.value) type.setValue(next);
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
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
      const row = this.data.dto;   // bản HIỆN TẠI của hộp (đổi sau «Lưu» giữ hộp / sau nạp lại do ERR-STATE) — mốc đọc ở lúc gửi
      const draft: CreateEInvoiceTaxRateMapPayload | EditEInvoiceTaxRateMapPayload = row ? buildEditPayload(row, raw, '') : buildCreatePayload(raw, '');
      const attempt = this.saveIntent.next(saveFingerprint(draft));
      const payload = { ...draft, requestId: attempt.requestId };
      const res = await firstValueFrom(row ? this.service.editMap(payload as EditEInvoiceTaxRateMapPayload) : this.service.createMap(payload));
      const outcome = readCommandOutcome(res);
      if (outcome.settled) this.saveIntent.settle(attempt.requestId);
      else if (outcome.rejected) this.saveIntent.reject(attempt.requestId);
      // Sửa mà loại giữ nguyên: máy chủ không ghi gì ⇒ không báo «đã đổi».
      const unchanged = !!row && payload.taxRateType === row.taxRateType;
      const saved = { ...res, message: this.t(unchanged ? 'unchanged' : row ? 'edited' : 'added', { rate: formatRate(payload.taxRate) }) };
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
      const result = this.responseAdapter.payload<EInvoiceTaxRateMapSaveResultDTO>(res);
      // Footer lõi thay `data.dto` bằng payload CÓ `id` khi «Lưu» giữ hộp ⇒ trả BẢN GHI (`item`, có mốc mới) chứ không phải phong bì kết quả — lần lưu sau đọc đúng mốc (A-145).
      if (outcome.ok) return result?.item ? { ...saved, data: result.item } : saved;
      if (outcome.code === EINVOICE_TAX_RATE_MAP_CODES.ErrState && row) {
        // Khoá lạc quan (A-145): người khác đã đổi dòng sau lúc mở hộp ⇒ nạp lại dòng mới nhất vào hộp (mốc + loại hiện tại) và màn; người dùng chọn lại rồi Lưu.
        await this.reloadRow(row.id, outcome.message || this.t('saveFailed'));
        return null;
      }
      // ô số và ô chọn của lõi không hiện lỗi máy chủ dưới ô ⇒ mọi câu chặn nằm ở đầu thân, giữ giá trị đã nhập
      if (outcome.code === EINVOICE_TAX_RATE_MAP_CODES.NotFound) this.data.onRecorded?.();
      this.topNote = { tone: 'error', text: outcome.message || this.t('saveFailed') };
      return null;
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /**
   * Sau ERR-STATE của Sửa (A-145): đọc lại dòng (`GetById`) ⇒ thay `data.dto` (mốc mới) + đặt ô Loại về giá trị đang lưu, báo câu máy chủ ở đầu thân; nạp lại màn.
   * Hộp đã đóng ⇒ thôi. Dòng không còn / lỗi đọc ⇒ câu lỗi, giữ hộp (Xoá / Lưu sau đó báo «không tồn tại»).
   */
  private async reloadRow(id: number, message: string): Promise<void> {
    this.data.onRecorded?.();
    try {
      const res = await firstValueFrom(this.service.getById(id));
      if (this.destroyed) return;
      const fresh = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<EInvoiceTaxRateMapDTO>(res) : null;
      if (fresh?.id === id) {
        this.data.dto = fresh;
        this.form.patchValue({ taxRateType: fresh.taxRateType });
        this.topNote = { tone: 'warn', text: message };
        return;
      }
      this.topNote = { tone: 'error', text: this.responseAdapter.mutation(res).message || message };
    } catch {
      if (!this.destroyed) this.topNote = { tone: 'error', text: message };
    }
  }

  /** Ý định gửi theo người dùng + khách sạn + việc. */
  private newIntent(scope: string): RequestIntent {
    return new RequestIntent(appSessionStorage, pendingKey('einvoice-tax-rate-map', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope));
  }

  /** Dịch một khoá i18n của module (tự nối `modulePrefix`). */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
