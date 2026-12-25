// edit/zone-edit.component.ts — M2 «Hộp thêm / sửa khu vực» (screens.yaml ZoneForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens ZoneDeleteConfirm / ZoneDeactivateConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). M6 (hàng loạt) nằm ở màn danh sách. Bốn ô: Mã* · Tên* · Loại* (ô chọn, mặc định Khác) · Trạng thái (công tắc, bật sẵn) — MỘT khối không tiêu đề (4 < 5 ô ⇒ gate C30 không buộc chia nhóm).
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng» (N = tầng + phòng, mọi trạng thái), KHÔNG hộp xác nhận;
//     = 0 ⇒ hộp xác nhận chuẩn «Xóa khu vực [Mã]?» (`[confirmMessage]`) → `deleteApi` chuẩn của base. BE Delete tự đếm lại (không tin giao diện) — R-02-02-14.
//   • M4 NGỪNG SỬ DỤNG (R-02-02-13): `saveApi` khi Sửa mà Trạng thái bật → tắt ⇒ CountReferences MỘT lần (qua `refConfirm.inDialog`): còn tầng / phòng ĐANG Sử dụng ⇒ KHÔNG hộp (`maskWhenActive` che dữ liệu khỏi hộp), hiện `g-note` nêu số tầng + số phòng
//     rồi vẫn gọi Edit để MÁY CHỦ chặn CHILD_ACTIVE (lỗi gắn ô Trạng thái); chỉ còn tham chiếu đã ngừng ⇒ hộp cảnh báo (warn, «Xác nhận» / «Từ chối») nêu số theo từng bảng (Tầng n; Phòng n) — Xác nhận ⇒ Edit, Từ chối ⇒ không ghi, giữ hộp;
//     không còn tham chiếu ⇒ Edit thẳng. Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed). Máy chủ KHÔNG ép cờ xác nhận (decisions #9) — bước chỉ ở giao diện.
//   • CẢNH BÁO MỀM Loại = Khác (R-02-02-8, OQ-M02-051 — GAP G4 khoá node `field` không có `hint` / `note`, dựng tay): dải `g-note g-note--warn` ngay dưới ô Loại khi giá trị = 3 (không chặn) + toast cảnh báo cùng câu SAU KHI lưu thành công
//     (mở sau khi hộp đóng, để không bị toast «đã lưu» của footer đè — MatSnackBar chỉ giữ một toast).
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-02-02-6): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «Mã khu vực 'X' đã tồn tại» ⇒ `g-dialog-footer` đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô.
//     ZONE_HAS_ROOMS (field Type) và CHILD_ACTIVE (field Status) cũng được đặt lên ô tương ứng nhưng ô chọn / công tắc KHÔNG tự hiện khoá `server` ⇒ hộp chiếu `g-field__note--warn` dưới ô (cùng cách module Hotel).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`); Mã KHÔNG có luật tập ký tự (model.yaml Code — khác BookingStatus).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom, map, take, tap } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { readCountResponse } from '@ui/dialogs/count-confirm/count-confirm';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import { ZONE_TYPE_OTHER, ZoneCommand, ZoneDTO } from '../zone.model';
import { ZoneService } from '../zone.service';
import { ZoneActiveBlock, activeBlockOf, maskWhenActive } from '../zone-references.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import type { ContextChange } from '@core/services/role-context.service';

