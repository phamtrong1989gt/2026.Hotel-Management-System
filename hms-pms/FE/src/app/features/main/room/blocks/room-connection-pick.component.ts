// room-connection-pick.component.ts — M6 «Hộp chọn phòng thông nhau» (RoomConnection screens.yaml RoomConnectionForm, form-dialog create, dialog-sm compact; UI/UX HOÃN — bản cơ bản theo ux/kinds/form-dialog).
// MỘT ô «Phòng» = `ct-select-for-api` (tìm theo mã, phân trang ở máy chủ — SearchRooms; chỉ phòng đang Sử dụng, khác phòng đang mở, chưa thông nhau với nó, R-02-07-5/11). DÙNG THẲNG ct-select-for-api (không CVA ⇒ truyền
// `[errorText]` để lỗi máy chủ «Một phòng không thể thông nhau với chính nó» / «Chỉ chọn được phòng đang sử dụng» / «Cặp phòng đã tồn tại» hiện dưới ô — fe-patterns §B27 mục 2). Nút Lưu khoá khi chưa chọn phòng / đang xử lý (footer).
// Lưu = Create của RoomConnection (quyền Edit CỦA controller con, KHÔNG quyền Room); thành công ⇒ footer toast + đóng và trả phong bì cho khối cha tải lại lưới nhỏ.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { Observable, catchError, firstValueFrom, map, of } from 'rxjs';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { CreateRoomConnectionPayload, RoomConnectionDTO, RoomConnectionRoomOptionDTO } from './room-blocks.model';
import { RoomConnectionService } from './room-connection.service';
import { buildConnectionPayload, idOrNull } from './room-blocks.util';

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

  /** Danh sách phòng ban đầu của ô chọn (SearchRooms rỗng — đầu danh sách, tối đa 50); lỗi nạp ⇒ rỗng (interceptor đã báo; vẫn gõ ≥ 2 ký tự để tìm). */
  roomOptions$: Observable<RoomConnectionRoomOptionDTO[]> = of([]);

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
    this.roomOptions$ = this.service.searchRooms(this.data.roomId, '').pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? ((this.responseAdapter.payload<unknown[]>(res) ?? []) as RoomConnectionRoomOptionDTO[]) : [])),
      catchError(() => of([] as RoomConnectionRoomOptionDTO[])),
    );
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

  /** Câu lỗi hiện dưới ô chọn: lỗi MÁY CHỦ đã đặt lên ô (khoá `server`) hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại phòng. */
  get fieldError(): string {
    const ctrl = this.form.get('connectedRoomId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ Create của RoomConnection với cặp (phòng đang mở, phòng được chọn). Trả NGUYÊN phong bì cho footer (toast + đóng; lỗi mang `field` ⇒ đặt lên ô). Tác dụng phụ: POST /Create. */
  override saveApi = (_isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return firstValueFrom(this.service.create(buildConnectionPayload(this.data.roomId, this.form.get('connectedRoomId')?.value)));
  };
}
