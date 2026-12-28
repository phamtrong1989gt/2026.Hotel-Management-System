// edit/complaint-category-edit.component.ts — M2 «Hộp thêm / sửa loại khiếu nại» (screens.yaml ComplaintCategoryForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens ComplaintCategoryDeleteConfirm /
// ComplaintCategoryDeactivateConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent). KHÔNG luật xác nhận đổi tên (không cờ phụ, F-01-06). M6 (hàng loạt) nằm ở màn danh sách.
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"` (footer 2.3.0): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn
//     (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện) — R-01-06-9, R-01-06-10.
//   • M4 NGỪNG SỬ DỤNG (R-01-06-8, BR-M01-039): `saveApi` khi Sửa mà Trạng thái bật → tắt VÀ còn tham chiếu ⇒ hộp cảnh báo (variant warn, «Xác nhận» / «Từ chối») nêu tổng N + số theo từng bảng; Xác nhận ⇒ Edit;
//     Từ chối ⇒ không ghi, giữ hộp. Máy chủ KHÔNG ép cờ này (api.yaml Edit) — bước chỉ ở giao diện. Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed).
//   • M3 + M4 dùng helper LÕI `createCountConfirm()` (`@ui/dialogs/count-confirm/count-confirm.factory`, recipe fe-patterns §B24): `deleteGate` cho M3, `inDialog` cho M4 — module chỉ khai «gọi API đếm nào» + tiền tố khoá i18n.
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-06-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô
//     (KHÔNG tách tiền tố câu, KHÔNG `<mat-error>` tay).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(COMPLAINT_CATEGORY_CODE_PATTERN, 'complaint-category.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng)
//     lấy từ `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import {
  COMPLAINT_CATEGORY_CODE_PATTERN,
  ComplaintCategoryCommand, ComplaintCategoryDTO,
} from '../complaint-category.model';
import { ComplaintCategoryService } from '../complaint-category.service';
import { openNote } from '../../../shared/open-usage.util';

@Component({
  selector: 'app-complaint-category-edit',
  templateUrl: './complaint-category-edit.component.html',
  imports: [SharedModule],
  providers: [ComplaintCategoryService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintCategoryEditComponent
  extends BaseDialogModuleComponent<ComplaintCategoryDTO, ComplaintCategoryCommand, ComplaintCategoryService>
  implements OnInit {

  override modulePrefix = 'complaint-category';

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<ComplaintCategoryEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: ComplaintCategoryCommand; dto: ComplaintCategoryDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, ComplaintCategoryService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(COMPLAINT_CATEGORY_CODE_PATTERN, 'complaint-category.codeFormat')]],   // R-01-06-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); ct-textbox tự hiện câu «Mã chỉ gồm…» dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                                                                       // R-01-06-2 · BR-M01-003/047 · model.yaml Name (≤ 200)
      status: [true],                                                                                                                                                // R-01-06-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-06 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ để trống (Thêm mới). */
  ngOnInit() {
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-01-06-6; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      ComplaintCategoryCommand,
    );
  }

  /** Id loại khiếu nại đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (review A-140 nhóm 2 mục 1 / 2, lessons #25 — khuôn booking-status-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi loại khiếu nại và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('complaint-category.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveStatus`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên mang `field` ⇒
   * footer đặt lỗi dưới đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đã đổi ⇒ không gửi Thêm / Sửa (lessons #25)
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveStatus(isEdit);
  };

  /**
   * Ghi loại khiếu nại. Thêm mới ⇒ Create. Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì `refConfirm.inDialog` đếm tham chiếu MỘT lần; còn tham chiếu ⇒ hộp M4
   * (khoá i18n `complaint-category.confirm.deactivate.*`, mỗi dòng «bảng: số») — Từ chối ⇒ trả null (không ghi, giữ hộp, không toast); không đếm được ⇒ trả phong bì lỗi (KHÔNG ghi, fail-closed); Xác nhận / không còn tham chiếu ⇒ Edit.
   * Trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi trùng Mã / Tên (BE gắn `field`) ⇒ footer đặt lỗi dưới đúng ô `code` / `name`; lỗi khác ⇒ footer toast cảnh báo. Tham số: `isEdit`.
   * Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveStatus(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (!isEdit) return firstValueFrom(this.service.create(value));

    const deactivating = this.data?.dto?.status === true && value.status === false;
    if (deactivating) {
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(this.recordId),
        i18nPrefix: 'complaint-category.confirm.deactivate',
        lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count, open: openNote((k, p) => this.translate.instant(k, p), 'complaint-category.confirm.openNote', row) }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (gate.outcome === 'cancelled') return null;                          // Từ chối M4 ⇒ không ghi, giữ hộp (R-01-06-8)
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    return this.submitEdit(value);
  }

  /**
   * Gửi Sửa kèm mốc khoá lạc quan (A-140 C2): `expectedUpdatedDate` đọc từ `data.dto` ở LÚC GỬI — sau «Lưu» giữ hộp, footer đã thay `data.dto` bằng bản vừa lưu (phản hồi Edit có `id`) nên lần lưu sau mang mốc MỚI.
   * Máy chủ báo ERR-STATE (`field = ExpectedUpdatedDate`: người khác đã sửa / bật-tắt hàng loạt từ lúc mở hộp) ⇒ NẠP LẠI bản mới nhất (GetById qua `ngOnInit`; bỏ giá trị đang gõ — «tải lại rồi làm lại»)
   * và trả NGUYÊN phong bì: ô `expectedUpdatedDate` không có trên form nên footer toast câu của máy chủ, giữ hộp. Tham số: `value` thân lệnh từ form. Trả về: phong bì của Edit. Tác dụng phụ: PUT Edit; có thể GET GetById.
   */
  private async submitEdit(value: object): Promise<any> {
    const res = await firstValueFrom(this.service.edit(withEditStamp(value, this.data?.dto) as any));
    if (isStaleReply(this.responseAdapter.mutation(res))) this.ngOnInit();
    return res;
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-06-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };   // khách sạn đã đổi ⇒ không đếm, không mở hộp xoá
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'complaint-category.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên loại khiếu nại đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('complaint-category.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `complaint-category.refTable.<tableName>` (vd Complaint → «Khiếu nại»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `complaint-category.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
