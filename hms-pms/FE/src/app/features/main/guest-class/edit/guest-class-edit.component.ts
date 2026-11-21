// edit/guest-class-edit.component.ts — M2 «Hộp thêm / sửa hạng khách» (screens.yaml GuestClassForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens GuestClassDeleteConfirm / GuestClassDeactivateConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). Điểm riêng so với khuôn CRUD:
//   • M3 XOÁ: nút «Xóa» tự dựng ở slot [ng-left] của footer (footer lõi mở hộp xác nhận TRƯỚC khi gọi deleteApi, còn M3 phải ĐẾM tham chiếu TRƯỚC — R-01-02-9): CountReferences > 0 ⇒ báo
//     «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hiện hộp xác nhận; = 0 ⇒ hộp xác nhận (ConfirmationDialog lõi, danger) → Delete. BE Delete tự đếm lại (không tin giao diện).
//   • M4 NGỪNG SỬ DỤNG: `saveApi` đếm tham chiếu khi Sửa mà Trạng thái bật → tắt (R-01-02-8, BR-M01-039): > 0 ⇒ hộp cảnh báo (variant warn, «Xác nhận» / «Từ chối») kèm số theo từng bảng; Từ chối ⇒ không ghi, giữ hộp.
//     Máy chủ KHÔNG ép cờ xác nhận (decisions #6) — bước này chỉ ở giao diện.
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-02-5): BE chỉ trả `Message` («Mã hạng khách 'X' đã tồn tại» / «Tên hạng khách 'X' đã tồn tại») ⇒ tách theo tiền tố (decisions #16).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import {
  GUEST_CLASS_CODE_PATTERN, GUEST_CLASS_DUPLICATE_CODE_PREFIX, GUEST_CLASS_DUPLICATE_NAME_PREFIX,
  GuestClassCommand, GuestClassDTO, GuestClassReferenceCountDTO,
} from '../guest-class.model';
import { GuestClassService } from '../guest-class.service';

/**
 * Kiểm «không chỉ toàn khoảng trắng» cho ô bắt buộc: `Validators.required` của Angular cho qua chuỗi toàn khoảng trắng, trong khi BE cắt khoảng trắng đầu / cuối RỒI mới kiểm (BR-M01-047) và sẽ báo «không được để trống».
 * Tham số: `control` ô cần kiểm. Trả về: `{ required: true }` khi có chuỗi nhưng cắt xong rỗng (ô nhập báo «Thông tin này bắt buộc» như ô trống), ngược lại `null`. Dấu * của ô vẫn do `Validators.required` đi kèm cấp.
 */
export function notBlankValidator(control: AbstractControl): ValidationErrors | null {
  const v = control.value;
  return typeof v === 'string' && v.length > 0 && v.trim().length === 0 ? { required: true } : null;
}

/**
 * Kiểm tập ký tự của Mã trên giá trị ĐÃ cắt khoảng trắng đầu / cuối (BR-M01-047, BR-M01-048): chỉ chữ không dấu, chữ số, `_`, `-`. Tham số: `control` ô Mã.
 * Trả về: `{ codeFormat: true }` khi sai tập ký tự, ngược lại `null` (rỗng để `Validators.required` lo). Dùng khoá riêng thay `Validators.pattern` để hiện ĐÚNG câu «Mã chỉ gồm…» dưới ô (PRD 5.4) thay câu chung «Thông tin không đúng định dạng».
 */
export function codeFormatValidator(control: AbstractControl): ValidationErrors | null {
  const v = typeof control.value === 'string' ? control.value.trim() : '';
  return v === '' || GUEST_CLASS_CODE_PATTERN.test(v) ? null : { codeFormat: true };
}

