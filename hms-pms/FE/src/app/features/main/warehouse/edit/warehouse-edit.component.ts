// edit/warehouse-edit.component.ts — M2 «Hộp thêm / sửa kho» (screens.yaml WarehouseForm, form-dialog dual, dialog-md, 3 ô) + hai hộp xác nhận bespoke M3 / M4 (extraScreens WarehouseDeleteConfirm / WarehouseDeactivateConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). M6 (hàng loạt) nằm ở màn danh sách. Ba ô: Mã* (≤ 50) · Tên* (≤ 200) · Trạng thái (công tắc `isActive`, bật sẵn) — MỘT khối không tiêu đề (3 < 5 ô ⇒ gate C30 không buộc chia nhóm; M2 đơn giản ⇒ KHÔNG nợ UI/UX).
//   • MÃ BẤT BIẾN (dev 2026-12-09, R-02-16-9): hộp SỬA khoá ô Mã ở MỌI kho (biểu tượng khoá; `disable()` TRƯỚC `initFormWithDto`); Mã vẫn nằm trong `getRawValue()` nên lệnh Sửa mang đủ Mã, máy chủ từ chối CODE_IMMUTABLE nếu khác.
//   • KHO CHÍNH (decisions.md #5 / #18, GAP G3 — SLS chưa có `lockedWhen`): nhận biết bằng Mã `KHO_CHINH` của bản ghi mở (`isMain`, hàm thuần `isMainWarehouseCode`). Ô Mã + công tắc Trạng thái KHOÁ THẬT (`disable()` TRƯỚC `initFormWithDto` — ảnh chụp `disabled` lúc dựng
//     controlOptions, fe-codegen-guide §1f), dải `g-note` nêu lý do, ẨN nút Xoá (`[roleDelete]` rỗng). Ô khoá vẫn nằm trong `getRawValue()` nên Sửa gửi đủ Mã + Trạng thái (Tên sửa được). Máy chủ vẫn là nơi chặn thật (MAIN_WAREHOUSE_CODE_LOCKED / _NO_DEACTIVATE / _NO_DELETE).
//   • M3 XOÁ: nút «Xoá» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xoá vì đang có 3 dịch vụ, 12 giao dịch… dùng kho này. Hãy ngừng sử dụng thay vì xoá.» (nêu từng loại qua `refTable`, mọi trạng thái; dev 2026-12-24), KHÔNG hộp xác nhận;
//     = 0 ⇒ hộp xác nhận chuẩn «Xoá kho '[Mã]'?» (`[confirmMessage]`) → `deleteApi` chuẩn của base. BE Delete tự đếm lại (không tin giao diện) — R-02-16-14.
//   • M4 NGỪNG SỬ DỤNG (R-02-16-11 / 12): `saveApi` khi Sửa mà Trạng thái bật → tắt ⇒ CountReferences MỘT lần (`refConfirm.inDialog`, `blockedBy: activeCountOf`, `titleParams` nêu Tên kho):
//       – còn dịch vụ ĐANG Sử dụng dùng kho làm kho xuất ⇒ KHÔNG hộp, KHÔNG ghi: trả phong bì lỗi gắn `field` = IsActive ⇒ `g-dialog-footer` đặt `{ server }` lên công tắc và `ct-slide-toggle` TỰ hiện dưới công tắc câu «Kho đang là kho xuất của dịch vụ A, B và N dịch vụ khác; hãy đổi kho của dịch vụ trước»
//         (≤ 10 mã dạng chữ, KHÔNG liên kết điều hướng — UI-02-16-3; cùng chữ với câu của máy chủ; lỗi tự mất khi người dùng gạt công tắc, KHÔNG khối chiếu tay) và giữ hộp;
//       – chỉ còn tham chiếu khác ⇒ hộp cảnh báo (warn, «Xác nhận» / «Từ chối») nêu hậu quả + số theo từng bảng; Xác nhận ⇒ Edit, Từ chối ⇒ không ghi, giữ hộp; không còn tham chiếu ⇒ Edit thẳng. Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed).
//     Máy chủ KHÔNG ép cờ xác nhận (decisions.md #13) — bước chỉ ở giao diện; nếu có dịch vụ mới giữa lúc đếm và lúc ghi thì máy chủ chặn USED_BY_ACTIVE_SERVICE cùng khoá `field` nên câu vẫn hiện dưới công tắc.
//   • Lỗi trùng Mã / Tên, mã dành riêng KHO_CHINH, MAIN_WAREHOUSE_CODE_LOCKED (khoá `field` Code / Name) hiện DƯỚI ĐÚNG Ô: `g-dialog-footer` đặt `{ server }` và `ct-textbox` tự hiện — KHÔNG `<mat-error>` / `setErrors` tay trong màn.
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`); Mã KHÔNG có luật tập ký tự (model.yaml Code).
//   • KHOÁ LẠC QUAN (A-140 C2): Sửa gửi thêm `expectedUpdatedDate` (mốc của `data.dto` lúc GỬI — `withEditStamp` dùng chung); ERR-STATE ⇒ nạp lại bản mới nhất. «Lưu» giữ hộp: footer lõi thay `data.dto` bằng bản vừa lưu ⇒ lần sau gửi mốc mới.
//   • ĐỔI KHÁCH SẠN khi hộp đang mở (A-140 C7 / A-145, lessons #25 — khuôn floor-edit): đơn vị THẬT SỰ khác lúc mở (`!sameHotel`) ⇒ `hotelChanged`; Lưu / kiểm Xoá / Xoá bị chặn kèm câu `warehouse.hotelChanged`, kiểm lại SAU MỖI await (đếm M4, hộp M4) — KHÔNG gửi lệnh nào của khách sạn cũ.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom, tap } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { activeCountOf } from '@ui/dialogs/count-confirm/count-confirm';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import { WarehouseCommand, WarehouseDTO } from '../warehouse.model';
import { WarehouseService } from '../warehouse.service';
import {
  ActiveServiceUsage, activeServiceUsageOf, buildCreatePayload, buildEditPayload, deleteBlockedList, isDeactivation, isMainWarehouseCode,
  referenceLineParams, usedByActiveServiceKey, usedByActiveServiceParams,
} from '../warehouse-references.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import type { ContextChange } from '@core/services/role-context.service';

@Component({
  selector: 'app-warehouse-edit',
  templateUrl: './warehouse-edit.component.html',
  imports: [SharedModule],
  providers: [WarehouseService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class WarehouseEditComponent
  extends BaseDialogModuleComponent<WarehouseDTO, WarehouseCommand, WarehouseService>
  implements OnInit {

  override modulePrefix = 'warehouse';

  /** Hộp Sửa gọi GetById ⇒ đổ dto MỘT lần khi chi tiết về, không nháy (form-dialog.md T2; dev 2026-12-24 chốt review UX S6). Ô Mã / công tắc khoá TRƯỚC `initFormWithDto` nên không phụ thuộc lần đổ; không có việc phụ thuộc giá trị ⇒ không cần `afterDtoApplied`. */
  protected override readonly patchDtoOnce = true;

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Trạng thái bật sẵn — R-02-16-10). */
  constructor(
    dialogRef: MatDialogRef<WarehouseEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: WarehouseCommand; dto: WarehouseDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, WarehouseService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50)]],     // R-02-16-2 · BR-M02-005/170 · model.yaml Code (≤ 50, KHÔNG luật tập ký tự)
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],    // R-02-16-2 · BR-M02-006/170 · model.yaml Name (≤ 200)
      isActive: [true],                                                            // R-02-16-10 · mặc định bật (Sử dụng) — CHỈ khi Thêm; Sửa nạp giá trị đã lưu
    });
  }

  /**
   * Khởi tạo form của hộp: khi bản ghi mở là KHO CHÍNH, khoá ô Mã + công tắc Trạng thái NGAY (trước khi dựng `controlOptions` — ảnh chụp `disabled` lúc dựng, §1f); rồi nhờ base nạp form — có dto ⇒ gọi GetById
   * (nạp lại bản MỚI NHẤT, F-02-16 luồng Sửa; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ giữ giá trị đầu (Thêm mới: bật sẵn).
   */
  ngOnInit() {
    // dev 2026-12-09 (R-02-16-9): Mã KHÔNG đổi được sau khi tạo ở MỌI kho (không chỉ Kho chính) ⇒ hộp Sửa khoá ô Mã; riêng Kho chính khoá thêm công tắc Trạng thái.
    if (this.recordId > 0) this.form.get('code')?.disable({ emitEvent: false });
    if (this.isMain) this.form.get('isActive')?.disable({ emitEvent: false });
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      WarehouseCommand,
    );
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-145, lessons #25 — khuôn floor-edit / booking-status-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / đếm / xoá nào nữa (bản ghi và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). Trả về: `{ status: false, message }`. */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('warehouse.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /** Id kho đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  /** Bản ghi đang mở là KHO CHÍNH (Mã `KHO_CHINH`, không phân biệt hoa thường — hàm thuần `isMainWarehouseCode`): quyết định khoá ô Mã + công tắc, dải `g-note` và ẩn nút Xoá. Thêm mới ⇒ false. */
  get isMain(): boolean {
    return isMainWarehouseCode(this.data?.dto?.code);
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveWarehouse`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi theo trường
   * ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveWarehouse(isEdit);
  };

  /**
   * Ghi kho. Thêm mới ⇒ Create (thân dựng bằng `buildCreatePayload`: không `hotelId`, Trạng thái bool thật). Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.isActive` vừa nạp bằng GetById) thì qua cổng M4 (`refConfirm.inDialog`) trước:
   * 'failed' ⇒ phong bì lỗi (KHÔNG ghi, fail-closed); 'cancelled' kèm `blocked` ⇒ câu chặn «kho xuất của dịch vụ» dưới công tắc (KHÔNG ghi); 'cancelled' không `blocked` ⇒ Từ chối ⇒ trả null (không ghi, giữ hộp, không toast);
   * 'proceed' ⇒ Edit (thân `buildEditPayload`). Trả NGUYÊN phong bì cho footer. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveWarehouse(isEdit: boolean): Promise<any> {
    const raw = this.form.getRawValue();
    if (!isEdit) return firstValueFrom(this.service.create(buildCreatePayload(raw) as unknown as WarehouseCommand));

    if (isDeactivation(this.data?.dto?.isActive, raw.isActive)) {
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(this.recordId),
        i18nPrefix: 'warehouse.confirm.deactivate',
        titleParams: { code: raw.code, name: raw.name },
        lineParams: (row) => referenceLineParams(row, (table) => this.referenceTableLabel(table)),
        blockedBy: activeCountOf,
      });
      if (this.hotelChanged) return this.hotelChangedResult();                // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi, không đặt lỗi số đếm của khách sạn cũ (lessons #25)
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (gate.outcome === 'cancelled') {
        const usage = gate.blocked ? activeServiceUsageOf(gate.blockedRows) : null;
        return usage ? this.usedByActiveServiceResult(usage) : null;           // còn dịch vụ đang dùng ⇒ chặn dưới công tắc · Từ chối M4 ⇒ không ghi, giữ hộp
      }
    }
    const res = await firstValueFrom(this.service.edit(withEditStamp(buildEditPayload(raw, this.recordId), this.data?.dto) as unknown as WarehouseCommand));   // + mốc khoá lạc quan (A-140 C2)
    // ERR-STATE ⇒ nạp lại bản mới nhất bằng `reloadDetailAfterCreate` của lõi (cùng `detailApi()` như lúc mở, KHÔNG bật lại `dtoPending`): gọi lại `initFormWithDto` sẽ ẨN thân hộp trong lúc chờ chi tiết (nháy) — dev 2026-12-24, R12-F a; như hộp Sửa sản phẩm.
    if (isStaleReply(this.responseAdapter.mutation(res)) && !this.hotelChanged) await this.reloadDetailAfterCreate();
    return res;
  }

  /**
   * Phong bì lỗi «kho xuất của dịch vụ đang Sử dụng» (R-02-16-11b, UI-02-16-3): câu nêu ≤ 10 mã dịch vụ dạng chữ kèm «và N dịch vụ khác» (cùng chữ với câu của máy chủ), gắn `field` = IsActive để `g-dialog-footer` đặt lỗi lên công tắc
   * (ô `ct-slide-toggle` tự hiện dưới công tắc, không toast, giữ hộp). Tham số: `usage` số dịch vụ + mã. Trả về: `{ status: false, message, field }`.
   */
  private usedByActiveServiceResult(usage: ActiveServiceUsage): { status: false; message: string; field: string } {
    const params = { ...usedByActiveServiceParams(usage, (n) => this.translate.instant('warehouse.note.andMore', { n })), n: usage.activeCount };
    return { status: false, message: this.translate.instant(`warehouse.${usedByActiveServiceKey(usage)}`, params), field: 'IsActive' };
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-02-16-14). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xoá vì đang có … dùng kho này» (nêu loại — `deleteBlockedBy`),
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    // Câu chặn nêu LOẠI đang dùng («3 dịch vụ, 12 giao dịch…» — dev 2026-12-24): lõi `deleteGate` chỉ truyền { n } nên giữ lại phản hồi đếm để dựng câu theo bảng; không dựng được ⇒ giữ câu { n } của lõi.
    let counted: unknown;
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id).pipe(tap((res) => { counted = res; })), blockedKey: 'warehouse.deleteBlocked' });
    if (gate.ok) return gate;
    const list = deleteBlockedList(this.responseAdapter.payload(counted), (table) => this.referenceTableLabel(table), (n) => formatMoneyVi(n, { maxDecimals: 0 }));   // số kiểu Việt «1.234» qua bộ định dạng PMS
    return list ? { ok: false, message: this.translate.instant('warehouse.deleteBlockedBy', { list }) } : gate;
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu Mã kho đang sửa + lời nhắc «chưa có dịch vụ, giao dịch, biến động, kiểm kê hay chuyển kho nào; xoá xong mã và tên dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('warehouse.confirm.delete.message', { code: this.data?.dto?.code ?? this.form.get('code')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `warehouse.refTable.<tableName>` (Service → «Dịch vụ», …); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `warehouse.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
