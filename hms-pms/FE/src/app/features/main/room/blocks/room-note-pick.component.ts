// room-note-pick.component.ts — M9 «Hộp chọn ghi chú nâng cao» (RoomAdvancedNote screens.yaml RoomAdvancedNoteForm, form-dialog create, dialog-sm compact; UI/UX HOÃN — bản cơ bản theo ux/kinds/form-dialog).
// MỘT ô «Ghi chú» = `ct-select-for-api` (tìm theo mã / tên — SearchNotes; chỉ nhãn đang Sử dụng và CHƯA gắn cho phòng, R-02-08-1/3). DÙNG THẲNG ct-select-for-api (không CVA ⇒ `[errorText]` để lỗi máy chủ «Chỉ gắn được ghi chú đang sử dụng» /
// Danh sách nhãn THEO KHÁCH SẠN (A-97): nạp bằng bộ nạp theo SỐ LƯỢT `createTurnLoader`; hộp ghi đè `onContextChanged` theo `pickContextEffect` (decisions #9): đổi khách sạn ⇒ KHOÁ hộp + báo `room.blocks.hotelChanged`;
// làm mới tài khoản CÙNG khách sạn ⇒ giữ nhãn đang chọn; «Tải lại tất cả» ⇒ nạp lại.
// «Phòng đã có ghi chú này» hiện dưới ô). Nút Lưu khoá khi chưa chọn nhãn / đang xử lý (footer). Lưu = Create của RoomAdvancedNote (quyền Edit CỦA controller con, KHÔNG quyền Room); thành công ⇒ footer toast + đóng và trả phong bì cho khối cha tải lại.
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
import { CreateRoomAdvancedNotePayload, RoomAdvancedNoteDTO, RoomAdvancedNoteOptionDTO } from './room-blocks.model';
import { RoomAdvancedNoteService } from './room-advanced-note.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { buildNotePayload, createTurnLoader, idOrNull, pickContextEffect } from './room-blocks.util';

@Component({
  selector: 'app-room-note-pick',
  templateUrl: './room-note-pick.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [RoomAdvancedNoteService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomNotePickComponent
  extends BaseDialogModuleComponent<RoomAdvancedNoteDTO, CreateRoomAdvancedNotePayload, RoomAdvancedNoteService>
  implements OnInit {

  override modulePrefix = 'room';

  /** Địa chỉ ô chọn nhãn (đã kèm `?roomId=` của phòng đang mở): ct-select-for-api nối `&key=` khi gõ ≥ 2 ký tự. */
  readonly searchUrl: string;

  /** Danh sách nhãn ban đầu của ô chọn (SearchNotes rỗng — đầu danh sách, tối đa 50 theo Mã); lỗi nạp ⇒ rỗng (interceptor đã báo; vẫn gõ ≥ 2 ký tự để tìm). Mỗi lượt nạp gán Observable MỚI để ô chọn bỏ cả kết quả tìm cũ. */
  noteOptions$: Observable<RoomAdvancedNoteOptionDTO[]> = of([]);

  private readonly destroyRef = inject(DestroyRef);

  /** Đơn vị (khách sạn) lúc mở hộp — so với đơn vị hiện tại bằng `sameHotel` (lessons #25). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Đã đổi khách sạn khi hộp đang mở ⇒ hộp KHOÁ (ô chọn khoá, footer chỉ còn Đóng, Lưu bị chặn) + hiện `room.blocks.hotelChanged`. */
  hotelChanged = false;

  /** Bộ nạp nhãn theo SỐ LƯỢT: phản hồi muộn (của khách sạn trước) không đè danh sách mới. */
  private readonly noteLoader = createTurnLoader<RoomAdvancedNoteOptionDTO>(
    (done) => this.service.searchNotes(this.data.roomId, '').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? ((this.responseAdapter.payload<unknown[]>(res) ?? []) as RoomAdvancedNoteOptionDTO[]) : null),
      error: () => done(null),
    }),
    (options) => { this.noteOptions$ = of(options); this.cdr.markForCheck(); },
  );

  /** Dựng hộp: gắn service + dialogRef vào base, khai MỘT ô `advancedNoteId` bắt buộc. `data.roomId` = phòng đang mở; `data.roleKey` = khoá quyền của controller RoomAdvancedNote (cho nút Lưu). */
  constructor(
    dialogRef: MatDialogRef<RoomNotePickComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { roomId: number; roomCode: string; roleKey: { Edit: string }; modulePrefix: string; moduleName: string },
    injector: Injector,
  ) {
    super(injector, RoomAdvancedNoteService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      advancedNoteId: [null, [Validators.required]],   // R-02-08-1/2 · bấm Lưu khi chưa chọn ⇒ lỗi dưới ô; máy chủ kiểm lại (nhãn đang Sử dụng, chưa gắn)
    });
    this.searchUrl = this.service.noteSearchUrl(this.data.roomId);
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *) và nạp danh sách nhãn ban đầu (GET SearchNotes). Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    this.noteLoader.load();
  }

  /** Ngữ cảnh đổi khi hộp đang mở (`pickContextEffect`): đổi khách sạn ⇒ khoá hộp; làm mới tài khoản CÙNG khách sạn ⇒ giữ nhãn đang chọn, không làm gì; «Tải lại tất cả» ⇒ nạp lại danh sách (giữ lựa chọn — máy chủ kiểm lại khi Lưu). */
  protected override onContextChanged(change: ContextChange): void {
    const effect = pickContextEffect(change, sameHotel(this.openedDepartment, this.roleContext.currentDepartment));
    if (effect === 'lock') this.lockForHotelChange();
    else if (effect === 'reload' && !this.hotelChanged) { this.noteLoader.reset(); this.noteLoader.load(); }
  }

  /** Khoá hộp khi khách sạn đổi (MỘT lần): bỏ nhãn đang chọn + danh sách (vô hiệu lượt đang bay của khách sạn cũ), bật `hotelChanged` (ô chọn khoá, footer `readonly`), báo `room.blocks.hotelChanged`. */
  private lockForHotelChange(): void {
    if (this.hotelChanged) return;
    this.hotelChanged = true;
    this.form.get('advancedNoteId')?.setValue(null);
    this.noteLoader.reset();
    this.gSnack.warn({ title: this.translate.instant('room.blocks.hotelChanged') });
    this.cdr.markForCheck();
  }

  /** Người dùng chọn / xoá nhãn ở ô chọn: ghi Id vào ô `advancedNoteId` (xoá ⇒ null) + đánh dấu đã sửa / đã chạm để hiện «bắt buộc» và lỗi máy chủ. Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá). */
  onPicked(value: unknown): void {
    const ctrl = this.form.get('advancedNoteId');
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

  /** Câu lỗi hiện dưới ô chọn: lỗi MÁY CHỦ đã đặt lên ô (khoá `server`) hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại nhãn. */
  get fieldError(): string {
    const ctrl = this.form.get('advancedNoteId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ Create của RoomAdvancedNote với cặp (phòng đang mở, nhãn được chọn). Trả NGUYÊN phong bì cho footer (toast + đóng; lỗi mang `field` ⇒ đặt lên ô). Tác dụng phụ: POST /Create. */
  override saveApi = (_isEdit: boolean): any => {
    if (this.hotelChanged || !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return this.errorResult(this.translate.instant('room.blocks.hotelChanged'));   // lessons #25
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return firstValueFrom(this.service.create(buildNotePayload(this.data.roomId, this.form.get('advancedNoteId')?.value)));
  };
}
