// edit/measure-unit-edit.component.ts — M2 «Hộp thêm / sửa đơn vị tính» (screens.yaml MeasureUnitForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens MeasureUnitDeleteConfirm /
// MeasureUnitDeactivateConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent). Điểm riêng so với khuôn CRUD (cùng khuôn GuestClass, thêm khoá Tên khi đã dùng):
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"` (footer 2.3.0): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn
//     (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện).
//   • TÊN KHOÁ KHI ĐÃ DÙNG (R-01-03-11, dev 2026-12-09; thay hộp M5 «đổi tên» cũ — BỎ HẲN `confirmUnitRename`): hộp SỬA gọi CountReferences CÙNG LÚC GetById; đã có dịch vụ / sản phẩm dùng (tổng > 0) ⇒ ô Tên KHOÁ (biểu tượng khoá) + một dòng ghi chú CỐ ĐỊNH dưới ô
//     (luôn chiếm một dòng nên hộp không đổi chiều cao khi đếm xong); chưa dùng ⇒ mở ô Tên; không đếm được ⇒ giữ khoá (fail-closed, máy chủ vẫn chặn UNIT_NAME_LOCKED). Ô khoá vẫn nằm trong `getRawValue()` nên lệnh Sửa mang đủ Tên. Máy chủ từ chối ở trường Tên ⇒ đếm lại, chép Tên gốc và khoá.
//   • MÃ BẤT BIẾN (R-01-03-6, dev 2026-12-09): hộp SỬA khoá ô Mã (biểu tượng khoá), máy chủ từ chối CODE_IMMUTABLE.
//   • M4 NGỪNG SỬ DỤNG (R-01-03-8, BR-M01-039): cùng `saveApi`, Trạng thái bật → tắt VÀ còn tham chiếu ⇒ hộp cảnh báo (warn, «Xác nhận» / «Từ chối»). Máy chủ KHÔNG ép cờ này (decisions #8) — bước chỉ ở giao diện.
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-03-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô
//     (KHÔNG tách tiền tố câu, KHÔNG `<mat-error>` tay).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(MEASURE_UNIT_CODE_PATTERN, 'measure-unit.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng) lấy từ
//     `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô (KHÔNG `<mat-error>` tay, KHÔNG validator cục bộ — gỡ hai hàm trùng của decisions #29).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import {
  MEASURE_UNIT_CODE_PATTERN,
  UnitCommand, UnitDTO, UnitReferenceCountDTO,
} from '../measure-unit.model';
import { MeasureUnitService } from '../measure-unit.service';
import { deleteBlockedList } from '../measure-unit-references.util';

/** Kết quả đếm tham chiếu dùng cho M4 và khoá ô Tên: `error` có giá trị khi không đếm được (phong bì lỗi để footer toast, KHÔNG ghi); ngược lại `items` (chỉ bảng có count > 0) + `total`. */
interface ReferenceCheck {
  error?: { status: boolean; message: string };
  items: UnitReferenceCountDTO[];
  total: number;
}

/** Trạng thái khoá ô Tên: `none` = mở (Thêm, hoặc Sửa đơn vị CHƯA dùng) · `loading` = đang đếm (khoá tạm) · `locked` = đã có dịch vụ / sản phẩm dùng · `unknown` = không đếm được (giữ khoá, fail-closed). */
type NameLockState = 'none' | 'loading' | 'locked' | 'unknown';

