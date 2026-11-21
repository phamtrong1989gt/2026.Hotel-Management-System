// edit/guest-class-edit.component.ts — M2 «Hộp thêm / sửa hạng khách» (screens.yaml GuestClassForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens GuestClassDeleteConfirm / GuestClassDeactivateConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). Điểm riêng so với khuôn CRUD:
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"` (footer 2.3.0): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện).
//   • M4 NGỪNG SỬ DỤNG: `saveApi` đếm tham chiếu khi Sửa mà Trạng thái bật → tắt (R-01-02-8, BR-M01-039): > 0 ⇒ hộp cảnh báo (variant warn, «Xác nhận» / «Từ chối») kèm số theo từng bảng; Từ chối ⇒ không ghi, giữ hộp.
//     Máy chủ KHÔNG ép cờ xác nhận (decisions #6) — bước này chỉ ở giao diện.
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-02-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô
//     (KHÔNG tách tiền tố câu, KHÔNG `<mat-error>` tay — thay cách vòng của decisions #16, xem `_pending/2026-11-21_GuestClass_loi-trung-ma-ten-…`).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(GUEST_CLASS_CODE_PATTERN, 'guest-class.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng) lấy từ
//     `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô (KHÔNG `<mat-error>` tay, KHÔNG validator cục bộ — gỡ hai hàm trùng với MeasureUnit).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import {
  GUEST_CLASS_CODE_PATTERN,
  GuestClassCommand, GuestClassDTO, GuestClassReferenceCountDTO,
} from '../guest-class.model';
import { GuestClassService } from '../guest-class.service';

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
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(GUEST_CLASS_CODE_PATTERN, 'guest-class.codeFormat')]],   // R-01-02-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); validator CHUNG của lõi mang câu «Mã chỉ gồm…» — ct-textbox tự hiện dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                                                          // R-01-02-2 · BR-M01-003/047 · model.yaml Name (≤ 200)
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
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveGuestClass`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên mang `field` ⇒ footer đặt lỗi dưới đúng ô, không toast, giữ hộp),
   * hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveGuestClass(isEdit);
  };

  /**
   * Ghi hạng khách: Sửa mà Trạng thái bật → tắt thì đếm tham chiếu và (nếu > 0) hỏi M4 TRƯỚC; rồi gọi Create / Edit và trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi trùng Mã / Tên (BE gắn `field`) ⇒ footer
   * đặt lỗi dưới đúng ô `code` / `name`; lỗi khác ⇒ footer toast cảnh báo. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveGuestClass(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (isEdit && this.data?.dto?.status === true && value.status === false) {
      const check = await this.checkDeactivate(this.recordId);
      if (check !== 'proceed') return check === 'declined' ? null : check;   // Từ chối ⇒ không ghi, giữ hộp (R-01-02-8); không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed)
    }
    return firstValueFrom(isEdit ? this.service.edit(value) : this.service.create(value));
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

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-02-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed). Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    const res = await firstValueFrom(this.service.countReferences(id));
    const m = this.responseAdapter.mutation(res);
    if (!m.ok) return { ok: false, message: m.message ?? '' };
    const total = this.sumReferences(this.responseAdapter.payload<GuestClassReferenceCountDTO[]>(res) ?? []);
    return total > 0 ? { ok: false, message: this.translate.instant('guest-class.deleteBlocked', { n: total }) } : { ok: true };
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên hạng khách đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('guest-class.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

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
