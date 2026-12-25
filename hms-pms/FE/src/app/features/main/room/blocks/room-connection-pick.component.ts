// room-connection-pick.component.ts — M6 «Hộp chọn phòng thông nhau» (RoomConnection screens.yaml RoomConnectionForm, form-dialog create, dialog-sm compact; UI/UX HOÃN — bản cơ bản theo ux/kinds/form-dialog).
// MỘT ô «Phòng» = `ct-select-for-api` (tìm theo mã, phân trang ở máy chủ — SearchRooms; chỉ phòng đang Sử dụng, khác phòng đang mở, chưa thông nhau với nó, R-02-07-5/11). DÙNG THẲNG ct-select-for-api (không CVA ⇒ truyền
// `[errorText]` để lỗi máy chủ «Một phòng không thể thông nhau với chính nó» / «Chỉ chọn được phòng đang sử dụng» / «Hai phòng này đã thông nhau» hiện dưới ô — fe-patterns §B27 mục 2). Bấm Lưu khi chưa chọn phòng ⇒ lỗi dưới ô (`[jumpToInvalid]`); nút khoá khi đang xử lý (footer).
// Danh sách phòng THEO KHÁCH SẠN: nạp bằng bộ nạp theo SỐ LƯỢT `createTurnLoader` (như hộp ghi chú); hộp ghi đè `onContextChanged` theo `pickContextEffect` (decisions #12, #14): đổi khách sạn ⇒ KHOÁ hộp + báo `room.blocks.hotelChanged`;
// làm mới tài khoản CÙNG khách sạn ⇒ giữ phòng đang chọn; «Tải lại tất cả» ⇒ nạp lại.
// Lưu = Create của RoomConnection (quyền Edit CỦA controller con, KHÔNG quyền Room); thành công ⇒ footer toast + đóng và trả phong bì cho khối cha tải lại lưới nhỏ.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { Observable, firstValueFrom, of } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { CreateRoomConnectionPayload, RoomConnectionDTO, RoomConnectionRoomOptionDTO } from './room-blocks.model';
import { RoomConnectionService } from './room-connection.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { buildConnectionPayload, createTurnLoader, idOrNull, pickContextEffect } from './room-blocks.util';