@Component({
  selector: 'app-measure-unit-edit',
  templateUrl: './measure-unit-edit.component.html',
  imports: [SharedModule],
  providers: [MeasureUnitService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class MeasureUnitEditComponent
  extends BaseDialogModuleComponent<UnitDTO, UnitCommand, MeasureUnitService>
  implements OnInit {

  override modulePrefix = 'measure-unit';

  /** Hộp Sửa gọi GetById ⇒ đổ dto MỘT lần khi chi tiết về, không nháy (form-dialog.md T2; dev 2026-12-24 chốt review UX S6). Việc đếm khoá ô Tên (`loadNameLock`) chỉ cần `recordId`, không đọc giá trị đã đổ nên giữ ở `ngOnInit` (test dùng chung `catalog-code-lock` chốt vị trí). */
  protected override readonly patchDtoOnce = true;

  private readonly destroyRef = inject(DestroyRef);

  /** Cờ «hộp đã đóng» — phản hồi đếm về muộn không đụng form đã huỷ. */
  private disposed = false;

  /** Trạng thái khoá ô Tên (R-01-03-11). */
  nameLock: NameLockState = 'none';

  /** Tổng bản ghi (dịch vụ + sản phẩm) dùng đơn vị đang sửa — cho dòng ghi chú khi `nameLock = 'locked'`. */
  referenceTotal = 0;

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<MeasureUnitEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: UnitCommand; dto: UnitDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, MeasureUnitService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(MEASURE_UNIT_CODE_PATTERN, 'measure-unit.codeFormat')]],   // R-01-03-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); validator CHUNG của lõi mang câu «Mã chỉ gồm…» — ct-textbox tự hiện dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(100)]],                                                                          // R-01-03-2 · BR-M01-003/047 · model.yaml Name (≤ 100)
      status: [true],                                                                                          // R-01-03-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: dựng `controlOptions` rồi nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-03 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ để trống (Thêm mới). */
  ngOnInit() {
    this.destroyRef.onDestroy(() => { this.disposed = true; });   // phản hồi đếm về muộn không đụng form đã huỷ
    if (this.isEdit) {
      this.nameLock = 'loading';
      this.form.get('name')?.disable({ emitEvent: false });   // khoá tạm tới khi đếm xong (R-01-03-11) — TRƯỚC initFormWithDto để controlOptions chụp `disabled`
    }
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-01-03-6; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      UnitCommand,
    );
    if (this.isEdit) void this.loadNameLock();
  }

  /** Id đơn vị tính đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7, lessons #25 — khuôn `hotelTurn` của booking-status / `writeGuard` của notification-rule) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('measure-unit.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── KHOÁ LẠC QUAN (A-140 C2) ──────────────────────────────────────────────────

  /**
   * Gửi Sửa kèm `expectedUpdatedDate` = mốc của bản ghi HIỆN TẠI của hộp (`data.dto`: GetById lúc mở; «Lưu» giữ hộp thì footer đã thay bằng bản vừa lưu — phản hồi Edit có `id`).
   * ERR-STATE (máy chủ: «đã được người khác thay đổi», trường `ExpectedUpdatedDate`) ⇒ nạp lại bản MỚI NHẤT vào hộp (GetById) rồi trả phong bì để footer toast câu của máy chủ, giữ hộp.
   * Nạp lại bằng `reloadDetailAfterCreate` của lõi (cùng `detailApi()` như lúc mở, KHÔNG bật lại `dtoPending`): gọi lại `initFormWithDto` sẽ ẨN thân hộp trong lúc chờ chi tiết (nháy) — dev 2026-12-24, rà độc lập R12-F a; như hộp Sửa sản phẩm.
   * Đếm lại khoá ô Tên CHỜ nạp xong để «chép Tên gốc» lấy từ bản MỚI (`data.dto` đã thay).
   * Tham số: `payload` giá trị form (+ cờ riêng của lệnh). Trả về: phong bì Edit. Tác dụng phụ: PUT Edit; có thể GET GetById + GET CountReferences.
   */
  private async submitEdit(payload: Record<string, unknown>): Promise<any> {
    const res = await firstValueFrom(this.service.edit(withEditStamp(payload, this.data?.dto) as unknown as UnitCommand));
    if (isStaleReply(this.responseAdapter.mutation(res))) {
      await this.reloadDetailAfterCreate();
      void this.loadNameLock(true);   // bản mới có thể đã được dùng sau lúc mở hộp
    } else {
      this.relockWhenNameRejected(res);
    }
    return res;
  }

  // ── KHOÁ Ô TÊN KHI ĐƠN VỊ ĐÃ DÙNG (R-01-03-11) ───────────────────────────────

  /**
   * Đếm dịch vụ / sản phẩm dùng đơn vị đang sửa (CountReferences, cùng lúc GetById) rồi quyết định khoá ô Tên: > 0 ⇒ `locked`; = 0 ⇒ `none` (mở); không đếm được (phong bì lỗi, dữ liệu lạ, lỗi mạng / HTTP) ⇒ `unknown` (giữ khoá, fail-closed).
   * `restoreOnLock` (máy chủ vừa từ chối ở trường Tên hoặc nạp lại sau ERR-STATE): đếm > 0 ⇒ CHÉP LẠI Tên gốc từ `data.dto` trước khi khoá, nếu không lần Lưu sau gửi lại Tên bị từ chối. Tác dụng phụ: GET /CountReferences/{id}; đổi trạng thái khoá ô Tên.
   */
  private async loadNameLock(restoreOnLock = false): Promise<void> {
    let state: NameLockState = 'unknown';
    try {
      const refs = await this.loadReferences(this.recordId);
      if (!refs.error) {
        this.referenceTotal = refs.total;
        state = refs.total > 0 ? 'locked' : 'none';
      }
    } catch {
      state = 'unknown';   // lỗi HTTP: interceptor chung đã báo; ô Tên GIỮ khoá
    }
    if (this.disposed) return;
    if (restoreOnLock && state === 'locked') this.form.get('name')?.setValue(this.data?.dto?.name ?? null, { emitEvent: false });
    this.setNameLock(state);
  }

  /** Đặt trạng thái khoá ô Tên: khác `none` ⇒ `disable`, `none` ⇒ `enable`; dựng lại `controlOptions` của ô NGAY (ảnh chụp `disabled` lúc dựng — §1f). Ô khoá vẫn nằm trong `getRawValue()`. Tham số: `state`. */
  private setNameLock(state: NameLockState): void {
    this.nameLock = state;
    const control = this.form.get('name');
    if (control) {
      if (state !== 'none' && control.enabled) control.disable({ emitEvent: false });
      else if (state === 'none' && control.disabled) control.enable({ emitEvent: false });
      this.updateControlOptionsValueByName('name');
    }
    this.cdr.markForCheck();
  }

  /** Máy chủ từ chối Sửa ở trường Tên (đua: có dịch vụ / sản phẩm dùng đơn vị SAU lúc mở hộp, hoặc trùng Tên): đếm lại để khoá + chép Tên gốc nếu đã dùng. Phản hồi thành công / lỗi ở trường khác ⇒ không làm gì. Tham số: `res` phong bì Edit. */
  private relockWhenNameRejected(res: unknown): void {
    const m = this.responseAdapter.mutation(res);
    if (!m.ok && (m.field ?? '').trim().toLowerCase() === 'name') void this.loadNameLock(true);
  }

  /** Dòng ghi chú CỐ ĐỊNH dưới ô Tên (luôn chiếm một dòng — `&nbsp;` ở mẫu giữ chỗ): đang đếm / chưa dùng ⇒ rỗng; đã dùng ⇒ lý do khoá; không đếm được ⇒ câu «chưa kiểm tra được». */
  get nameNote(): string {
    if (this.nameLock === 'locked') return this.translate.instant('measure-unit.note.nameLocked', { n: this.referenceTotal });
    if (this.nameLock === 'unknown') return this.translate.instant('measure-unit.note.lockUnknown');
    return '';
  }

  // ── LƯU (Create / Edit) + M5 + M4 ───────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveUnit`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên mang `field` ⇒ footer đặt lỗi dưới đúng ô, không toast, giữ hộp),
   * hoặc `null` khi người dùng Từ chối M4 / M5 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveUnit(isEdit);
  };

  /**
   * Ghi đơn vị tính. Thêm mới ⇒ Create. Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì đếm tham chiếu MỘT lần; còn tham chiếu ⇒ hỏi M4 (từ chối ⇒ không ghi, giữ hộp); rồi MỘT lệnh Edit.
   * Đổi Tên đơn vị đã dùng KHÔNG còn hỏi xác nhận (R-01-03-11, dev 2026-12-09): ô Tên bị khoá ở giao diện và máy chủ từ chối UNIT_NAME_LOCKED. Không đếm được khi ngừng sử dụng ⇒ trả lỗi, KHÔNG ghi (fail-closed).
   * Trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi trùng Mã / Tên, Tên đã dùng, Mã đổi (BE gắn `field`) ⇒ footer đặt lỗi dưới đúng ô `code` / `name`; lỗi khác ⇒ footer toast cảnh báo. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveUnit(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (!isEdit) return firstValueFrom(this.service.create(value));

    const stored = this.data?.dto;
    const deactivating = stored?.status === true && value.status === false;
    if (deactivating) {
      const refs = await this.loadReferences(this.recordId);
      if (refs.error) return refs.error;   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (refs.total > 0 && !(await this.confirmDeactivate(refs.items, refs.total))) return null;   // Từ chối M4 ⇒ không ghi, giữ hộp (R-01-03-8)
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    return this.submitEdit(value);
  }

  /**
   * Đếm tham chiếu của đơn vị đang sửa (GET CountReferences, quyền Index) cho M4 / M5. Tham số: `id` đơn vị tính. Trả về: `{ items, total }` (items chỉ gồm bảng count > 0; rỗng = không bị cản)
   * hoặc có `error` (phong bì `{ status: false, message }` khi BE báo lỗi — không ghi gì).
   */
  private async loadReferences(id: number): Promise<ReferenceCheck> {
    const res = await firstValueFrom(this.service.countReferences(id));
    const m = this.responseAdapter.mutation(res);
    if (!m.ok) return { items: [], total: 0, error: this.errorResult(m.message ?? this.translate.instant('base.msg-not-data')) };
    const payload = this.responseAdapter.payload<UnitReferenceCountDTO[]>(res);
    // Fail-closed: phản hồi THÀNH CÔNG nhưng data không phải mảng ⇒ coi như KHÔNG đếm được (không được hiểu là «không còn tham chiếu»).
    if (!Array.isArray(payload)) return { items: [], total: 0, error: this.errorResult(this.translate.instant('base.msg-not-data')) };
    return { items: payload, total: this.sumReferences(payload) };
  }

  /**
   * Mở hộp M4 «Cảnh báo ngừng sử dụng khi còn tham chiếu» (ConfirmationDialog lõi, variant warn, dialog-md): «Bản ghi đang được N bản ghi khác sử dụng» + số theo từng bảng, nút Xác nhận / Từ chối (R-01-03-8, BR-M01-039).
   * Tham số: `items` các bảng còn tham chiếu; `total` tổng. Trả về: true khi người dùng Xác nhận.
   */
  private async confirmDeactivate(items: UnitReferenceCountDTO[], total: number): Promise<boolean> {
    return this.openWarning({
      title: this.translate.instant('measure-unit.confirm.deactivate.title'),
      message: [
        this.translate.instant('measure-unit.confirm.deactivate.summary', { n: total }),
        ...items.map((i) => this.translate.instant('measure-unit.confirm.deactivate.line', { table: this.referenceTableLabel(i.tableName), n: i.count })),
      ].join('\n'),
      okLabel: this.translate.instant('measure-unit.confirm.deactivate.ok'),
      cancelLabel: this.translate.instant('measure-unit.confirm.deactivate.cancel'),
    });
  }

  /**
   * Mở một hộp cảnh báo hai nút (ConfirmationDialog lõi, variant warn, `dialog-md`, không đóng khi bấm nền, không tự focus nút nào). Tham số: `base` tiêu đề + nội dung + nhãn hai nút (đã dịch).
   * Trả về: true khi người dùng bấm nút xác nhận, false khi bấm nút Từ chối / đóng.
   */
  private async openWarning(base: Pick<ConfirmationDialogData, 'title' | 'message' | 'okLabel' | 'cancelLabel'>): Promise<boolean> {
    const data: ConfirmationDialogData = { ...base, variant: 'warn' };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-03-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xoá vì đang có … dùng đơn vị tính này» (nêu loại — `deleteBlockedBy`),
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed). Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    const refs = await this.loadReferences(id);
    if (refs.error) return { ok: false, message: refs.error.message };
    // Câu chặn nêu LOẠI đang dùng («3 dịch vụ, 12 sản phẩm» — dev 2026-12-24 chốt review UX S10 / luật 11); không dựng được vế loại ⇒ câu { n } cũ.
    if (refs.total <= 0) return { ok: true };
    const list = deleteBlockedList(refs.items, (table) => this.referenceTableLabel(table), (n) => formatMoneyVi(n, { maxDecimals: 0 }));   // số kiểu Việt «1.234» qua bộ định dạng PMS
    return { ok: false, message: list ? this.translate.instant('measure-unit.deleteBlockedBy', { list }) : this.translate.instant('measure-unit.deleteBlocked', { n: refs.total }) };
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên đơn vị tính đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('measure-unit.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Cộng tổng số bản ghi tham chiếu của mọi bảng. Tham số: `items` kết quả CountReferences. Trả về: tổng (0 khi rỗng). */
  private sumReferences(items: UnitReferenceCountDTO[]): number {
    return items.reduce((sum, i) => sum + (i.count ?? 0), 0);
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `measure-unit.refTable.<tableName>` (vd Service → «Dịch vụ», Product → «Sản phẩm»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `measure-unit.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
