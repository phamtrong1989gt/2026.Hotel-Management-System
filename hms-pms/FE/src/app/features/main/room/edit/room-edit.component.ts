// edit/room-edit.component.ts — M2 «Hộp thêm / sửa phòng» (screens.yaml RoomForm, form-dialog dual) + hộp xác nhận bespoke M5 «Vẫn lưu» (RoomGateConfirm) và M2a Xoá (RoomDeleteConfirm). Gen bởi pt-dev (fe) (extends BaseDialogModuleComponent).
// UI/UX (decisions #9; dev duyệt xếp lại 2026-12-09, đợt «dễ nhập», chỉ FE): bản cơ bản theo ux/kinds/form-dialog (E1 — 6 ô nhập < 25 ⇒ hộp thường, KHÔNG toàn màn): THÊM = `dialog-lg`, SỬA = `dialog-xl` (hai khối con bên dưới form, CHỈ khi Sửa; Thêm ⇒ một dòng gợi ý).
// Ô hay nhập đứng đầu (Khu vực · Tầng · Loại phòng · Mã), Thứ tự + Trạng thái ở «Tuỳ chọn khác»; «Lưu và thêm mới» nhớ Khu vực · Tầng · Loại phòng và điền Thứ tự kế tiếp. KHÔNG route create / :id, KHÔNG CSS / màu / component riêng.
//   • KHU VỰC · TẦNG · LOẠI PHÒNG (R-02-05-5/9; decisions #11 — KHÁC Floor.ZoneId, ĐỔI ĐƯỢC khi sửa): ba `ct-select-for-api` DÙNG THẲNG (`ct-field type="select-api"` không nối `errorText`, fe-patterns §B27 mục 2). Tầng PHỤ THUỘC Khu vực bằng
//     `select-api` + `?zoneId=` (decisions #18 — KHÔNG `dependsOn`); đổi Khu vực ⇒ XOÁ lựa chọn Tầng (hàm thuần `floorAfterZoneChange`) và nạp lại danh sách tầng của khu vực mới; lỗi máy chủ «Tầng không thuộc khu vực đã chọn» hiện dưới ô Tầng.
//   • THỨ TỰ (R-02-05-8; recipe B25): hộp THÊM gọi GetNextOrder THEO TẦNG mỗi khi tầng đổi, chừng nào người dùng CHƯA gõ / xoá ô Thứ tự (`canApplyNextOrder`, chỉ `dirty`); hộp SỬA KHÔNG gọi.
//   • MÃ (R-02-05-13, dev 2026-12-09): Mã KHÔNG đổi được sau khi tạo — dù phòng chưa có tham chiếu nào (thay luật cũ «khoá khi đã dùng, mở khi đếm = 0»): hộp SỬA khoá ô Mã NGAY khi mở (trước `initFormWithDto`; biểu tượng khoá), KHÔNG mở khoá lại, KHÔNG ghi chú đếm tham chiếu; máy chủ từ chối CODE_IMMUTABLE nếu gửi Mã khác. Mã vẫn nằm trong `getRawValue()`.
//   • BA Ô BUỒNG PHÒNG (R-02-05-7, MOD-05 sở hữu): dải CHỈ XEM `ct-info` ở hộp SỬA (trạng thái · ghi chú · cập nhật lúc); hộp THÊM không hiện (máy chủ đặt Dirty).
//   • M5 «VẪN LƯU» (R-02-05-10/11/15; decisions #13): SỬA mà đổi Loại phòng / tắt Trạng thái ⇒ CheckGate (mỗi loại thay đổi một lần) + CountReferences (khi tắt) dựng MỘT hộp TRƯỚC khi ghi: có phòng Chặn ⇒ hộp chỉ «Đóng», KHÔNG ghi; có Cảnh báo
//     hoặc còn tham chiếu khi tắt ⇒ «Vẫn lưu» / «Huỷ» — «Vẫn lưu» gửi `confirmWarnings = true`; ngược lại ghi thẳng (`confirmWarnings = false` TƯỜNG MINH — lessons #13). Máy chủ ép lại ở lệnh Sửa; cảnh báo đếm tham chiếu DC-12 là bước giao diện.
//   • XOÁ (M2a, R-02-05-14): nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]` (`refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận) → hộp xác nhận chuẩn → `deleteApi`.
//   • HAI KHỐI CON (Phòng thông nhau / Ghi chú nâng cao): `app-room-connection-block` + `app-room-note-block`, quyền theo controller CỦA CHÚNG (childRoleKeys); CHỈ vẽ khi SỬA (hộp THÊM không vẽ khối nào — một dòng gợi ý); mỗi thao tác lưu riêng (không nằm trong nút Lưu).
//   • KHOÁ LẠC QUAN (A-140 C2, review Room 2026-12-02): lệnh Sửa gửi `expectedUpdatedDate` (`withEditStamp`, đọc ở LÚC GỬI từ `data.dto`); ERR-STATE ⇒ toast câu máy chủ + NẠP LẠI bản ghi (`isStaleReply`), không đóng hộp.
//   • ĐỔI KHÁCH SẠN khi hộp đang mở (lessons #25): `hotelChanged` (`onContextChanged` + `sameHotel`) chặn Lưu / Xoá — kiểm lại SAU mỗi `await` (đếm / cổng / hộp xác nhận).
//   • THÊM: công tắc Trạng thái ẨN và lệnh KHÔNG gửi `status` — phòng mới luôn Sử dụng (decisions #29, R-02-05-7).
//   • SỬA — NẠP KHÔNG NHÁY (dev 2026-12-06, `ui-snap --probe-form` bước d; `form-dialog.md` T2): `patchDtoOnce` + `detailApi()` chờ chi tiết CÙNG ba danh sách ban đầu (`detailWithOptions`, `room-edit-open.util.ts`) rồi mới đổ dto một lần;
//     thân hộp vô hình giữ chỗ trong lúc chờ. Nhãn ô chọn lấy từ MỘT nguồn (mục của danh sách «Mã - Tên»); `selectedLabel` (tên dòng lưới) chỉ là dự phòng cho mục đã lưu mà danh sách không có — decisions #35; hộp THÊM dùng CHÍNH ô này cho nhãn lúc người dùng chọn (mục chọn bằng tìm kiếm ngoài 20 mục đầu, nhớ lại sau «Lưu và thêm mới»).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { AsyncPipe } from '@angular/common';
import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { BehaviorSubject, Observable, Subject, catchError, distinctUntilChanged, firstValueFrom, map, of, shareReplay, switchMap, take } from 'rxjs';
import { notBlank, patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import type { ContextChange } from '@core/services/role-context.service';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import {
  ROOM_CODE_MAX_LENGTH, ROOM_ORDER_MAX, ROOM_ORDER_MIN,
  RoomCommand, RoomDTO, RoomFloorOptionDTO, RoomGateKind, RoomTypeOptionDTO, RoomZoneOptionDTO,
} from '../room.model';
import { RoomService } from '../room.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import {
  buildCreatePayload, buildEditPayload, canApplyNextOrder, childRoleKeys, floorAfterZoneChange, gateItemsOf, gateKindsOf, gateLines, isDeactivating, mergeGateItems, nextOrderOf,
  optionsOf, pickedLabelOf, positiveIntOrNull, referenceRowsOf, referenceTotal, saveConfirmMode, summarizeGate, type ChildRoleKeys, type PickedField,
} from '../room.util';
import { RoomConnectionBlockComponent } from '../blocks/room-connection-block.component';
import { RoomNoteBlockComponent } from '../blocks/room-note-block.component';
import { detailWithOptions, zoneIdAtOpen } from './room-edit-open.util';