@Component({
  selector: 'app-zone-edit',
  templateUrl: './zone-edit.component.html',
  imports: [SharedModule],
  providers: [ZoneService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ZoneEditComponent
  extends BaseDialogModuleComponent<ZoneDTO, ZoneCommand, ZoneService>
  implements OnInit {

  override modulePrefix = 'zone';

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /**
   * Số tầng / phòng ĐANG Sử dụng còn trỏ tới khu vực, đọc từ CountReferences ở lần Lưu gần nhất có Trạng thái bật → tắt (R-02-02-11); null khi chưa đếm / không còn. Nuôi `g-note` dưới công tắc — CHỈ hiện khi công tắc đang TẮT
   * (bật lại ⇒ ghi chú tự ẩn, không cần theo dõi giá trị).
   */
  activeBlock: ZoneActiveBlock | null = null;

  /** Đã hẹn toast «Loại khác» sau khi hộp đóng (chỉ hẹn MỘT lần dù lưu nhiều lần khi hộp còn mở — «Lưu» / «Lưu và thêm mới»). */
  private otherWarnScheduled = false;

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Loại mặc định Khác, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<ZoneEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: ZoneCommand; dto: ZoneDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, ZoneService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50)]],     // R-02-02-2 · BR-M02-005/151 · model.yaml Code (≤ 50, KHÔNG luật tập ký tự)
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],    // R-02-02-3 · BR-M02-006/151 · model.yaml Name (≤ 200)
      type: [ZONE_TYPE_OTHER, [Validators.required]],                              // R-02-02-7 · BR-M02-023 · mặc định Khác (3); miền 0..3 do máy chủ kiểm (TYPE_INVALID)
      status: [true],                                                              // R-02-02-15 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-02-02 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ giữ giá trị đầu (Thêm mới: Loại Khác, bật sẵn). */
  ngOnInit() {
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-02-02-20; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      ZoneCommand,
    );
  }

  /** Id khu vực đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }


  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (review N2, lessons #25 — khuôn booking-status-edit) ──────────────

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
    return this.errorResult(this.translate.instant('zone.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── GHI CHÚ / LỖI DƯỚI Ô ────────────────────────────────────────────────────

  /** Loại đang chọn là «Khác» (3) ⇒ hiện `g-note` cảnh báo mềm dưới ô Loại (R-02-02-8, PRD 9.11): khu vực loại khác Hotel không hiện trên sơ đồ phòng. Không chặn. */
  get isOtherType(): boolean {
    return this.form.get('type')?.value === ZONE_TYPE_OTHER;
  }

  /** Số tầng / phòng đang Sử dụng cần nêu ở `g-note` dưới công tắc: chỉ khi công tắc đang TẮT và lần đếm gần nhất thấy còn con đang Sử dụng; null khi không cần hiện. */
  get childActiveNote(): ZoneActiveBlock | null {
    return this.form.get('status')?.value === false ? this.activeBlock : null;
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveZone`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên, ZONE_HAS_ROOMS,
   * CHILD_ACTIVE mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveZone(isEdit);
  };

  /**
   * Ghi khu vực. Thêm mới ⇒ Create. Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì `refConfirm.inDialog` đếm tham chiếu MỘT lần (`countForDeactivate`); còn tham chiếu đã ngừng ⇒ hộp M4
   * (khoá i18n `zone.confirm.deactivate.*`, mỗi dòng «bảng: số») — Từ chối ⇒ trả null (không ghi, giữ hộp, không toast); không đếm được ⇒ trả phong bì lỗi (KHÔNG ghi, fail-closed); Xác nhận / không còn tham chiếu / còn con đang Sử dụng ⇒ Edit
   * (trường hợp cuối để máy chủ chặn CHILD_ACTIVE). Lưu thành công mà Loại = Khác ⇒ hẹn toast cảnh báo sau khi hộp đóng (R-02-02-8).
   * Trả NGUYÊN phong bì cho footer. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveZone(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    this.activeBlock = null;
    if (isEdit) {
      const deactivating = this.data?.dto?.status === true && value.status === false;
      if (deactivating) {
        const gate = await this.refConfirm.inDialog({
          countApi: () => this.countForDeactivate(),
          i18nPrefix: 'zone.confirm.deactivate',
          lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }),
        });
        if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
        if (gate.outcome === 'cancelled') return null;                          // Từ chối M4 ⇒ không ghi, giữ hộp (R-02-02-13)
      }
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    const res = await firstValueFrom(isEdit ? this.service.edit(withEditStamp(value, this.data?.dto)) : this.service.create(value));
    if (isEdit && isStaleReply(this.responseAdapter.mutation(res))) return this.reloadAfterStale(res);
    if (this.responseAdapter.mutation(res).ok && value.type === ZONE_TYPE_OTHER) this.warnOtherTypeAfterClose();
    return res;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-140 C2): bản ghi đã bị người khác đổi / bật-tắt hàng loạt / xoá sau lúc mở hộp ⇒ toast câu của máy chủ («… hãy tải lại rồi làm lại»), NẠP LẠI bản ghi mới nhất (GetById — mốc mới vào `data.dto`, form đổ lại)
   * và trả null (footer không toast «đã lưu», không đóng, không đặt lỗi dưới ô). Bản ghi đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại». Tham số: `res` phong bì của Edit. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback)
    this.cdr.markForCheck();
    return null;
  }

  /**
   * Nguồn đếm cho M4: CountReferences của khu vực đang sửa, ghi nhận số tầng / phòng ĐANG Sử dụng vào `activeBlock` (nuôi `g-note`) rồi che dữ liệu khỏi hộp xác nhận khi còn con đang Sử dụng (`maskWhenActive`: không hỏi gì — máy chủ chặn CHILD_ACTIVE
   * dù người dùng xác nhận, R-02-02-11). Phong bì giữ nguyên, chỉ thay `data`; phản hồi lạ được trả NGUYÊN để lõi fail-closed. Trả về: Observable phong bì đã xử lý.
   */
  private countForDeactivate() {
    return this.service.countReferences(this.recordId).pipe(
      tap((res) => { this.activeBlock = activeBlockOf(this.responseAdapter.payload<unknown>(res)); }),
      map((res): unknown => (res && typeof res === 'object' ? { ...(res as object), data: maskWhenActive(this.responseAdapter.payload<unknown>(res)) } : res)),
    );
  }

  /** Hẹn toast cảnh báo «Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng» (không chặn) SAU KHI hộp đóng — mở trước đó thì toast «đã lưu» của footer đè mất (MatSnackBar chỉ giữ một toast). Không có `dialogRef` ⇒ toast ngay. */
  private warnOtherTypeAfterClose(): void {
    if (this.otherWarnScheduled) return;   // «Lưu» / «Lưu và thêm mới» giữ hộp mở và có thể chạy nhiều lần ⇒ hẹn đúng MỘT toast khi hộp đóng
    this.otherWarnScheduled = true;
    const warn = () => this.gSnack.warn({ title: this.translate.instant('zone.note.otherType') });
    if (this.dialogRef) this.dialogRef.afterClosed().pipe(take(1)).subscribe(warn);
    else warn();
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-02-02-14). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    // Câu chặn nêu LOẠI bản ghi đang dùng (dev 2026-12-24, luật 11): lấy từ chính lần đếm; không đọc được loại ⇒ giữ câu chung có {n}.
    let blockedBy = '';
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id).pipe(tap((res) => { blockedBy = this.blockingTablesOf(res); })), blockedKey: 'zone.deleteBlocked' });
    return gate.ok || !blockedBy ? gate : { ...gate, message: this.translate.instant('zone.deleteBlockedBy', { tables: blockedBy }) };
  };


  /** Liệt kê loại bản ghi đang tham chiếu từ kết quả đếm («3 Phòng, 2 Tầng»); '' khi không đọc được hoặc không còn tham chiếu. Tham số: `res` phong bì của CountReferences. */
  private blockingTablesOf(res: unknown): string {
    const read = readCountResponse(res, this.responseAdapter, '');
    return read.ok ? read.rows.map((row) => `${(row.count ?? 0).toLocaleString('vi-VN')} ${this.referenceTableLabel(row.tableName ?? '')}`).join(', ') : '';
  }
  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu Mã khu vực đang sửa + lời nhắc «chưa có tầng hay phòng nào; xoá xong mã và tên dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('zone.confirm.delete.message', { code: this.data?.dto?.code ?? this.form.get('code')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `zone.refTable.<tableName>` (Floor → «Tầng», Room → «Phòng»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `zone.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
