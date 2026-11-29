// edit/partner-edit.component.ts — M2 «Hộp thêm / sửa đối tác» (screens.yaml PartnerForm, form-dialog dual, dialog-lg) + M3 xác nhận xoá (hộp chuẩn của chân hộp) + mở M4 cảnh báo trùng.
// Tám ô, hai nhóm: «Thông tin chính» Nhóm nguồn khách* (ĐẦU TIÊN), Mã*, Tên*, Mã số thuế; «Liên hệ và trạng thái» Điện thoại, Email, Địa chỉ, Trạng thái (bật sẵn — R-03-02-18).
//   • Ô Nhóm = `ct-select-for-api` (ct-field `select-api` không nhận danh sách ban đầu): 10 nhóm đang Sử dụng nạp sẵn, gõ ≥ 2 ký tự tìm tiếp; Sửa hiện tên nhóm đang gắn kể cả đã Ngừng. Không có nhóm nào ⇒ ghi chú dưới ô.
//   • CẢNH BÁO MỀM dưới ô (R-03-02-13; không khoá Lưu, bỏ với đối tác mặc định); EMAIL (R-03-02-12): sai dạng ⇒ khoá Lưu, riêng email CŨ sai dạng giữ nguyên thì lưu được và hiện cảnh báo.
//   • ĐỐI TÁC MẶC ĐỊNH (R-03-02-24): khoá công tắc Trạng thái + g-note; ẨN nút Xoá.
//   • LƯU hai bước (R-03-02-8…10): gửi chưa xác nhận → máy chủ trả `field = ConfirmWarnings` → FindDuplicates → M4 → «Vẫn tạo mới» / «Vẫn lưu» gửi lại `confirmWarnings = true`; «Dùng đối tác này» đóng cả hộp, không ghi; «Quay lại» giữ form.
//   • M3 XOÁ: móc `[beforeDelete]` đếm CountReferences > 0 ⇒ toast chặn, KHÔNG hỏi xác nhận (R-03-02-20); = 0 ⇒ hộp xác nhận chuẩn → `deleteApi` (R-03-02-21). Máy chủ tự đếm lại.
//   • KHÔNG nút tra cứu mã số thuế (R-03-02-36).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { Observable, firstValueFrom, of } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { isValidEmail } from '@core/utils/contact-rules.util';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import { PARTNER_MAX_LENGTH, PartnerCommand, PartnerDTO, PartnerDuplicate, PartnerGroupOption } from '../partner.model';
import { PartnerService } from '../partner.service';
import {
  DuplicateChoice, buildDuplicateQuery, buildWritePayload, duplicateChoiceOf, duplicateRowsOf, emailRuleBroken, groupOptionsOf, isDuplicateWarning, positiveIntOrNull,
  saveWithDuplicateGate, showsOldEmailWarning, softWarningKeys, willBeDefaultPartner,
} from '../partner.util';
import { PartnerDuplicateComponent } from '../duplicate/partner-duplicate.component';