@Component({
  selector: 'app-room-edit',
  templateUrl: './room-edit.component.html',
  imports: [SharedModule, AsyncPipe, CtSelectForApiComponent, RoomConnectionBlockComponent, RoomNoteBlockComponent],
  providers: [RoomService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomEditComponent
  extends BaseDialogModuleComponent<RoomDTO, RoomCommand, RoomService>
  implements OnInit {

  override modulePrefix = 'room';

  /**
   * Hộp Sửa có API chi tiết (GetById) ⇒ đổ dto MỘT lần, im lặng, SAU khi chi tiết VÀ ba danh sách ban đầu (khu vực · tầng · loại phòng — xem `detailApi`) đã về; trong lúc chờ thân hộp vô hình giữ chỗ (`ux/kinds/form-dialog.md` T2).
   * Lý do (probe-form bước d, đỏ 2026-12-06): dòng lưới chỉ có TÊN («Tầng 1»), danh sách trả «Mã - Tên» («TANG_1 - Tầng 1») — nhãn ô chọn đổi chữ ngay trước mắt người dùng khi danh sách về sau. Nay ô chọn mở ra là đã có đủ danh sách ⇒ nhãn lấy MỘT nguồn (danh sách), không còn nhãn nháp.
   */
  protected override readonly patchDtoOnce = true;

  private readonly destroyRef = inject(DestroyRef);

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. Ở đây chỉ dùng `deleteGate` (móc `[beforeDelete]`). */
  private readonly refConfirm = createCountConfirm();

  /** Địa chỉ ô chọn Khu vực / Loại phòng (ct-select-for-api tự gọi tìm, nối `?key=`). Ô Tầng dùng `floorSearchUrl` (đổi theo khu vực đang chọn). */
  readonly zoneApiUrl: string;
  readonly roomTypeApiUrl: string;

  /** Khu vực (loại Hotel, đang Sử dụng) và Loại phòng (đang Sử dụng) ban đầu của hai ô chọn — nạp MỘT lần, chia sẻ. Lỗi nạp ⇒ rỗng (interceptor đã báo; vẫn gõ ≥ 2 ký tự để tìm). */
  zoneOptions$: Observable<RoomZoneOptionDTO[]> = of([]);
  roomTypeOptions$: Observable<RoomTypeOptionDTO[]> = of([]);

  /** Khu vực đang chọn (Id) — nguồn của danh sách Tầng: mỗi lần đổi nạp lại tầng của khu vực mới (khu vực trống ⇒ danh sách rỗng, đúng với SearchFloors). */
  private readonly zoneId$ = new BehaviorSubject<number | null>(null);
  /** Tầng ban đầu của khu vực đang chọn (đang Sử dụng); `switchMap` huỷ lượt cũ khi người dùng đổi khu vực nhanh. */
  readonly floorOptions$: Observable<RoomFloorOptionDTO[]> = this.zoneId$.pipe(
    distinctUntilChanged(),
    switchMap((zoneId) => (zoneId === null ? of([] as RoomFloorOptionDTO[]) : this.service.searchFloors(zoneId, '').pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? optionsOf<RoomFloorOptionDTO>(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as RoomFloorOptionDTO[])),
    ))),
    shareReplay({ bufferSize: 1, refCount: false }),
  );

  /** Yêu cầu tính lại Thứ tự điền sẵn theo tầng (Id tầng); `switchMap` huỷ lượt cũ khi người dùng đổi tầng nhanh. */
  private readonly nextOrderRequest$ = new Subject<number>();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Trạng thái bật sẵn, Thứ tự trống chờ GetNextOrder, ba khoá ngoại trống chờ người dùng). */
  constructor(
    dialogRef: MatDialogRef<RoomEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: RoomCommand; dto: RoomDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; prefillRoomTypeId?: number | null },
    injector: Injector,
  ) {
    super(injector, RoomService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.zoneApiUrl = this.service.zoneSearchUrl;
    this.roomTypeApiUrl = this.service.roomTypeSearchUrl;
    this.form = this.fb.group({
      id: [0],
      zoneId: [null, [Validators.required]],                                                                                                                       // R-02-05-5/9 · khu vực loại Hotel, đang Sử dụng — máy chủ kiểm lại
      floorId: [null, [Validators.required]],                                                                                                                      // R-02-05-5/9 · tầng THUỘC khu vực đã chọn — máy chủ kiểm lại
      roomTypeId: [null, [Validators.required]],                                                                                                                   // R-02-05-5/9 · loại phòng đang Sử dụng
      code: [null, [Validators.required, notBlank, Validators.maxLength(ROOM_CODE_MAX_LENGTH)]],                                                                   // R-02-05-2/3 · ≤ 50, KHÔNG cột Tên
      order: [null, [Validators.required, rangeWithMessage(ROOM_ORDER_MIN, ROOM_ORDER_MAX, 'room.orderRange'), patternWithMessage(/^-?\d+$/, 'room.integerOnly')]],   // R-02-05-8 · 0–9999 MỘT câu «từ … đến …»; điền sẵn bằng GetNextOrder khi Thêm
      status: [true],                                                                                                                                              // R-02-05-10 · mặc định bật (Sử dụng)
    });
  }

  /**
   * Khởi tạo form của hộp: Sửa ⇒ KHOÁ ô Mã NGAY (trước khi dựng `controlOptions` — ảnh chụp `disabled` lúc dựng, fe-codegen-guide §1f; B25 mục 5) rồi nhờ base nạp lại bản MỚI NHẤT bằng GetById (R-02-05 «Sửa» bước 1); nạp xong `afterLoaded`
   * nạp tầng của khu vực (ô Mã giữ khoá — R-02-05-13, dev 2026-12-09). Thêm ⇒ nối luồng Thứ tự điền sẵn + nạp danh sách khu vực / loại phòng ban đầu.
   */
  ngOnInit() {
    if (!this.isCreate) this.form.get('code')?.disable({ emitEvent: false });
    // THỨ TỰ có chủ ý (probe-form bước d): ba danh sách ban đầu + khu vực của Tầng dựng TRƯỚC `initFormWithDto`, vì `detailApi()` (gọi bên trong nó) chờ cả ba cùng chi tiết (`detailWithOptions`) — hộp `patchDtoOnce` chưa đổ dto
    // vào form ở bước này nên khu vực lấy từ dòng lưới (`zoneIdAtOpen`); không thì danh sách Tầng chỉ bắt đầu nạp SAU khi hộp hiện và nhãn Tầng đổi chữ.
    this.zoneOptions$ = this.loadOptions<RoomZoneOptionDTO>(this.service.searchZones(''));
    this.roomTypeOptions$ = this.loadOptions<RoomTypeOptionDTO>(this.service.searchRoomTypes(''));
    this.zoneId$.next(zoneIdAtOpen(this.form.get('zoneId')?.value, this.data?.dto));
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => this.afterLoaded(),
      RoomCommand,
    );
    if (this.isCreate) this.initCreateMode();
  }

  /**
   * Lượt nạp chi tiết của hộp Sửa (cũng là lượt «nạp lại» sau ERR-STATE): chi tiết GetById CHỜ thêm ba danh sách ban đầu (Khu vực · Tầng của khu vực · Loại phòng) rồi mới phát — base chỉ đổ dto + hiện thân hộp khi lượt này phát,
   * nên ô chọn nhận giá trị khi danh sách đã có ⇒ nhãn «Mã - Tên» ngay từ lần vẽ đầu, không còn nhãn nháp «Tên» đổi chữ sau (xem `room-edit-open.util.ts`). Hộp Thêm không có chi tiết ⇒ không tới đây.
   */
  override detailApi(): Observable<any> {
    return detailWithOptions(super.detailApi(), { zones: this.zoneOptions$, floors: this.floorOptions$, roomTypes: this.roomTypeOptions$ });
  }

  /** Nạp MỘT danh sách rút gọn cho ô chọn: phong bì lỗi / lỗi mạng ⇒ rỗng; chia sẻ kết quả (không gọi lại khi vẽ lại). Tham số: `source` Observable phong bì của API tìm. Trả về: Observable danh sách đã làm sạch. */
  private loadOptions<T extends { id: number; code: string; name: string; displayName: string }>(source: Observable<any>): Observable<T[]> {
    return source.pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? optionsOf<T>(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as T[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (lessons #25 — khuôn floor-edit) ───────────────────────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi, số đếm và cổng thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('room.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /** Hộp đang THÊM MỚI (không có bản ghi): điền sẵn Thứ tự theo tầng, hiện gợi ý thiếu khu vực / loại phòng, KHÔNG vẽ hai khối con (một dòng gợi ý). Hộp Sửa: nạp bản ghi; ô Mã LUÔN khoá (R-02-05-13, kể cả phòng chưa có tham chiếu). */
  get isCreate(): boolean {
    return !this.data?.dto;
  }

  /** Id phòng đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  // ── QUYỀN HAI KHỐI CON (theo controller CỦA CHÚNG, fail-closed) ───────────────

  /** Khoá quyền của hai controller con, nhớ theo THAM CHIẾU của `categoryData.roleControllers` (getter trả CÙNG đối tượng khi danh mục không đổi — binding `[keys]` không được nhận đối tượng mới mỗi vòng, dev-mode NG0100). */
  private keysMemo?: { src: unknown; connection: ChildRoleKeys; note: ChildRoleKeys };

  /** Khoá quyền (Index · Edit · Delete) của controller RoomConnection / RoomAdvancedNote đọc từ `categoryData.roleControllers` (thiếu ⇒ khoá giả ⇒ ẩn khối / nút — fail-closed). */
  get connectionKeys(): ChildRoleKeys { return this.childKeys().connection; }

  /** Khoá quyền (Index · Edit · Delete) của controller RoomAdvancedNote (khối Ghi chú nâng cao); fail-closed như `connectionKeys`. */
  get noteKeys(): ChildRoleKeys { return this.childKeys().note; }

  /** Dựng (hoặc lấy lại) bộ khoá quyền của hai controller con theo danh mục quyền hiện có. */
  private childKeys(): { connection: ChildRoleKeys; note: ChildRoleKeys } {
    const src = this.categoryData?.roleControllers;
    if (!this.keysMemo || this.keysMemo.src !== src) this.keysMemo = { src, connection: childRoleKeys(src, 'RoomConnection'), note: childRoleKeys(src, 'RoomAdvancedNote') };
    return this.keysMemo;
  }

  /** Danh mục loại ghi chú (`advancedNoteTypes`: `{ id, name }`) để khối Ghi chú dịch cột Loại; chưa về ⇒ null. */
  get noteTypes(): ReadonlyArray<{ id: number; name: string }> | null {
    const src = this.categoryData?.['advancedNoteTypes'];
    return Array.isArray(src) ? src : null;
  }

  // ── NẠP XONG ─────────────────────────────────────────────────────────────────

  /**
   * Hook sau khi GetById về (hộp SỬA, cả lần «Nạp lại»): nạp lại tầng theo khu vực vừa nạp. Ô Mã KHÔNG mở khoá ở đây (R-02-05-13, dev 2026-12-09: Mã bất biến sau khi tạo, kể cả phòng chưa có tham chiếu).
   * Tác dụng phụ: phát Id khu vực cho ô Tầng + đánh dấu vẽ lại.
   */
  private afterLoaded(): void {
    this.zoneId$.next(positiveIntOrNull(this.form.get('zoneId')?.value));
    this.cdr.markForCheck();
  }

  // ── THÊM: THỨ TỰ ĐIỀN SẴN THEO TẦNG ──────────────────────────────────────────

  /**
   * Chuẩn bị riêng cho hộp THÊM: nối luồng «đổi tầng ⇒ tính lại Thứ tự» (`switchMap` huỷ lượt cũ; phản hồi lỗi ⇒ bỏ qua, ô để trống) và điền sẵn Loại phòng theo bộ lọc của lưới (khi lọc đúng MỘT loại, và loại đó nằm trong danh sách đang Sử dụng).
   * Tác dụng phụ: GET /GetNextOrder khi có tầng. Lỗi mạng / HTTP đã được interceptor chung báo ⇒ nuốt tại đây (KHÔNG chặn mở hộp).
   */
  private initCreateMode(): void {
    this.nextOrderRequest$.pipe(
      switchMap((floorId) => this.service.getNextOrder(floorId).pipe(
        map((res) => ({ floorId, order: this.responseAdapter.mutation(res).ok ? nextOrderOf(this.responseAdapter.payload<unknown>(res)) : null })),
        catchError(() => of({ floorId, order: null as number | null })),
      )),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe(({ floorId, order }) => this.applyNextOrder(floorId, order));

    this.zoneOptions$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((list) => { this.zonesEmpty = list.length === 0; this.cdr.markForCheck(); });
    this.roomTypeOptions$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((list) => { this.roomTypesEmpty = list.length === 0; this.cdr.markForCheck(); });
    const prefill = positiveIntOrNull(this.data?.prefillRoomTypeId);
    if (prefill !== null) {
      this.roomTypeOptions$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((list) => {
        const ctrl = this.form.get('roomTypeId');
        if (ctrl && !ctrl.value && list.some((t) => t.id === prefill)) { ctrl.setValue(prefill); this.cdr.markForCheck(); }   // máy điền ⇒ KHÔNG markAsDirty / markAsTouched
      });
    }
  }

  /**
   * Khu vực · Tầng · Loại phòng của lần Lưu thêm mới vừa rồi, để chọn lại khi «Lưu và thêm mới» (nhập tiếp nhiều phòng cùng tầng, cùng loại). Nhớ THEO ID, không đối chiếu danh sách ban đầu: máy chủ chỉ trả tối đa 20 mục mỗi danh sách
   * (`MaxOptions`), mục chọn bằng tìm kiếm có thể nằm ngoài — lọc qua danh sách ban đầu sẽ làm rơi nó (kéo theo Tầng + Thứ tự). Máy chủ vẫn kiểm lại khi Lưu.
   */
  private keptForNext: { zoneId: number | null; floorId: number | null; roomTypeId: number | null } = { zoneId: null, floorId: null, roomTypeId: null };

  /** Nhãn «Mã - Tên» của mục người dùng CHỌN ở mỗi ô, kèm Id (xem `rememberLabel`). Không xoá khi form về giá trị lúc mở: nhãn chỉ được dùng khi Id còn đúng giá trị đang chọn (`selectLabel`) — nên mục được chọn lại sau «Lưu và thêm mới» có nhãn ngay. */
  private picked: Partial<Record<PickedField, { id: number; label: string }>> = {};

  /** Đặt giá trị một ô khi MÁY điền (không phải người dùng): không phát sự kiện, không đánh dấu `dirty` / `touched`. */
  private setQuietly(name: string, value: unknown): void {
    this.form.get(name)?.setValue(value, { emitEvent: false });
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở (ba khoá ngoại + Thứ tự TRỐNG) rồi CHỌN LẠI Khu vực · Tầng · Loại phòng vừa dùng (`keptForNext`, THEO ID — không lọc qua danh sách ban đầu; nhãn lấy từ `picked` qua `[selectedLabel]`)
   * và tính lại Thứ tự = số kế tiếp của tầng (GetNextOrder). Tầng chỉ giữ khi Khu vực được giữ. Không có Loại phòng để giữ ⇒ điền theo bộ lọc của lưới như lúc mở. Giá trị chọn lại KHÔNG đánh dấu `dirty` ⇒ đóng hộp ngay không bị hỏi bỏ thay đổi.
   * Tác dụng phụ: phát `zoneId$` (Khu vực không giữ được ⇒ null, ô Tầng nạp lại rỗng); GET /GetNextOrder khi giữ được Tầng.
   */
  afterResetForNext(): void {
    if (!this.isCreate) return;
    const { zoneId, floorId, roomTypeId } = this.keptForNext;
    const prefill = positiveIntOrNull(this.data?.prefillRoomTypeId);
    const zoneKept = zoneId;
    const floorKept = zoneKept !== null ? floorId : null;
    const typeKept = roomTypeId;
    this.setQuietly('zoneId', zoneKept);
    this.setQuietly('floorId', floorKept);
    this.setQuietly('roomTypeId', typeKept);
    this.zoneId$.next(zoneKept);
    if (floorKept !== null) this.nextOrderRequest$.next(floorKept);
    if (typeKept === null && prefill !== null) {
      this.roomTypeOptions$.pipe(take(1), takeUntilDestroyed(this.destroyRef)).subscribe((types) => {
        if (types.some((t) => t.id === prefill) && !this.form.get('roomTypeId')?.value) { this.setQuietly('roomTypeId', prefill); this.cdr.markForCheck(); }
      });
    }
    this.cdr.markForCheck();
  }

  /**
   * Điền Thứ tự vừa tính vào ô khi ĐƯỢC PHÉP (`canApplyNextOrder`): người dùng chưa gõ / xoá ô (CHỈ `dirty`) và tầng đang chọn vẫn là tầng đã hỏi. Giá trị đặt bằng `setValue` (máy điền ⇒ ô KHÔNG dirty ⇒ đổi tầng sau vẫn tính lại được).
   * Phản hồi lỗi / lạ (`order` null) ⇒ không điền. Tham số: `floorId` tầng đã hỏi; `order` Thứ tự điền sẵn hoặc null.
   */
  private applyNextOrder(floorId: number, order: number | null): void {
    const ctrl = this.form.get('order');
    if (order === null || !ctrl) return;
    if (!canApplyNextOrder({ requestedFloorId: floorId, currentFloorId: this.form.get('floorId')?.value, orderTouchedByUser: ctrl.dirty })) return;
    ctrl.setValue(order);
    this.cdr.markForCheck();
  }

  // ── BA Ô CHỌN (Khu vực → Tầng · Loại phòng) ──────────────────────────────────

  /** Địa chỉ ô chọn Tầng: kèm `?zoneId=` của khu vực đang chọn (chưa chọn ⇒ không có tham số ⇒ máy chủ trả rỗng). */
  get floorApiUrl(): string {
    return this.service.floorSearchUrl(positiveIntOrNull(this.form.get('zoneId')?.value));
  }

  /**
   * Người dùng chọn / xoá Khu vực: ghi Id vào ô `zoneId` + đánh dấu đã sửa / đã chạm; ĐỔI sang khu vực khác ⇒ XOÁ lựa chọn Tầng (`floorAfterZoneChange`, decisions #11 / #18 — tầng cũ thuộc khu vực cũ) và nạp lại danh sách tầng theo khu vực mới.
   * Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá); `shown` danh sách đang hiện của ô chọn (để nhớ nhãn mục vừa chọn — xem `rememberLabel`). Tác dụng phụ: GET /SearchFloors (qua `zoneId$`).
   */
  onZonePicked(value: unknown, shown?: unknown): void {
    const zone = this.form.get('zoneId');
    const floor = this.form.get('floorId');
    if (!zone || !floor) return;
    const next = positiveIntOrNull(value);
    const keptFloor = floorAfterZoneChange(zone.value, next, floor.value);
    zone.setValue(next);
    zone.markAsDirty();
    zone.markAsTouched();
    if (keptFloor !== positiveIntOrNull(floor.value)) { floor.setValue(keptFloor); floor.markAsDirty(); }
    this.rememberLabel('zoneId', next, shown);
    this.zoneId$.next(next);
    this.cdr.markForCheck();
  }

  /** Người dùng chọn / xoá Tầng: ghi Id vào ô `floorId`; chọn được tầng ở hộp THÊM ⇒ yêu cầu GetNextOrder để tính lại Thứ tự theo tầng mới (`applyNextOrder`). Tham số: `value` giá trị ô chọn phát ra; `shown` danh sách đang hiện của ô chọn (nhớ nhãn). */
  onFloorPicked(value: unknown, shown?: unknown): void {
    const floor = this.form.get('floorId');
    if (!floor) return;
    const id = positiveIntOrNull(value);
    floor.setValue(id);
    floor.markAsDirty();
    floor.markAsTouched();
    this.rememberLabel('floorId', id, shown);
    this.cdr.markForCheck();
    if (this.isCreate && id !== null) this.nextOrderRequest$.next(id);
  }

  /** Người dùng chọn / xoá Loại phòng: ghi Id vào ô `roomTypeId` + đánh dấu đã sửa / đã chạm. Tham số: `value` giá trị ô chọn phát ra; `shown` danh sách đang hiện của ô chọn (nhớ nhãn). */
  onRoomTypePicked(value: unknown, shown?: unknown): void {
    const ctrl = this.form.get('roomTypeId');
    if (!ctrl) return;
    const id = positiveIntOrNull(value);
    ctrl.setValue(id);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.rememberLabel('roomTypeId', id, shown);
    this.cdr.markForCheck();
  }

  /**
   * Nhớ nhãn «Mã - Tên» của mục vừa chọn (lấy từ danh sách đang hiện của ô chọn lúc chọn — `ct-select-for-api` đã gộp mục chọn vào đó) để `selectedLabel` có chữ khi mục KHÔNG nằm trong danh sách ban đầu
   * (chọn bằng tìm kiếm, ngoài 20 mục đầu) — nhất là sau «Lưu và thêm mới», lúc ô được chọn lại bằng mã. Chọn mục không có nhãn / xoá lựa chọn ⇒ bỏ nhãn cũ của ô. Tham số: `field` ô; `id` Id vừa chọn; `shown` danh sách đang hiện.
   */
  private rememberLabel(field: PickedField, id: number | null, shown: unknown): void {
    const label = id === null ? null : pickedLabelOf(shown, id);
    if (id !== null && label !== null) this.picked[field] = { id, label };
    else delete this.picked[field];
  }

  /** Câu lỗi dưới một ô chọn (`ct-select-for-api` KHÔNG phải CVA ⇒ phải truyền `[errorText]`): lỗi MÁY CHỦ đã đặt lên ô (khoá `server`) hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Tham số: `name` tên ô trong form. */
  private selectError(name: string): string {
    const ctrl = this.form.get(name);
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Câu lỗi dưới ô Khu vực (lỗi máy chủ «Khu vực không hợp lệ / đã ngừng sử dụng» hoặc «bắt buộc»); '' khi hợp lệ. */
  get zoneError(): string { return this.selectError('zoneId'); }

  /** Câu lỗi dưới ô Tầng (vd «Tầng không thuộc khu vực đã chọn» khi đổi Khu vực mà giữ Tầng cũ — decisions #11) hoặc «bắt buộc»; '' khi hợp lệ. */
  get floorError(): string { return this.selectError('floorId'); }

  /** Câu lỗi dưới ô Loại phòng (lỗi máy chủ hoặc «bắt buộc»); '' khi hợp lệ. */
  get roomTypeError(): string { return this.selectError('roomTypeId'); }

  /**
   * Nhãn DỰ PHÒNG của ô chọn (`[selectedLabel]` — chỉ dùng khi danh sách của ô không có mục đang chọn). Hộp SỬA: tên ĐÃ LƯU của dòng, chỉ khi ô vẫn giữ giá trị đã lưu (đổi sang giá trị khác ⇒ null, danh sách tự có mục mới).
   * Hộp THÊM: nhãn lúc người dùng chọn (`picked`), chỉ khi Id còn đúng giá trị đang chọn — kể cả giá trị được chọn lại sau «Lưu và thêm mới». Tham số: `field` tên ô; `name` tên đã lưu (hộp Sửa).
   */
  private selectLabel(field: PickedField, name: string | undefined): string | null {
    const current = positiveIntOrNull(this.form.get(field)?.value);
    const dto = this.data?.dto;
    if (dto) return name && current === dto[field] ? name : null;
    const picked = this.picked[field];
    return picked && picked.id === current ? picked.label : null;
  }

  /** Tên Khu vực đã lưu cho ô chọn hiện đúng tên trước khi danh sách nạp xong (null khi người dùng đã đổi khu vực). */
  get zoneLabel(): string | null { return this.selectLabel('zoneId', this.data?.dto?.zoneName); }

  /** Tên Tầng đã lưu cho ô chọn (null khi người dùng đã đổi tầng / khu vực). */
  get floorLabel(): string | null { return this.selectLabel('floorId', this.data?.dto?.floorName); }

  /** Tên Loại phòng đã lưu cho ô chọn (null khi người dùng đã đổi loại phòng). */
  get roomTypeLabel(): string | null { return this.selectLabel('roomTypeId', this.data?.dto?.roomTypeName); }

  /** Hộp THÊM mà khách sạn CHƯA có khu vực / loại phòng đang Sử dụng (danh sách ban đầu rỗng SAU KHI nạp xong) ⇒ cờ để hiện gợi ý «hãy tạo … trước» (R-02-05-6). null = chưa biết (không nháy gợi ý khi đang nạp). */
  zonesEmpty: boolean | null = null;
  roomTypesEmpty: boolean | null = null;

  /**
   * Móc của luồng lưu của `g-dialog-footer` (`[jumpToInvalid]`): bấm Lưu khi form còn ô lỗi ⇒ lõi `markAllAsTouched()`, gọi móc này, CHỜ MỘT KHUNG HÌNH rồi mới tìm ô `.ng-invalid` đầu tiên. Ô chọn (`ct-select-for-api`) chỉ mang lớp
   * `ng-invalid` khi nhận `[errorText]` ở lần vẽ kế ⇒ móc ép vẽ lại hộp NGAY. Tác dụng phụ: `detectChanges()` của hộp.
   */
  beforeFocusInvalid(): void {
    this.cdr.detectChanges();
  }

  // ── LƯU (Create / Edit) + M5 «VẪN LƯU» ───────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ Thêm gửi `buildCreatePayload`; Sửa đi qua `saveEdit` (cổng GATE-08 + cảnh báo DC-12). Tham số `isEdit` do `g-dialog-footer` cấp. Trả về Promise phong bì để footer toast + đóng
   * (lỗi mang `field` ⇒ footer đặt lỗi lên đúng ô), hoặc `null` khi người dùng Huỷ / bị Chặn ở M5 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    if (!isEdit) {
      const raw = this.form.getRawValue();
      this.keptForNext = { zoneId: positiveIntOrNull(raw['zoneId']), floorId: positiveIntOrNull(raw['floorId']), roomTypeId: positiveIntOrNull(raw['roomTypeId']) };
      return firstValueFrom(this.service.create(buildCreatePayload(raw)));
    }
    return this.saveEdit();
  };

  /**
   * Ghi MỘT lần Sửa. Đổi Loại phòng / tắt Trạng thái ⇒ M5: CheckGate cho từng loại thay đổi (gộp theo phòng, mức nặng nhất) + CountReferences khi tắt; `saveConfirmMode`: Chặn ⇒ hộp CHỈ-ĐÓNG, trả null (không ghi); Cảnh báo / còn tham chiếu ⇒ hộp
   * «Vẫn lưu» / «Huỷ» (Huỷ ⇒ null; «Vẫn lưu» ⇒ `confirmWarnings = true`); không vướng ⇒ ghi thẳng. Không đọc được cổng / không đếm được (phong bì lỗi) ⇒ trả phong bì lỗi, KHÔNG ghi (fail-closed); lỗi mạng / HTTP ⇒ ném cho footer bắt.
   * Tác dụng phụ: POST /CheckGate, GET /CountReferences, mở hộp xác nhận, PUT /Edit.
   */
  private async saveEdit(): Promise<any> {
    const raw = this.form.getRawValue();
    const kinds = gateKindsOf(this.data?.dto, raw);
    let confirmWarnings = false;
    if (kinds.length) {
      const deactivating = isDeactivating(this.data?.dto?.status, raw['status']);
      const preview = await this.previewChange(kinds, deactivating);
      if (this.hotelChanged) return this.hotelChangedResult();   // đổi khách sạn trong lúc xem trước cổng / đếm ⇒ không hỏi, không ghi (lessons #25)
      if ('failed' in preview) return this.errorResult(preview.failed);
      const mode = saveConfirmMode(preview.gate, deactivating, preview.refTotal);
      if (mode === 'block') { await this.showBlocked(preview.gate); return null; }
      if (mode === 'confirm') {
        if (!(await this.askStillSave(preview.gate, preview.refs))) return null;
        confirmWarnings = true;
      }
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc hộp «Vẫn lưu» / Chặn đang mở ⇒ không gửi
    const res = await firstValueFrom(this.service.edit(withEditStamp(buildEditPayload(raw, confirmWarnings), this.data?.dto)));
    return isStaleReply(this.responseAdapter.mutation(res)) ? this.reloadAfterStale(res) : res;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-140 C2): phòng đã bị người khác sửa / ngừng sử dụng hàng loạt / xoá sau lúc mở hộp ⇒ toast câu của máy chủ («… hãy tải lại rồi làm lại»), NẠP LẠI bản ghi mới nhất (GetById — mốc mới; ô Mã vẫn khoá)
   * và trả null (footer không toast «đã lưu», không đóng, không đặt lỗi dưới ô). Phòng đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại». Tham số: `res` phong bì của Edit. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback)
    this.cdr.markForCheck();
    return null;
  }

  /**
   * Xem trước M5: CheckGate cho MỖI loại thay đổi (tuần tự, một phòng) rồi gộp, và CountReferences khi đang tắt Trạng thái. Phong bì lỗi của một trong hai ⇒ `{ failed }` (câu của máy chủ hoặc câu «không đọc được»); lỗi mạng ném lên.
   * Tham số: `kinds` loại thay đổi cần kiểm; `deactivating` lần Lưu tắt Trạng thái. Trả về: kết quả cổng đã gộp + dòng / tổng tham chiếu, hoặc `{ failed }`.
   */
  private async previewChange(kinds: RoomGateKind[], deactivating: boolean): Promise<{ gate: ReturnType<typeof mergeGateItems>; refs: ReturnType<typeof referenceRowsOf>; refTotal: number } | { failed: string }> {
    const lists: ReturnType<typeof gateItemsOf>[] = [];
    for (const kind of kinds) {
      const res = await firstValueFrom(this.service.checkGate([this.recordId], kind));
      const m = this.responseAdapter.mutation(res);
      if (!m.ok) return { failed: m.message || this.translate.instant('base.msg-not-data') };
      lists.push(gateItemsOf(this.responseAdapter.payload<unknown>(res)));
    }
    let refs: ReturnType<typeof referenceRowsOf> = [];
    if (deactivating) {
      const res = await firstValueFrom(this.service.countReferences(this.recordId));
      const m = this.responseAdapter.mutation(res);
      if (!m.ok) return { failed: m.message || this.translate.instant('base.msg-not-data') };
      refs = referenceRowsOf(this.responseAdapter.payload<unknown>(res));
    }
    return { gate: mergeGateItems(lists), refs, refTotal: referenceTotal(refs) };
  }

  /** Hộp «Không lưu được» (M5, phòng bị CHẶN — vd đang Checkin): CHỈ nút «Đóng», nêu nguyên văn thông điệp của bên đăng ký cổng; không ghi. Tham số: `gate` kết quả cổng đã gộp. */
  private async showBlocked(gate: ReturnType<typeof mergeGateItems>): Promise<void> {
    const lines = gateLines(summarizeGate(gate).blockedItems, 5, (n) => this.translate.instant('room.confirm.more', { n }));
    await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      data: {
        title: this.translate.instant('room.confirm.blocked.title', { code: this.form.get('code')?.value ?? this.data?.dto?.code ?? '' }),
        message: lines.join('\n'),
        variant: 'danger',
        hideCancel: true,
        okLabel: this.translate.instant('room.confirm.blocked.ok'),
      },
    }).afterClosed(), { defaultValue: false });
  }

  /**
   * Hộp «Vẫn lưu» (M5): tiêu đề «Lưu thay đổi phòng [Mã]?», các dòng cảnh báo của cổng (mã đặt phòng · khoảng ngày — nguyên văn của bên đăng ký) và số bản ghi còn tham chiếu theo từng bảng (DC-12) khi tắt Trạng thái; «Vẫn lưu» / «Huỷ».
   * Tham số: `gate` kết quả cổng đã gộp; `refs` các bảng còn tham chiếu. Trả về: true CHỈ khi bấm «Vẫn lưu» (đóng bằng cách khác ⇒ false).
   */
  private async askStillSave(gate: ReturnType<typeof mergeGateItems>, refs: ReturnType<typeof referenceRowsOf>): Promise<boolean> {
    const more = (n: number) => this.translate.instant('room.confirm.more', { n });
    const warnings = summarizeGate(gate).warningItems;
    const lines: string[] = [];
    if (warnings.length) lines.push(this.translate.instant('room.confirm.save.warnSummary', { n: warnings.length }), ...gateLines(warnings, 5, more), this.translate.instant('room.confirm.save.warnFooter'));
    if (refs.length) lines.push(this.translate.instant('room.confirm.save.refSummary', { n: referenceTotal(refs) }), ...refs.map((r) => this.translate.instant('room.confirm.save.refLine', { table: this.referenceTableLabel(r.tableName), n: r.count })));
    return (await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      data: {
        title: this.translate.instant('room.confirm.save.title', { code: this.form.get('code')?.value ?? this.data?.dto?.code ?? '' }),
        message: lines.join('\n'),
        variant: 'warn',
        okLabel: this.translate.instant('room.confirm.save.ok'),
        cancelLabel: this.translate.instant('room.confirm.save.cancel'),
      },
    }).afterClosed(), { defaultValue: false })) === true;
  }

  // ── XOÁ (M2a) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (R-02-05-14). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG mở
   * hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi`. Không đếm được ⇒ chặn kèm câu của BE (fail-closed). Chưa có Id (Thêm mới) ⇒ chặn. Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'room.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M2a): nêu Mã phòng + hậu quả «xoá kèm các liên kết phòng thông nhau và ghi chú gắn phòng; mã dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('room.confirm.delete.message', { code: this.data?.dto?.code ?? this.form.get('code')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `room.refTable.<tableName>`; chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `room.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }

  // ── DẢI BUỒNG PHÒNG (CHỈ XEM) ────────────────────────────────────────────────

  /** Khoá của bản dải buồng phòng đã dựng thành `factsCache` (để trả CÙNG mảng khi giá trị không đổi — `ct-info` đọc `[options]` mỗi vòng kiểm tra thay đổi). */
  private factsKey = '';
  private factsCache: { label: string; value: unknown; type?: string }[] = [];

  /**
   * Ba dòng CHỈ ĐỌC của dải «Buồng phòng» (R-02-05-7, MOD-05 ghi): Trạng thái (tra categoryData `housekeepingStatuses`) · Ghi chú · Cập nhật lúc. Hộp THÊM ⇒ rỗng. Trả CÙNG mảng khi giá trị không đổi.
   * Trả về: các dòng nhãn / giá trị cho `ct-info`.
   */
  get housekeepingFacts(): { label: string; value: unknown; type?: string }[] {
    const dto = this.data?.dto;
    if (!dto) return this.factsCache.length ? (this.factsCache = []) : this.factsCache;
    const list = this.categoryData?.['housekeepingStatuses'];
    const statusName = Array.isArray(list) ? list.find((x: any) => x?.id === dto.housekeepingStatus)?.name ?? '' : '';
    const key = `${dto.housekeepingStatus}|${statusName}|${dto.housekeepingNote ?? ''}|${dto.housekeepingUpdatedAt ?? ''}`;
    if (key !== this.factsKey) {
      this.factsKey = key;
      this.factsCache = [
        { label: 'room.housekeepingStatus', value: statusName },
        { label: 'room.housekeepingNote', value: dto.housekeepingNote ?? '' },
        { label: 'room.housekeepingUpdatedAt', value: dto.housekeepingUpdatedAt ?? null, type: 'datetime' },
      ];
    }
    return this.factsCache;
  }
}
