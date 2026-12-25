// edit/room-type-edit.component.ts — M2 «Hộp thêm / sửa loại phòng» (screens.yaml RoomTypeForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens RoomTypeDeleteConfirm / RoomTypeDeactivateConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). M6 (hàng loạt) nằm ở màn danh sách. Sáu ô chia HAI nhóm có tiêu đề (gate C30, ≥ 5 ô): «Thông tin chính» (Mã* · Tên*) và «Thiết lập» (Sức chứa* · Thứ tự* · Trạng thái · Không lưu trú).
//   • SỨC CHỨA (R-02-04-7): số nguyên 1–20, nút tăng giảm (ct-numberbox = input type=number), ĐIỀN SẴN 2. Miền kiểm ở giao diện (Validators.min / max + số nguyên) LẪN máy chủ (lỗi gắn đúng ô, ct-numberbox tự hiện).
//   • THỨ TỰ (R-02-04-8, R-02-04-9): số nguyên 0–9999. Mở hộp THÊM ⇒ gọi GetNextOrder (lớn nhất + 1 của khách sạn, 1 khi chưa có) rồi `setValue` MỘT lần (field node screens.yaml chỉ có `default` tĩnh ⇒ GAP G1); hộp SỬA không gọi.
//     Người dùng sửa được; XOÁ TRẮNG ⇒ Lưu khoá (Validators.required) và KHÔNG điền lại (không có `valueChanges` nào điền; điền chỉ khi ô còn trống VÀ chưa bị đụng — `canPrefillOrder`).
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng» (N = tổng 8 cột của 7 bảng, mọi trạng thái),
//     KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn «Xóa loại phòng [Tên]?» (`[confirmMessage]`) → `deleteApi` chuẩn của base. BE Delete tự đếm lại (không tin giao diện) — R-02-04-13.
//   • M4 NGỪNG SỬ DỤNG (R-02-04-11, R-02-04-12): `saveApi` khi Sửa mà Trạng thái bật → tắt ⇒ CountReferences MỘT lần (qua `refConfirm.inDialog`): còn phòng ĐANG Sử dụng ⇒ KHÔNG hộp (`maskWhenActive` che dữ liệu khỏi hộp), hiện `g-note` nêu số phòng
//     rồi vẫn gọi Edit để MÁY CHỦ chặn CHILD_ACTIVE (lỗi gắn ô Trạng thái); chỉ còn tham chiếu khác ⇒ hộp cảnh báo (warn, «Ngừng sử dụng» / «Huỷ») nêu số theo từng bảng — Ngừng sử dụng ⇒ Edit, Huỷ ⇒ không ghi, giữ hộp; không còn tham chiếu ⇒ Edit thẳng.
//     Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed). Máy chủ KHÔNG ép cờ xác nhận (decisions #2) — bước chỉ ở giao diện.
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-02-04-6): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô; lỗi miền
//     `GuestNumber` / `Order` (máy chủ kiểm lần hai) lên ô số — `ct-numberbox` cũng tự hiện. CHILD_ACTIVE gắn ô Trạng thái nhưng công tắc KHÔNG tự hiện khoá `server` ⇒ hộp chiếu `g-note` / `g-field__note--warn` dưới công tắc (cùng cách Zone / Hotel).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`); Mã KHÔNG có luật tập ký tự (model.yaml Code — R-02-04-2, khác BookingStatus).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom, map, tap } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { readCountResponse } from '@ui/dialogs/count-confirm/count-confirm';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import {
  ROOM_TYPE_GUEST_NUMBER_DEFAULT, ROOM_TYPE_GUEST_NUMBER_MAX, ROOM_TYPE_GUEST_NUMBER_MIN, ROOM_TYPE_ORDER_MAX, ROOM_TYPE_ORDER_MIN,
  RoomTypeCommand, RoomTypeDTO,
} from '../room-type.model';
import { RoomTypeService } from '../room-type.service';
import { activeRoomsOf, buildSavePayload, canPrefillOrder, maskWhenActive, nextOrderOf } from '../room-type.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import type { ContextChange } from '@core/services/role-context.service';