@Component({
  selector: 'app-partner-edit',
  templateUrl: './partner-edit.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [PartnerService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerEditComponent
  extends BaseDialogModuleComponent<PartnerDTO, PartnerCommand, PartnerService>
  implements OnInit {

  override modulePrefix = 'partner';

  /** URL ô chọn Nhóm nguồn khách. */
  groupApiUrl = '';
  /** Danh sách nhóm BAN ĐẦU của ô chọn. */
  groupOptions$: Observable<PartnerGroupOption[]> = of([]);
  /** TRUE khi máy chủ trả danh sách nhóm đang Sử dụng RỖNG (không phải lỗi tải). */
  noActiveGroup = false;

  private readonly destroyRef = inject(DestroyRef);
  /** «Đếm trước rồi xác nhận» của lõi (recipe fe-patterns §B24). */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef và khai form (ô + validator khớp model.yaml / command BE). `viewedHotelId`, `hotelHasDefault` do màn danh sách truyền. */
  constructor(
    dialogRef: MatDialogRef<PartnerEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: PartnerCommand; dto: PartnerDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; viewedHotelId?: number | null; hotelHasDefault?: boolean | null },
    injector: Injector,
  ) {
    super(injector, PartnerService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      partnerGroupId: [null, [Validators.required]],                                                       // R-03-02-3/4
      code: [null, [Validators.required, notBlank, Validators.maxLength(PARTNER_MAX_LENGTH.code)]],        // R-03-02-4
      name: [null, [Validators.required, notBlank, Validators.maxLength(PARTNER_MAX_LENGTH.name)]],        // R-03-02-6
      taxCode: [null, [Validators.maxLength(PARTNER_MAX_LENGTH.taxCode)]],                                 // R-03-02-11
      phone: [null, [Validators.maxLength(PARTNER_MAX_LENGTH.phone)]],
      email: [null, [Validators.maxLength(PARTNER_MAX_LENGTH.email), (c: AbstractControl) => this.emailShape(c)]],   // R-03-02-12
      address: [null, [Validators.maxLength(PARTNER_MAX_LENGTH.address)]],
      status: [true],                                                                                      // R-03-02-18
    });
  }

  /** Khoá công tắc của đối tác mặc định, nạp bản MỚI NHẤT (GetById — base) rồi nạp danh sách nhóm. */
  ngOnInit() {
    this.groupApiUrl = this.service.groupSearchUrl;
    this.applyDefaultLock();
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { this.applyDefaultLock(); },
      PartnerCommand,
    );
    this.loadGroups();
  }

  /** Đang sửa bản ghi đã có. */
  private get isEditing(): boolean {
    return !!this.recordId;
  }

  /** Id đối tác đang sửa; 0 / undefined khi Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Bản ghi đang sửa là đối tác mặc định (R-03-02-24). */
  get isDefaultRecord(): boolean {
    return this.data?.dto?.isDefault === true;
  }

  /** Đối tác mặc định ⇒ khoá công tắc Trạng thái (giá trị vẫn đi trong `getRawValue()`). */
  private applyDefaultLock(): void {
    if (this.isDefaultRecord) this.form.get('status')?.disable({ emitEvent: false });
  }

  /** Nạp nhóm đang Sử dụng (từ khoá trống) cho ô chọn; lỗi / phản hồi lạ ⇒ danh sách rỗng và KHÔNG báo «chưa có nhóm». */
  private loadGroups(): void {
    this.service.searchGroups('').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const list = this.responseAdapter.mutation(res).ok ? groupOptionsOf(this.responseAdapter.payload<unknown>(res)) : null;
        this.groupOptions$ = of(list ?? []);
        this.noActiveGroup = list !== null && list.length === 0;
        this.cdr.markForCheck();
      },
      error: () => { this.noActiveGroup = false; this.cdr.markForCheck(); },
    });
  }

  // ── Ô NHÓM NGUỒN KHÁCH ──────────────────────────────────────────────────────

  /** Chọn nhóm ⇒ ghi vào ô `partnerGroupId` (mục «chọn nhóm» trống ⇒ null ⇒ «bắt buộc»). */
  onGroupPicked(value: unknown): void {
    const ctrl = this.form.get('partnerGroupId');
    if (!ctrl) return;
    ctrl.setValue(positiveIntOrNull(value));
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
  }

  /** Tên nhóm đang gắn (khi Sửa) để ô hiện đúng tên kể cả nhóm đã Ngừng; đã đổi sang nhóm khác ⇒ null. */
  get selectedGroupLabel(): string | null {
    const dto = this.data?.dto;
    return dto && dto.partnerGroupId === this.form.get('partnerGroupId')?.value ? dto.partnerGroupName : null;
  }

  /** Hiện «Khách sạn chưa có nhóm nguồn khách; hãy tạo nhóm trước» khi không có nhóm nào để chọn và ô còn trống. */
  get showNoGroupNote(): boolean {
    return this.noActiveGroup && !this.form.get('partnerGroupId')?.value;
  }

  /** Câu lỗi dưới ô nhóm (`ct-select-for-api` không phải CVA): lỗi MÁY CHỦ («Nhóm nguồn khách không hợp lệ») hoặc «bắt buộc» sau khi chạm; '' khi hợp lệ. */
  get groupError(): string {
    const ctrl = this.form.get('partnerGroupId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  // ── EMAIL + CẢNH BÁO MỀM ────────────────────────────────────────────────────

  /** Validator email: luật của lõi (`isValidEmail`), miễn khi giữ nguyên email đang lưu (R-03-02-12). */
  private emailShape(control: AbstractControl): ValidationErrors | null {
    return emailRuleBroken(control.value, this.data?.dto?.email, isValidEmail) ? { partnerEmail: { messageKey: 'partner.emailInvalid' } } : null;
  }

  /** Ghi chú dưới ô Email: «Email cũ sai dạng, hãy sửa hoặc xoá» khi chưa đổi email đang lưu sai dạng. */
  get emailNote(): string {
    const dto = this.data?.dto;
    return showsOldEmailWarning(dto?.emailInvalid, dto?.email, this.form.get('email')?.value) ? 'partner.warn.oldEmail' : '';
  }

  /** Khoá i18n cảnh báo mềm của ô MST / Địa chỉ theo giá trị đang nhập (R-03-02-13). */
  get softWarnings(): { taxCode: string; address: string } {
    const raw = this.form.getRawValue();
    const isDefault = willBeDefaultPartner({
      isEdit: this.isEditing,
      recordIsDefault: this.data?.dto?.isDefault,
      code: raw.code,
      hotelHasDefault: this.data?.hotelHasDefault ?? null,
    });
    return softWarningKeys({ taxCode: raw.taxCode, address: raw.address, isDefault });
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp: form hợp lệ ⇒ `savePartner`. Trả về Promise phong bì để chân hộp toast + đóng (lỗi mang `field` được đặt lên đúng ô),
   * hoặc `null` khi người dùng không ghi ở M4 — chân hộp không toast.
   */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.savePartner(isEdit);
  };

  /** Ghi qua cổng cảnh báo trùng (`saveWithDuplicateGate`). Payload ĐỦ trường. «Dùng đối tác này» ⇒ đóng hộp, không ghi. Tác dụng phụ: Create / Edit, FindDuplicates. */
  private async savePartner(isEdit: boolean): Promise<unknown> {
    const payload = buildWritePayload(this.form.getRawValue(), this.data?.viewedHotelId ?? null, isEdit);
    const outcome = await saveWithDuplicateGate({
      send: (confirmWarnings) => {
        const command = { ...payload, confirmWarnings };
        return firstValueFrom(isEdit ? this.service.edit(command) : this.service.create(command));
      },
      isWarning: (res) => isDuplicateWarning(this.responseAdapter.mutation(res)),
      findDuplicates: async () => {
        const res = await firstValueFrom(this.service.findDuplicates(buildDuplicateQuery(payload)));
        return this.responseAdapter.mutation(res).ok ? duplicateRowsOf(this.responseAdapter.payload<unknown>(res)) : [];
      },
      ask: (rows) => this.askDuplicate(rows, isEdit),
    });
    if (outcome.kind === 'response') return outcome.response;
    if (outcome.kind === 'use-existing') this.close();
    return null;
  }

  /** Mở M4 (`dialog-lg`, Esc / nền không đóng) và chờ lựa chọn. */
  private async askDuplicate(rows: PartnerDuplicate[], isEdit: boolean): Promise<DuplicateChoice> {
    const ref = this.dialog.open(PartnerDuplicateComponent, { data: { rows, isEdit }, panelClass: 'dialog-lg', disableClose: true, autoFocus: false });
    return duplicateChoiceOf(await firstValueFrom(ref.afterClosed()), isEdit);
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /** Móc KIỂM TRƯỚC của chân hộp (`[beforeDelete]`): còn tham chiếu ⇒ chặn kèm «Không thể xoá vì đã có N bản ghi khác sử dụng»; không đếm được ⇒ chặn. */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id || this.isDefaultRecord) return { ok: false };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'partner.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn (M3): nêu Tên đối tác + hậu quả. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('partner.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }
}
