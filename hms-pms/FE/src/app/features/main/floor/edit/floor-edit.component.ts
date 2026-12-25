// edit/floor-edit.component.ts — M2 «Hộp thêm / sửa tầng» (screens.yaml FloorForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens FloorDeleteConfirm / FloorDeactivateConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). M6 (hàng loạt) nằm ở màn danh sách. Năm ô chia HAI nhóm có tiêu đề (gate C30, ≥ 5 ô): «Thông tin chính» (Khu vực* · Mã* · Tên*) và «Thiết lập» (Thứ tự* · Trạng thái).
//   • KHU VỰC (R-02-03-2, R-02-03-11; decisions #1, #5): hộp THÊM = ô chọn TÌM THEO API (`ct-select-for-api`, SearchActiveZones — CHỈ khu vực đang Sử dụng; dùng THẲNG vì `ct-field type="select-api"` không nối `errorText`, fe-patterns §B27 mục 2);
//     lỗi máy chủ gắn khoá `zoneId` («Khu vực không tồn tại» / «Khu vực KV-B đã ngừng sử dụng») và «bắt buộc» hiện qua `[errorText]`. Điền sẵn theo bộ lọc khu vực của lưới khi lọc đúng MỘT khu vực (`data.prefillZoneId`, CHỈ khi khu vực đó nằm trong
//     danh sách đang Sử dụng đã nạp — decisions #21). Hộp SỬA = ô CHỈ ĐỌC (disabled) hiện TÊN khu vực + ghi chú «Không đổi được sau khi tạo»: khu vực BẤT BIẾN, lệnh Sửa KHÔNG có `zoneId` (decisions #1).
//   • THỨ TỰ (R-02-03-8, R-02-03-9; fe-patterns §B25): số nguyên 0–9999. Hộp THÊM: GetNextOrder THEO KHU VỰC mỗi khi khu vực đổi, chừng nào người dùng CHƯA gõ / xoá ô Thứ tự (ô chưa «dirty» — hàm thuần `canApplyNextOrder`; giá trị do MÁY điền không làm ô «dirty», cũng như `markAllAsTouched()` của luồng nhảy-lỗi không làm ô «dirty»;
//     phản hồi của khu vực cũ về muộn bị bỏ). XOÁ TRẮNG ⇒ Lưu khoá và KHÔNG điền lại; KHÔNG tự tăng khi lưu. Hộp SỬA KHÔNG gọi GetNextOrder.
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng» (N = số phòng, mọi trạng thái), KHÔNG hộp xác nhận;
//     = 0 ⇒ hộp xác nhận chuẩn «Xóa tầng [Tên] của khu vực [Khu vực]?» (`[confirmMessage]`) → `deleteApi` chuẩn của base. BE Delete tự đếm lại (không tin giao diện) — R-02-03-14.
//   • M4 NGỪNG SỬ DỤNG (R-02-03-12, R-02-03-13): `saveApi` khi Sửa mà Trạng thái bật → tắt ⇒ CountReferences MỘT lần (qua `refConfirm.inDialog`, `blockedBy: activeCountOf`, `titleParams: { name }` — lõi `ui/dialogs` 2.7.0, thay khối `maskWhenActive` / `activeBlockOf`
//     chép tay của Zone / RoomType): còn phòng ĐANG Sử dụng ⇒ KHÔNG mở hộp (xác nhận cũng bị chặn) — VẪN gọi Edit để MÁY CHỦ chặn thật CHILD_ACTIVE «Tầng còn N phòng đang Sử dụng, không thể ngừng sử dụng» gắn ô Trạng thái và công tắc TỰ hiện câu đó
//     (ui/forms 1.20.0, không `<p>` chiếu tay); chỉ còn phòng đã ngừng ⇒ hộp cảnh báo «Ngừng sử dụng tầng [Tên]?» nêu số theo bảng (Phòng n) — Ngừng sử dụng ⇒ Edit, Huỷ ⇒ không ghi, giữ hộp; không còn tham chiếu ⇒ Edit thẳng.
//     Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed). Máy chủ KHÔNG ép cờ xác nhận (decisions #10) — bước chỉ ở giao diện. KHÔNG nút «Ngừng sử dụng các phòng của tầng» (decisions #4).
//   • Lỗi trùng Mã / Tên, miền Thứ tự (R-02-03-6): BE gắn khoá `field` ⇒ `g-dialog-footer` đặt `{ server }` lên ô `code` / `name` / `order` và ô chữ / số TỰ hiện dưới ô; PARENT_INACTIVE khi bật lại tầng dưới khu vực đang ngừng («Hãy dùng lại khu vực KV-B trước»)
//     và CHILD_ACTIVE gắn ô `status` ⇒ công tắc TỰ hiện. 403 `HOTEL_ACCESS_DENIED` do `errorInterceptor` xử lý (fe-patterns §B26).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`); Mã KHÔNG có luật tập ký tự (model.yaml Code).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { catchError, firstValueFrom, map, Observable, of, shareReplay, Subject, switchMap, take, tap } from 'rxjs';
import { notBlank, patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { activeCountOf, readCountResponse } from '@ui/dialogs/count-confirm/count-confirm';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import {
  FLOOR_CODE_MAX_LENGTH, FLOOR_NAME_MAX_LENGTH, FLOOR_ORDER_MAX, FLOOR_ORDER_MIN,
  FloorCommand, FloorDTO, FloorZoneOptionDTO,
} from '../floor.model';
import { FloorService } from '../floor.service';
import {
  buildSavePayload, canApplyNextOrder, isDeactivating, nextOrderOf, positiveIntOrNull, resolvePrefillZone, zoneOptionsOf,
} from '../floor.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import type { ContextChange } from '@core/services/role-context.service';

@Component({
  selector: 'app-floor-edit',
  templateUrl: './floor-edit.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [FloorService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FloorEditComponent
  extends BaseDialogModuleComponent<FloorDTO, FloorCommand, FloorService>
  implements OnInit {

  override modulePrefix = 'floor';

  private readonly destroyRef = inject(DestroyRef);

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /**
   * Danh sách khu vực ĐANG Sử dụng ban đầu của ô chọn Khu vực (hộp THÊM; tối đa 20 theo Mã) — nạp MỘT lần bằng SearchActiveZones rỗng và chia sẻ giữa ô chọn (hiện ngay khi mở, chưa cần gõ) và việc kiểm khu vực điền sẵn.
   * Lỗi nạp ⇒ danh sách rỗng (interceptor đã báo; người dùng vẫn gõ ≥ 2 ký tự để tìm).
   */
  zoneOptions$: Observable<FloorZoneOptionDTO[]> = of([]);

  /** Địa chỉ gốc để ô chọn Khu vực tự gọi tìm (GET, thêm `?key=`): chỉ khu vực đang Sử dụng (api.yaml SearchActiveZones). */
  readonly zoneApiUrl: string;

  /** Yêu cầu tính lại Thứ tự điền sẵn theo khu vực (Id khu vực); `switchMap` huỷ lượt cũ khi người dùng đổi khu vực nhanh. */
  private readonly nextOrderRequest$ = new Subject<number>();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Trạng thái bật sẵn, Thứ tự trống chờ GetNextOrder, Khu vực trống chờ người dùng / bộ lọc lưới — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<FloorEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: FloorCommand; dto: FloorDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; prefillZoneId?: number | null },
    injector: Injector,
  ) {
    super(injector, FloorService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.zoneApiUrl = this.service.activeZoneSearchUrl;
    // `zoneName` là ô CHỈ ĐỌC của hộp Sửa (disabled NGAY khi dựng form: `getAllControlOptions` chụp cờ `disabled` lúc dựng, fe-codegen-guide §1f) — không có trong thân lệnh, không tính vào hợp lệ của form.
    this.form = this.fb.group({
      id: [0],
      zoneId: [null, [Validators.required]],                                                                                                                                  // R-02-03-2 · bắt buộc khi Thêm; khu vực CÙNG khách sạn + đang Sử dụng do máy chủ kiểm lại
      zoneName: [{ value: null, disabled: true }, [Validators.required]],                                                                                                     // ô Khu vực chỉ đọc khi Sửa (decisions #1) — `required` chỉ để nhãn có dấu *
      code: [null, [Validators.required, notBlank, Validators.maxLength(FLOOR_CODE_MAX_LENGTH)]],                                                                             // R-02-03-3 · BR-M02-005/151 · model.yaml Code (≤ 50, KHÔNG luật tập ký tự)
      name: [null, [Validators.required, notBlank, Validators.maxLength(FLOOR_NAME_MAX_LENGTH)]],                                                                             // R-02-03-5 · BR-M02-006/151 · model.yaml Name (≤ 200)
      order: [null, [Validators.required, rangeWithMessage(FLOOR_ORDER_MIN, FLOOR_ORDER_MAX, 'floor.orderRange'), patternWithMessage(/^-?\d+$/, 'floor.integerOnly')]],   // R-02-03-8/9 · 0–9999 MỘT câu «từ … đến …» (PRD §6; không dùng min / max: hai câu «ít nhất / không quá»), điền sẵn bằng GetNextOrder khi Thêm; xoá trắng ⇒ Lưu khoá
      status: [true],                                                                                                                                                         // R-02-03-15 · mặc định bật (Sử dụng)
    });
  }

  /**
   * Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-02-03 luồng Sửa bước 1; base cập nhật `data.dto`, kèm `zoneName` cho ô Khu vực chỉ đọc) và đổ vào form;
   * không có dto (Thêm mới) ⇒ giữ giá trị đầu rồi nối luồng điền sẵn Thứ tự + nạp danh sách khu vực ban đầu (`initCreateMode`). Hộp Sửa KHÔNG gọi GetNextOrder / SearchActiveZones.
   */
  ngOnInit() {
    if (!this.isCreate) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-02-03-20; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      FloorCommand,
    );
    if (this.isCreate) this.initCreateMode();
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
    return this.errorResult(this.translate.instant('floor.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /** Hộp đang THÊM MỚI (không có bản ghi): hiện ô chọn Khu vực, điền sẵn Thứ tự theo khu vực. Hộp Sửa: ô Khu vực chỉ đọc. */
  get isCreate(): boolean {
    return !this.data?.dto;
  }

  /** Id tầng đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  // ── KHU VỰC + THỨ TỰ ĐIỀN SẴN (chỉ hộp Thêm) ────────────────────────────────

  /**
   * Chuẩn bị riêng cho hộp THÊM: (1) nối luồng «đổi khu vực ⇒ tính lại Thứ tự» (`switchMap` huỷ lượt cũ, phản hồi lỗi ⇒ bỏ qua, ô để trống); (2) nạp danh sách khu vực đang Sử dụng ban đầu (SearchActiveZones, MỘT lần, chia sẻ)
   * rồi điền sẵn Khu vực theo bộ lọc của lưới nếu hợp lệ. Tác dụng phụ: GET /SearchActiveZones; GET /GetNextOrder khi có khu vực. Lỗi mạng / HTTP đã được interceptor chung báo ⇒ nuốt tại đây (KHÔNG chặn mở hộp).
   */
  private initCreateMode(): void {
    this.nextOrderRequest$.pipe(
      switchMap((zoneId) => this.service.getNextOrder(zoneId).pipe(
        map((res) => ({ zoneId, order: this.responseAdapter.mutation(res).ok ? nextOrderOf(this.responseAdapter.payload<unknown>(res)) : null })),
        catchError(() => of({ zoneId, order: null as number | null })),
      )),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe(({ zoneId, order }) => this.applyNextOrder(zoneId, order));

    this.zoneOptions$ = this.service.searchActiveZones('').pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? zoneOptionsOf(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as FloorZoneOptionDTO[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.zoneOptions$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((list) => this.applyPrefillZone(list));
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở (Khu vực + Thứ tự TRỐNG vì chúng do máy điền SAU khi hộp mở, không nằm trong ảnh chụp lúc mở) ⇒ điền lại như lúc mở:
   * Khu vực theo bộ lọc của lưới (nếu hợp lệ) rồi GetNextOrder MỚI (tầng vừa lưu đã đổi số lớn nhất). Tác dụng phụ: GET /GetNextOrder khi có khu vực.
   */
  afterResetForNext(): void {
    if (!this.isCreate) return;
    this.zoneOptions$.pipe(take(1)).subscribe((list) => this.applyPrefillZone(list));
  }

  /**
   * Điền sẵn Khu vực từ bộ lọc của lưới (PRD 9.13): CHỈ khi lưới lọc đúng MỘT khu vực (Id do màn danh sách truyền qua `data.prefillZoneId`), khu vực đó nằm trong danh sách ĐANG Sử dụng vừa nạp (`resolvePrefillZone`) và người dùng
   * chưa chọn khu vực nào. Điền xong ⇒ yêu cầu GetNextOrder cho khu vực đó. Không điền ⇒ ô Khu vực + Thứ tự để trống. Tham số: `list` khu vực đang Sử dụng đã nạp.
   */
  private applyPrefillZone(list: FloorZoneOptionDTO[]): void {
    const id = resolvePrefillZone(this.data?.prefillZoneId, list);
    const zone = this.form.get('zoneId');
    if (id === null || !zone || zone.value) return;
    zone.setValue(id);   // máy điền ⇒ KHÔNG markAsDirty / markAsTouched
    this.cdr.markForCheck();
    this.nextOrderRequest$.next(id);
  }

  /**
   * Người dùng chọn / xoá một khu vực ở ô chọn: ghi Id vào ô `zoneId` (xoá ⇒ null) + đánh dấu đã sửa / đã chạm (để hiện lỗi «bắt buộc» và lỗi máy chủ). Chọn được khu vực ⇒ yêu cầu GetNextOrder để TÍNH LẠI Thứ tự theo khu vực mới
   * (chỉ điền nếu người dùng chưa gõ / xoá ô Thứ tự — `applyNextOrder`). Xoá khu vực ⇒ không đụng ô Thứ tự. Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá).
   */
  onZonePicked(value: unknown): void {
    const zone = this.form.get('zoneId');
    if (!zone) return;
    const id = positiveIntOrNull(value);
    zone.setValue(id);
    zone.markAsDirty();
    zone.markAsTouched();
    this.cdr.markForCheck();
    if (id !== null) this.nextOrderRequest$.next(id);
  }

  /**
   * Điền Thứ tự vừa tính vào ô khi ĐƯỢC PHÉP (`canApplyNextOrder`): người dùng chưa gõ / xoá ô (CHỈ `dirty` — KHÔNG tính `touched`: bấm Lưu khi form trống làm `markAllAsTouched()` chạm mọi ô, rồi người dùng mới chọn khu vực thì Thứ tự vẫn phải được điền) và khu vực đang chọn vẫn là khu vực đã hỏi.
   * Giá trị đặt bằng `setValue` (máy điền ⇒ ô KHÔNG dirty ⇒ lần đổi khu vực sau vẫn tính lại được). Phản hồi lỗi / lạ (`order` null) ⇒ không điền. Tham số: `zoneId` khu vực đã hỏi; `order` Thứ tự điền sẵn hoặc null.
   */
  private applyNextOrder(zoneId: number, order: number | null): void {
    const ctrl = this.form.get('order');
    if (order === null || !ctrl) return;
    if (!canApplyNextOrder({ requestedZoneId: zoneId, currentZoneId: this.form.get('zoneId')?.value, orderTouchedByUser: ctrl.dirty })) return;
    ctrl.setValue(order);
    this.cdr.markForCheck();
  }

  // ── LỖI DƯỚI Ô KHU VỰC ──────────────────────────────────────────────────────

  /**
   * Câu lỗi hiện dưới ô chọn Khu vực (`ct-select-for-api` KHÔNG phải CVA ⇒ phải truyền `[errorText]`): lỗi MÁY CHỦ đã đặt lên ô `zoneId` (khoá `server`: «Khu vực không tồn tại», «Khu vực KV-B đã ngừng sử dụng» — PARENT_INACTIVE khi Thêm);
   * hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại khu vực (`onZonePicked` đặt lại giá trị).
   */
  get zoneError(): string {
    const ctrl = this.form.get('zoneId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /**
   * Móc của luồng lưu của `g-dialog-footer` (`DialogSaveFlow`, `[jumpToInvalid]` — lõi tìm bằng `dialogRef.componentInstance`): bấm Lưu khi form còn ô lỗi ⇒ lõi `markAllAsTouched()`, gọi móc này, CHỜ MỘT KHUNG HÌNH rồi mới tìm lại ô `.ng-invalid`
   * đầu tiên để cuộn + focus. Ô chọn Khu vực (`ct-select-for-api`) chỉ mang lớp `ng-invalid` khi nhận `[errorText]` ở lần vẽ kế ⇒ móc ép vẽ lại hộp NGAY để lần tìm sau khung hình thấy ô này (Khu vực đứng đầu form) chứ không nhảy nhầm vào Mã.
   * Tác dụng phụ: `detectChanges()` của hộp. Hộp không có phần đóng được (accordion / tab) nên không cần mở phần nào.
   */
  beforeFocusInvalid(): void {
    this.cdr.detectChanges();
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveFloor`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên, miền Thứ tự,
   * khu vực, PARENT_INACTIVE, CHILD_ACTIVE mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Huỷ M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveFloor(isEdit);
  };

  /**
   * Ghi tầng. Thêm mới ⇒ Create (thân có `zoneId`). Sửa ⇒ thân KHÔNG có `zoneId`; nếu Trạng thái bật → tắt (`isDeactivating` so với `data.dto.status` vừa nạp bằng GetById) thì `refConfirm.inDialog` đếm tham chiếu MỘT lần:
   * còn phòng ĐANG Sử dụng (`blockedBy: activeCountOf`) ⇒ không mở hộp, vẫn gọi Edit để máy chủ chặn thật CHILD_ACTIVE (câu + số phòng hiện dưới công tắc); chỉ còn phòng đã ngừng ⇒ hộp M4 (khoá i18n `floor.confirm.deactivate.*`, mỗi dòng «bảng: số») —
   * Huỷ ⇒ trả null (không ghi, giữ hộp, không toast); không đếm được ⇒ trả phong bì lỗi (KHÔNG ghi, fail-closed); Ngừng sử dụng / không còn tham chiếu ⇒ Edit. Thân lệnh dựng bằng `buildSavePayload` (đủ khoá, Mã / Tên đã cắt khoảng trắng).
   * Trả NGUYÊN phong bì cho footer. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveFloor(isEdit: boolean): Promise<any> {
    const payload = buildSavePayload(this.form.getRawValue(), isEdit);
    if (isEdit && isDeactivating(this.data?.dto?.status, payload.status)) {
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(this.recordId),
        i18nPrefix: 'floor.confirm.deactivate',
        titleParams: { name: this.data?.dto?.name ?? payload.name },
        blockedBy: activeCountOf,
        lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);          // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (gate.outcome === 'cancelled' && !gate.blocked) return null;                // Huỷ M4 ⇒ không ghi, giữ hộp (R-02-03-13)
      // `gate.blocked` > 0 ⇒ còn phòng đang Sử dụng: xác nhận cũng vô ích, nên không hỏi — nhưng vẫn gọi Edit để MÁY CHỦ trả câu CHILD_ACTIVE (số phòng) gắn ô Trạng thái; số đếm chỉ là gợi ý giao diện (máy chủ mới là nơi chặn thật).
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    if (!isEdit) return firstValueFrom(this.service.create(payload));
    const res = await firstValueFrom(this.service.edit(withEditStamp(payload, this.data?.dto)));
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

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-02-03-14). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    // Câu chặn nêu LOẠI bản ghi đang dùng (dev 2026-12-24, luật 11): lấy từ chính lần đếm; không đọc được loại ⇒ giữ câu chung có {n}.
    let blockedBy = '';
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id).pipe(tap((res) => { blockedBy = this.blockingTablesOf(res); })), blockedKey: 'floor.deleteBlocked' });
    return gate.ok || !blockedBy ? gate : { ...gate, message: this.translate.instant('floor.deleteBlockedBy', { tables: blockedBy }) };
  };


  /** Liệt kê loại bản ghi đang tham chiếu từ kết quả đếm («3 Phòng, 2 Tầng»); '' khi không đọc được hoặc không còn tham chiếu. Tham số: `res` phong bì của CountReferences. */
  private blockingTablesOf(res: unknown): string {
    const read = readCountResponse(res, this.responseAdapter, '');
    return read.ok ? read.rows.map((row) => `${(row.count ?? 0).toLocaleString('vi-VN')} ${this.referenceTableLabel(row.tableName ?? '')}`).join(', ') : '';
  }
  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu Tên tầng + Tên khu vực của tầng đang sửa và lời nhắc «chưa có phòng nào; xoá xong mã và tên dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('floor.confirm.delete.message', {
      name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '',
      zone: this.data?.dto?.zoneName ?? this.form.get('zoneName')?.value ?? '',
    });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `floor.refTable.<tableName>` (Room → «Phòng»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `floor.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