@Component({
  selector: 'app-room-type-edit',
  templateUrl: './room-type-edit.component.html',
  imports: [SharedModule],
  providers: [RoomTypeService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomTypeEditComponent
  extends BaseDialogModuleComponent<RoomTypeDTO, RoomTypeCommand, RoomTypeService>
  implements OnInit {

  override modulePrefix = 'room-type';

  private readonly destroyRef = inject(DestroyRef);

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /**
   * Số phòng ĐANG Sử dụng còn trỏ tới loại phòng, đọc từ CountReferences ở lần Lưu gần nhất có Trạng thái bật → tắt (R-02-04-11); null khi chưa đếm / không còn. Nuôi `g-note` dưới công tắc — CHỈ hiện khi công tắc đang TẮT
   * (bật lại ⇒ ghi chú tự ẩn, không cần theo dõi giá trị).
   */
  activeRooms: number | null = null;

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Sức chứa điền sẵn 2, Thứ tự trống chờ GetNextOrder, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<RoomTypeEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: RoomTypeCommand; dto: RoomTypeDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, RoomTypeService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    // Khoảng giá trị do MÁY CHỦ kiểm lần hai (R-02-04-7/8, model.yaml range); FE báo sớm bằng validator min / max + số nguyên (BE `int?`: Newtonsoft từ chối 1.5 bằng 400 ModelState ⇒ toast chung — báo ngay dưới ô cho gọn).
    // Validators.min / max còn cấp `[attr.min]` / `[attr.max]` cho ô số (nút tăng giảm không vượt miền).
    const intRange = (min: number, max: number) => [Validators.min(min), Validators.max(max), patternWithMessage(/^-?\d+$/, 'room-type.integerOnly')];
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50)]],                                                                                       // R-02-04-2 · BR-M02-005/151 · model.yaml Code (≤ 50, KHÔNG luật tập ký tự)
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                                                                      // R-02-04-3 · BR-M02-006/151 · model.yaml Name (≤ 200)
      guestNumber: [ROOM_TYPE_GUEST_NUMBER_DEFAULT, [Validators.required, ...intRange(ROOM_TYPE_GUEST_NUMBER_MIN, ROOM_TYPE_GUEST_NUMBER_MAX)]],                  // R-02-04-7 · 1–20, điền sẵn 2
      order: [null, [Validators.required, ...intRange(ROOM_TYPE_ORDER_MIN, ROOM_TYPE_ORDER_MAX)]],                                                                  // R-02-04-8/9 · 0–9999, điền sẵn bằng GetNextOrder khi Thêm; xoá trắng ⇒ Lưu khoá
      status: [true],                                                                                                                                                // R-02-04-14 · mặc định bật (Sử dụng)
      isNonLodging: [false],                                                                                                                                         // R-02-04-22 · «Không lưu trú», mặc định tắt; máy chủ chặn đổi khi còn phòng-đơn (R-02-04-23)
    });
  }

  /**
   * Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-02-04 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ giữ giá trị đầu (Thêm mới: Sức chứa 2, bật sẵn)
   * rồi gọi GetNextOrder để điền sẵn Thứ tự (R-02-04-9; hộp Sửa KHÔNG gọi).
   */
  ngOnInit() {
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-02-04-21; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      RoomTypeCommand,
    );
    if (!this.data?.dto) this.prefillOrder();
  }

  /** Id loại phòng đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  // ── ĐIỀN SẴN THỨ TỰ (R-02-04-9) ─────────────────────────────────────────────

  /**
   * Điền sẵn ô Thứ tự bằng GetNextOrder (chỉ chế độ Thêm; một lần): thành công + số hợp lệ + ô còn trống và người dùng chưa đụng vào (`canPrefillOrder`) ⇒ `setValue`. Phản hồi lỗi / lạ ⇒ không điền (ô trống, người dùng nhập tay).
   * Lỗi mạng / HTTP đã được interceptor chung báo ⇒ nuốt tại đây (KHÔNG chặn mở hộp). Tác dụng phụ: GET /GetNextOrder (Index).
   */
  private prefillOrder(): void {
    this.service.getNextOrder().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (!this.responseAdapter.mutation(res).ok) return;
        const next = nextOrderOf(this.responseAdapter.payload<unknown>(res));
        const order = this.form.get('order');
        if (next === null || !order || !canPrefillOrder(order.value, order.dirty || order.touched)) return;
        order.setValue(next);
        this.cdr.markForCheck();
      },
      error: () => { /* interceptor đã báo; ô Thứ tự để trống cho người dùng nhập */ },
    });
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở (Thứ tự TRỐNG vì do GetNextOrder điền SAU khi hộp mở, không nằm trong ảnh chụp lúc mở) ⇒ điền lại Thứ tự MỚI (loại phòng vừa lưu
   * đã đổi số lớn nhất). Tác dụng phụ: GET /GetNextOrder.
   */
  afterResetForNext(): void {
    if (!this.data?.dto) this.prefillOrder();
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
    return this.errorResult(this.translate.instant('room-type.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── GHI CHÚ / LỖI DƯỚI Ô ────────────────────────────────────────────────────

  /** Số phòng đang Sử dụng cần nêu ở `g-note` dưới công tắc: chỉ khi công tắc đang TẮT và lần đếm gần nhất thấy còn phòng đang Sử dụng; null khi không cần hiện. */
  get childActiveRooms(): number | null {
    return this.form.get('status')?.value === false ? this.activeRooms : null;
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveRoomType`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên, miền Sức chứa / Thứ tự,
   * CHILD_ACTIVE mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Huỷ M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveRoomType(isEdit);
  };

  /**
   * Ghi loại phòng. Thêm mới ⇒ Create. Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì `refConfirm.inDialog` đếm tham chiếu MỘT lần (`countForDeactivate`); còn tham chiếu khác (phòng đã ngừng, phòng-đơn lịch sử,
   * lịch sử đổi phòng, bảng giá, số phòng trống đã chốt) ⇒ hộp M4 (khoá i18n `room-type.confirm.deactivate.*`, mỗi dòng «bảng: số») — Huỷ ⇒ trả null (không ghi, giữ hộp, không toast); không đếm được ⇒ trả phong bì lỗi (KHÔNG ghi, fail-closed);
   * Ngừng sử dụng / không còn tham chiếu / còn phòng đang Sử dụng ⇒ Edit (trường hợp cuối để máy chủ chặn CHILD_ACTIVE). Thân lệnh dựng bằng `buildSavePayload` (đủ khoá, Mã / Tên đã cắt khoảng trắng).
   * Trả NGUYÊN phong bì cho footer. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveRoomType(isEdit: boolean): Promise<any> {
    const value = buildSavePayload(this.form.getRawValue(), isEdit);
    this.activeRooms = null;
    if (isEdit) {
      const deactivating = this.data?.dto?.status === true && value.status === false;
      if (deactivating) {
        const gate = await this.refConfirm.inDialog({
          countApi: () => this.countForDeactivate(),
          i18nPrefix: 'room-type.confirm.deactivate',
          lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }),
        });
        if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
        if (gate.outcome === 'cancelled') return null;                          // Huỷ M4 ⇒ không ghi, giữ hộp (R-02-04-12)
      }
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    if (!isEdit) return firstValueFrom(this.service.create(value));
    const res = await firstValueFrom(this.service.edit(withEditStamp(value, this.data?.dto)));
    return isStaleReply(this.responseAdapter.mutation(res)) ? this.reloadAfterStale(res) : res;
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
   * Nguồn đếm cho M4: CountReferences của loại phòng đang sửa, ghi nhận số phòng ĐANG Sử dụng vào `activeRooms` (nuôi `g-note`) rồi che dữ liệu khỏi hộp xác nhận khi còn phòng đang Sử dụng (`maskWhenActive`: không hỏi gì — máy chủ chặn CHILD_ACTIVE
   * dù người dùng xác nhận, R-02-04-11). Phong bì giữ nguyên, chỉ thay `data`; phản hồi lạ được trả NGUYÊN để lõi fail-closed. Trả về: Observable phong bì đã xử lý.
   */
  private countForDeactivate() {
    return this.service.countReferences(this.recordId).pipe(
      tap((res) => { this.activeRooms = activeRoomsOf(this.responseAdapter.payload<unknown>(res)); }),
      map((res): unknown => (res && typeof res === 'object' ? { ...(res as object), data: maskWhenActive(this.responseAdapter.payload<unknown>(res)) } : res)),
    );
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-02-04-13). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    // Câu chặn nêu LOẠI bản ghi đang dùng (dev 2026-12-24, luật 11): lấy từ chính lần đếm; không đọc được loại ⇒ giữ câu chung có {n}.
    let blockedBy = '';
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id).pipe(tap((res) => { blockedBy = this.blockingTablesOf(res); })), blockedKey: 'room-type.deleteBlocked' });
    return gate.ok || !blockedBy ? gate : { ...gate, message: this.translate.instant('room-type.deleteBlockedBy', { tables: blockedBy }) };
  };


  /** Liệt kê loại bản ghi đang tham chiếu từ kết quả đếm («3 Phòng, 2 Tầng»); '' khi không đọc được hoặc không còn tham chiếu. Tham số: `res` phong bì của CountReferences. */
  private blockingTablesOf(res: unknown): string {
    const read = readCountResponse(res, this.responseAdapter, '');
    return read.ok ? read.rows.map((row) => `${(row.count ?? 0).toLocaleString('vi-VN')} ${this.referenceTableLabel(row.tableName ?? '')}`).join(', ') : '';
  }
  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu Tên loại phòng đang sửa + lời nhắc «chưa có phòng, đơn hay bảng giá nào tham chiếu; xoá xong mã và tên dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('room-type.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `room-type.refTable.<tableName>` (Room → «Phòng», ReservationRoom → «Phòng trong đơn đặt»…); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `room-type.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