@Component({
  selector: 'app-guest-class-edit',
  templateUrl: './guest-class-edit.component.html',
  imports: [SharedModule],
  providers: [GuestClassService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestClassEditComponent
  extends BaseDialogModuleComponent<GuestClassDTO, GuestClassCommand, GuestClassService>
  implements OnInit {

  override modulePrefix = 'guest-class';

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Nổi bật tắt sẵn, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<GuestClassEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: GuestClassCommand; dto: GuestClassDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, GuestClassService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlankValidator, Validators.maxLength(50), codeFormatValidator]],   // R-01-02-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -)
      name: [null, [Validators.required, notBlankValidator, Validators.maxLength(200)]],                        // R-01-02-2 · BR-M01-003/047 · model.yaml Name (≤ 200)
      note: [null, Validators.maxLength(2000)],                                                                  // R-01-02-10 · BR-M01-019 · model.yaml Note (≤ 2000, tuỳ chọn)
      isHighlighted: [false],                                                                                    // R-01-02-12 · mặc định tắt
      status: [true],                                                                                            // R-01-02-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: dựng `controlOptions` rồi nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-02 luồng Sửa bước 1) và đổ vào form; không có dto ⇒ để trống (Thêm mới). */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      GuestClassCommand,
    );
  }

  /** Id hạng khách đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveGuestClass`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng,
   * hoặc `null` khi màn tự xử lý (lỗi dưới ô, người dùng Từ chối M4) — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveGuestClass(isEdit);
  };

  /**
   * Ghi hạng khách: Sửa mà Trạng thái bật → tắt thì đếm tham chiếu và (nếu > 0) hỏi M4 TRƯỚC; rồi gọi Create / Edit. Lỗi trùng Mã / Tên của BE được đặt dưới đúng ô (trả `null`); lỗi khác trả nguyên phong bì để footer toast cảnh báo.
   * Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4; đặt lỗi `server` lên ô `code` / `name`.
   */
  private async saveGuestClass(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (isEdit && this.data?.dto?.status === true && value.status === false) {
      const check = await this.checkDeactivate(this.recordId);
      if (check !== 'proceed') return check === 'declined' ? null : check;   // Từ chối ⇒ không ghi, giữ hộp (R-01-02-8); không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed)
    }
    const res = await firstValueFrom(isEdit ? this.service.edit(value) : this.service.create(value));
    const m = this.responseAdapter.mutation(res);
    if (!m.ok && this.placeDuplicateError(m.message)) return null;
    return res;
  }

  /**
   * M4 — đếm tham chiếu của hạng đang sửa và, khi còn tham chiếu, hỏi người dùng có vẫn ngừng sử dụng không (BR-M01-039). Tham số: `id` hạng khách. Gọi CountReferences (Index).
   * Trả về: `'proceed'` (không còn tham chiếu, hoặc đã Xác nhận) · `'declined'` (Từ chối) · phong bì lỗi `{ status: false, message }` khi không đếm được (không ghi gì).
   */
  private async checkDeactivate(id: number): Promise<'proceed' | 'declined' | { status: boolean; message: string }> {
    const res = await firstValueFrom(this.service.countReferences(id));
    const m = this.responseAdapter.mutation(res);
    if (!m.ok) return this.errorResult(m.message ?? this.translate.instant('base.msg-not-data'));
    const items = this.responseAdapter.payload<GuestClassReferenceCountDTO[]>(res) ?? [];
    const total = this.sumReferences(items);
    if (total === 0) return 'proceed';
    return (await this.confirmDeactivate(items, total)) ? 'proceed' : 'declined';
  }

  /**
   * Mở hộp M4 «Cảnh báo ngừng sử dụng khi còn tham chiếu» (ConfirmationDialog lõi, variant warn, dialog-md): «Bản ghi đang được N bản ghi khác sử dụng» + số theo từng bảng, nút Xác nhận / Từ chối (PRD §12).
   * Tham số: `items` các bảng còn tham chiếu; `total` tổng. Trả về: true khi người dùng Xác nhận.
   */
  private async confirmDeactivate(items: GuestClassReferenceCountDTO[], total: number): Promise<boolean> {
    const data: ConfirmationDialogData = {
      title: this.translate.instant('guest-class.confirm.deactivate.title'),
      message: [
        this.translate.instant('guest-class.confirm.deactivate.summary', { n: total }),
        ...items.map((i) => this.translate.instant('guest-class.confirm.deactivate.line', { table: this.referenceTableLabel(i.tableName), n: i.count })),
      ].join('\n'),
      variant: 'warn',
      okLabel: this.translate.instant('guest-class.confirm.deactivate.ok'),
      cancelLabel: this.translate.instant('guest-class.confirm.deactivate.cancel'),
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  /**
   * Đặt lỗi TRÙNG dưới đúng ô theo tiền tố câu của BE (R-01-02-5): «Mã hạng khách …» ⇒ ô Mã, «Tên hạng khách …» ⇒ ô Tên. Tham số: `message` câu lỗi của BE.
   * Trả về: true khi đã đặt lỗi lên một ô (khoá `server`, tự xoá khi người dùng sửa giá trị ô); false khi câu không phải lỗi trùng (để footer toast chung). Tác dụng phụ: đánh dấu ô đã chạm để hiện lỗi.
   */
  private placeDuplicateError(message?: string): boolean {
    const field = message?.startsWith(GUEST_CLASS_DUPLICATE_CODE_PREFIX) ? 'code' : message?.startsWith(GUEST_CLASS_DUPLICATE_NAME_PREFIX) ? 'name' : null;
    const control = field ? this.form.get(field) : null;
    if (!field || !control) return false;
    control.setErrors({ ...(control.errors ?? {}), server: message });
    control.markAsTouched();
    this.cdr.markForCheck();
    return true;
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Bấm «Xóa» (nút ở slot [ng-left] của footer): đếm tham chiếu TRƯỚC (M3, R-01-02-9). Còn tham chiếu ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG mở hộp xác nhận; không còn ⇒ mở hộp xác nhận xoá.
   * Không đếm được (BE báo lỗi) ⇒ toast câu của BE và không xoá. Tác dụng phụ: gọi CountReferences; bật / tắt cờ `isProcess.deleteProcess` (nút quay).
   */
  confirmDelete(): void {
    const id = this.recordId;
    if (!id) return;
    this.isProcess.deleteProcess = true;
    this.service.countReferences(id).subscribe({
      next: (res) => {
        this.isProcess.deleteProcess = false;
        const m = this.responseAdapter.mutation(res);
        if (!m.ok) { this.gSnack.warn({ title: m.message ?? '' }); return; }
        const total = this.sumReferences(this.responseAdapter.payload<GuestClassReferenceCountDTO[]>(res) ?? []);
        if (total > 0) { this.gSnack.warn({ title: this.translate.instant('guest-class.deleteBlocked', { n: total }) }); return; }
        this.openDeleteConfirm(id);
      },
      error: () => { this.isProcess.deleteProcess = false; },   // errorInterceptor đã báo lỗi HTTP
    });
  }

  /** Mở hộp M3 «Xác nhận xoá» (ConfirmationDialog lõi, variant danger, dialog-sm); người dùng đồng ý ⇒ `deleteRecord(id)`. Tham số: `id` hạng khách. */
  private openDeleteConfirm(id: number): void {
    const data: ConfirmationDialogData = {
      title: this.translate.instant('guest-class.confirm.delete.title'),
      message: this.translate.instant('guest-class.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' }),
      variant: 'danger',
      okLabel: this.translate.instant('button.delete'),
      cancelLabel: this.translate.instant('button.cancel'),
      okIcon: 'delete_outline',
    };
    this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] })
      .afterClosed().subscribe((ok: boolean) => { if (ok) this.deleteRecord(id); });
  }

  /**
   * Xoá THẬT hạng khách (DELETE /Delete/{id}, quyền Delete): thành công ⇒ toast «Xóa thành công» và đóng hộp Sửa (danh sách tự tải lại); BE từ chối (vd khách vừa gán hạng giữa lúc đếm và lúc xoá — PRD 9.10) ⇒ toast câu của BE, giữ hộp.
   * Tham số: `id` hạng khách. Tác dụng phụ: gọi mạng; bật / tắt `isProcess.deleteProcess`; đóng hộp khi xoá được.
   */
  private deleteRecord(id: number): void {
    this.isProcess.deleteProcess = true;
    this.service.delete(id).subscribe({
      next: (res) => {
        this.isProcess.deleteProcess = false;
        const m = this.responseAdapter.mutation(res);
        if (!m.ok) { this.gSnack.warn({ title: m.message ?? '' }); return; }
        this.gSnack.success({ title: this.translate.instant('base.msg-delete-success') });
        this.close(res);
      },
      error: () => { this.isProcess.deleteProcess = false; },
    });
  }

  // ── TIỆN ÍCH ────────────────────────────────────────────────────────────────

  /** Cộng tổng số bản ghi tham chiếu của mọi bảng. Tham số: `items` kết quả CountReferences. Trả về: tổng (0 khi rỗng). */
  private sumReferences(items: GuestClassReferenceCountDTO[]): number {
    return items.reduce((sum, i) => sum + (i.count ?? 0), 0);
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `guest-class.refTable.<tableName>` (vd Customer → «Khách hàng»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `guest-class.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
