// room-note-pick.component.ts — M9 «Hộp chọn ghi chú nâng cao» (RoomAdvancedNote screens.yaml RoomAdvancedNoteForm, form-dialog create, dialog-sm compact; UI/UX HOÃN — bản cơ bản theo ux/kinds/form-dialog).
// MỘT ô «Ghi chú» = `ct-select-for-api` (tìm theo mã / tên — SearchNotes; chỉ nhãn đang Sử dụng và CHƯA gắn cho phòng, R-02-08-1/3). DÙNG THẲNG ct-select-for-api (không CVA ⇒ `[errorText]` để lỗi máy chủ «Chỉ gắn được ghi chú đang sử dụng» /
// Danh sách nhãn THEO KHÁCH SẠN (A-97): nạp bằng bộ nạp theo SỐ LƯỢT; hộp ghi đè `onContextChanged` — làm mới tài khoản / quyền thì bỏ nhãn đang chọn và nạp lại, «Tải lại tất cả» thì nạp lại.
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
import { applyRoomNoteContext, buildNotePayload, createRoomNoteLoader, idOrNull } from './room-blocks.util';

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

  /** Bộ nạp nhãn theo SỐ LƯỢT: phản hồi muộn (của khách sạn trước) không đè danh sách mới. */
  private readonly noteLoader = createRoomNoteLoader<RoomAdvancedNoteOptionDTO>(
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
      advancedNoteId: [null, [Validators.required]],   // R-02-08-1/2 · nút Lưu khoá khi chưa chọn nhãn; máy chủ kiểm lại (nhãn đang Sử dụng, chưa gắn)
    });
    this.searchUrl = this.service.noteSearchUrl(this.data.roomId);
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *) và nạp danh sách nhãn ban đầu (GET SearchNotes). Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    this.noteLoader.load();
  }

  /** Ngữ cảnh đổi khi hộp đang mở: `account` ⇒ bỏ nhãn đang chọn + nạp lại; «Tải lại tất cả» ⇒ nạp lại (`applyRoomNoteContext`). */
  protected override onContextChanged(change: ContextChange): void {
    if (applyRoomNoteContext(change, () => this.form.get('advancedNoteId')?.setValue(null), this.noteLoader)) this.noteLoader.load();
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

  /** Câu lỗi hiện dưới ô chọn: lỗi MÁY CHỦ đã đặt lên ô (khoá `server`) hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại nhãn. */
  get fieldError(): string {
    const ctrl = this.form.get('advancedNoteId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ Create của RoomAdvancedNote với cặp (phòng đang mở, nhãn được chọn). Trả NGUYÊN phong bì cho footer (toast + đóng; lỗi mang `field` ⇒ đặt lên ô). Tác dụng phụ: POST /Create. */
  override saveApi = (_isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return firstValueFrom(this.service.create(buildNotePayload(this.data.roomId, this.form.get('advancedNoteId')?.value)));
  };
}
