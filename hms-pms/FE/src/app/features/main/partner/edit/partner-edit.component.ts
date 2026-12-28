// edit/partner-edit.component.ts — M2 «Hộp thêm / sửa đối tác» (screens.yaml PartnerForm, form-dialog dual, dialog-lg) + M3 xác nhận xoá (hộp chuẩn của chân hộp) + mở M4 cảnh báo trùng.
// Tám ô, hai nhóm: «Thông tin chính» Nhóm nguồn khách* (ĐẦU TIÊN), Mã*, Tên*, Mã số thuế; «Liên hệ và trạng thái» Điện thoại, Email, Địa chỉ, Trạng thái (bật sẵn — R-03-02-18).
//   • Ô Nhóm = `ct-select-for-api` (ct-field `select-api` không nhận danh sách ban đầu): 10 nhóm đang Sử dụng nạp sẵn, gõ ≥ 2 ký tự tìm tiếp; Sửa hiện tên nhóm đang gắn kể cả đã Ngừng. Không có nhóm nào ⇒ ghi chú dưới ô.
//   • CẢNH BÁO MỀM dưới ô (R-03-02-13; không khoá Lưu, bỏ với đối tác mặc định); EMAIL (R-03-02-12): sai dạng ⇒ khoá Lưu, riêng email CŨ sai dạng giữ nguyên thì lưu được và hiện cảnh báo.
//   • ĐỐI TÁC MẶC ĐỊNH (R-03-02-24): khoá công tắc Trạng thái + g-note; ẨN nút Xoá.
//   • LƯU hai bước (R-03-02-8…10): gửi chưa xác nhận → máy chủ trả `field = ConfirmWarnings` → FindDuplicates → M4 → «Vẫn tạo mới» / «Vẫn lưu» gửi lại `confirmWarnings = true`; «Dùng đối tác này» đóng cả hộp, không ghi; «Quay lại» giữ form.
//   • M3 XOÁ: móc `[beforeDelete]` đếm CountReferences > 0 ⇒ toast chặn, KHÔNG hỏi xác nhận (R-03-02-20); = 0 ⇒ hộp xác nhận chuẩn → `deleteApi` (R-03-02-21). Máy chủ tự đếm lại.
//   • KHÔNG nút tra cứu mã số thuế (R-03-02-36).
//   • KHOÁ LẠC QUAN (A-140 C2, A-141): lệnh Sửa mang `expectedUpdatedDate` (`withEditStamp` đọc `data.dto` LÚC GỬI); máy chủ trả ERR-STATE ⇒ toast + nạp lại bản ghi, không đóng hộp.
//   • ĐỔI KHÁCH SẠN khi hộp đang mở (lessons #25): `hotelChanged` ⇒ chặn Lưu / Xoá kèm câu `partner.hotelChanged`.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { firstValueFrom, map, Observable, of } from 'rxjs';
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
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import type { ContextChange } from '@core/services/role-context.service';
import { onlyOpenUsage } from '../../../shared/open-usage.util';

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

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef và khai form (ô + validator khớp model.yaml / command BE). `hotelHasDefault` do màn danh sách truyền. */
  constructor(
    dialogRef: MatDialogRef<PartnerEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: PartnerCommand; dto: PartnerDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; hotelHasDefault?: boolean | null },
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
    if (this.isEditing) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-03-02-37; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { this.applyDefaultLock(); },
      PartnerCommand,
    );
    this.loadGroups();
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (lessons #25 — khuôn floor-edit) ─────────────────────────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho chân hộp (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('partner.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo chân hộp kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /** Đang sửa bản ghi đã có. */
  get isEditing(): boolean {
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

  /**
   * Móc của luồng lưu của `g-dialog-footer` (`[jumpToInvalid]`, lõi tìm bằng `dialogRef.componentInstance`): bấm Lưu khi form còn ô lỗi ⇒ lõi `markAllAsTouched()`, gọi móc này, chờ MỘT khung hình rồi cuộn + focus
   * ô lỗi đầu. Ô «Nhóm nguồn khách» (`ct-select-for-api`) chỉ mang lớp `ng-invalid` khi nhận `[errorText]` ở lần vẽ kế ⇒ móc ép vẽ lại hộp NGAY để lần tìm sau khung hình thấy ô này (đứng đầu hộp).
   * Tác dụng phụ: `detectChanges()` của hộp. Hộp không có phần đóng được (accordion / tab) nên không cần mở phần nào.
   */
  beforeFocusInvalid(): void {
    this.cdr.detectChanges();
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
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.savePartner(isEdit);
  };

  /**
   * Ghi qua cổng cảnh báo trùng (`saveWithDuplicateGate`). Payload ĐỦ trường; Sửa mang mốc `expectedUpdatedDate` đọc từ `data.dto` LÚC GỬI (A-140 C2). «Dùng đối tác này» ⇒ đóng hộp, không ghi.
   * ERR-STATE ⇒ `reloadAfterStale`. Khách sạn đổi trong lúc hỏi M4 ⇒ không gửi lần hai. Tác dụng phụ: Create / Edit, FindDuplicates.
   */
  private async savePartner(isEdit: boolean): Promise<unknown> {
    const payload = buildWritePayload(this.form.getRawValue(), null, isEdit);
    if (isEdit && this.data?.dto?.status === true && payload.status === false) {
      const id = this.recordId;
      // R-03-02-38 (A-241): còn đơn đặt phòng ĐANG MỞ ⇒ nêu số đơn, hỏi trước khi Ngừng sử dụng; không còn ⇒ lưu thẳng.
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(id).pipe(map(onlyOpenUsage)),
        i18nPrefix: 'partner.confirm.deactivate',
        titleParams: { name: this.data?.dto?.name ?? payload.name },
        lineParams: (row) => ({ n: row.count }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed)
      if (gate.outcome === 'cancelled') return null;
    }
    const outcome = await saveWithDuplicateGate<unknown>({
      send: async (confirmWarnings) => {
        if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc hỏi M4 ⇒ không gửi (lessons #25)
        const command = { ...payload, confirmWarnings };
        return firstValueFrom(isEdit ? this.service.edit(withEditStamp(command, this.data?.dto)) : this.service.create(command));
      },
      isWarning: (res) => isDuplicateWarning(this.responseAdapter.mutation(res)),
      findDuplicates: async () => {
        const res = await firstValueFrom(this.service.findDuplicates(buildDuplicateQuery(payload)));
        return this.responseAdapter.mutation(res).ok ? duplicateRowsOf(this.responseAdapter.payload<unknown>(res)) : [];
      },
      ask: (rows) => this.askDuplicate(rows, isEdit),
    });
    if (outcome.kind === 'response') return isEdit && isStaleReply(this.responseAdapter.mutation(outcome.response)) ? this.reloadAfterStale(outcome.response) : outcome.response;
    if (outcome.kind === 'use-existing') this.close();
    return null;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-140 C2, A-141): đối tác đã bị người khác sửa / bật-tắt hàng loạt / xoá sau lúc mở hộp ⇒ toast câu của máy chủ, NẠP LẠI bản ghi mới nhất (GetById — mốc mới vào `data.dto`, form đổ lại)
   * và trả null (chân hộp không toast «đã lưu», không đóng, không đặt lỗi dưới ô). Đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại». Tham số: `res` phong bì của Edit. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback ⇒ applyDefaultLock)
    this.cdr.markForCheck();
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
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'partner.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn (M3): nêu Tên đối tác + hậu quả. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('partner.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }
}