@Component({
  selector: 'app-room-connection-pick',
  templateUrl: './room-connection-pick.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [RoomConnectionService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomConnectionPickComponent
  extends BaseDialogModuleComponent<RoomConnectionDTO, CreateRoomConnectionPayload, RoomConnectionService>
  implements OnInit {

  override modulePrefix = 'room';

  /** Địa chỉ ô chọn phòng (đã kèm `?roomId=` của phòng đang mở): ct-select-for-api nối `&key=` khi gõ ≥ 2 ký tự. */
  readonly searchUrl: string;

  /** Danh sách phòng ban đầu của ô chọn (SearchRooms rỗng — đầu danh sách, trang 1 tối đa 50, decisions #9); lỗi nạp ⇒ rỗng (interceptor đã báo; vẫn gõ ≥ 2 ký tự để tìm). Mỗi lượt nạp gán Observable MỚI để ô chọn bỏ cả kết quả tìm cũ. */
  roomOptions$: Observable<RoomConnectionRoomOptionDTO[]> = of([]);

  private readonly destroyRef = inject(DestroyRef);

  /** Đơn vị (khách sạn) lúc mở hộp — so với đơn vị hiện tại bằng `sameHotel` (lessons #25). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Đã đổi khách sạn khi hộp đang mở ⇒ hộp KHOÁ (ô chọn khoá, footer chỉ còn Đóng, Lưu bị chặn) + hiện `room.blocks.hotelChanged`. */
  hotelChanged = false;

  /** Bộ nạp phòng theo SỐ LƯỢT (dùng chung hàm thuần với hộp ghi chú): phản hồi muộn (của khách sạn trước) không đè danh sách mới. */
  private readonly roomLoader = createTurnLoader<RoomConnectionRoomOptionDTO>(
    (done) => this.service.searchRooms(this.data.roomId, '').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? ((this.responseAdapter.payload<unknown[]>(res) ?? []) as RoomConnectionRoomOptionDTO[]) : null),
      error: () => done(null),
    }),
    (options) => { this.roomOptions$ = of(options); this.cdr.markForCheck(); },
  );

  /** Dựng hộp: gắn service + dialogRef vào base, khai MỘT ô `connectedRoomId` bắt buộc. `data.roomId` = phòng đang mở; `data.roleKey` = khoá quyền của controller RoomConnection (cho nút Lưu). */
  constructor(
    dialogRef: MatDialogRef<RoomConnectionPickComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { roomId: number; roomCode: string; roleKey: { Edit: string }; modulePrefix: string; moduleName: string },
    injector: Injector,
  ) {
    super(injector, RoomConnectionService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      connectedRoomId: [null, [Validators.required]],   // R-02-07-3/5 · máy chủ kiểm lại (tự nối, phòng đang Sử dụng, cặp đã có)
    });
    this.searchUrl = this.service.roomSearchUrl(this.data.roomId);
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *) và nạp danh sách phòng ban đầu (GET SearchRooms). Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    this.roomLoader.load();
  }

  /** Ngữ cảnh đổi khi hộp đang mở (`pickContextEffect`): đổi khách sạn ⇒ khoá hộp; làm mới tài khoản CÙNG khách sạn ⇒ giữ phòng đang chọn, không làm gì; «Tải lại tất cả» ⇒ nạp lại danh sách (giữ lựa chọn — máy chủ kiểm lại khi Lưu). */
  protected override onContextChanged(change: ContextChange): void {
    const effect = pickContextEffect(change, sameHotel(this.openedDepartment, this.roleContext.currentDepartment));
    if (effect === 'lock') this.lockForHotelChange();
    else if (effect === 'reload' && !this.hotelChanged) { this.roomLoader.reset(); this.roomLoader.load(); }
  }

  /** Khoá hộp khi khách sạn đổi (MỘT lần): bỏ phòng đang chọn + danh sách (vô hiệu lượt đang bay của khách sạn cũ), bật `hotelChanged` (ô chọn khoá, footer `readonly`), báo `room.blocks.hotelChanged`. */
  private lockForHotelChange(): void {
    if (this.hotelChanged) return;
    this.hotelChanged = true;
    this.form.get('connectedRoomId')?.setValue(null);
    this.roomLoader.reset();
    this.gSnack.warn({ title: this.translate.instant('room.blocks.hotelChanged') });
    this.cdr.markForCheck();
  }

  /** Người dùng chọn / xoá phòng ở ô chọn: ghi Id vào ô `connectedRoomId` (xoá ⇒ null) + đánh dấu đã sửa / đã chạm để hiện «bắt buộc» và lỗi máy chủ. Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá). */
  onPicked(value: unknown): void {
    const ctrl = this.form.get('connectedRoomId');
    if (!ctrl) return;
    ctrl.setValue(idOrNull(value));
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
  }

  /** Ô `ct-select-for-api` chỉ mang `ng-invalid` sau khi câu lỗi được vẽ ⇒ vẽ lại trước khi footer `[jumpToInvalid]` tìm ô lỗi đầu. */
  beforeFocusInvalid(): void {
    this.cdr.detectChanges();
  }

  /** Câu lỗi hiện dưới ô chọn: lỗi MÁY CHỦ đã đặt lên ô (khoá `server`) hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại phòng. */
  get fieldError(): string {
    const ctrl = this.form.get('connectedRoomId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ Create của RoomConnection với cặp (phòng đang mở, phòng được chọn). Trả NGUYÊN phong bì cho footer (toast + đóng; lỗi mang `field` ⇒ đặt lên ô). Tác dụng phụ: POST /Create. */
  override saveApi = (_isEdit: boolean): any => {
    if (this.hotelChanged || !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return this.errorResult(this.translate.instant('room.blocks.hotelChanged'));   // lessons #25
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return firstValueFrom(this.service.create(buildConnectionPayload(this.data.roomId, this.form.get('connectedRoomId')?.value)));
  };
}
