// bulk/room-bulk.component.ts — M4a «Đổi loại phòng hàng loạt» và M4b «Gán ghi chú hàng loạt» (screens.yaml extraScreens RoomChangeTypeBulkConfirm / RoomAssignNoteBulkConfirm, dialog-md→lg; UI/UX HOÃN — bản cơ bản theo ux/kinds). MỘT hộp, hai chế độ
// (`data.kind`): cả hai là hàng loạt «nhập MỘT giá trị» (decisions #14; khung lõi chưa có preset này — GAP nhỏ, phương án gần nhất TRONG khung: hộp nhập + `runBulk` của lớp nền, như Service «Đổi thuế suất»).
//   • ĐỔI LOẠI PHÒNG: ô Loại phòng mới (SearchRoomTypes — đang Sử dụng) + bảng GATE-08 TỪNG phòng (CheckGate kind ChangeRoomType, nạp NGAY khi mở hộp; không ghi): Hợp lệ / Cảnh báo (gộp theo đơn) / Chặn + thông điệp của bên đăng ký (MOD-06). Có cảnh báo ⇒ ô tích
//     «Tôi đã đọc N cảnh báo» (công tắc, dev 2026-12-24 — trước là ô tích) bắt buộc bật khi có Cảnh báo: chưa bật mà bấm nút chạy ⇒ lỗi dưới công tắc + nhảy tới đó (nút không xám) (cảnh báo tính là đã xác nhận cho cả lần chạy — R-02-05-36). Phòng Chặn KHÔNG chạy (máy chủ ghi dòng lỗi GATE_BLOCKED); mọi phòng đều Chặn ⇒ khoá nút chạy. Không đọc được cổng ⇒ khoá nút (fail-closed).
//   • GÁN GHI CHÚ: ô Ghi chú (SearchAdvancedNotes — ghi chú đang Sử dụng của khách sạn đang mở, A-97; nạp lại khi làm mới tài khoản — bỏ lựa chọn — hoặc «Tải lại tất cả»); KHÔNG qua cổng, KHÔNG sự kiện; phòng đã có ghi chú ⇒ Bỏ qua «Đã gắn ghi chú này» ở bảng kết quả (máy chủ).
// Hộp KHÔNG ghi gì: «Xác nhận và chạy» chỉ ĐÓNG và trả `{ roomTypeId }` / `{ advancedNoteId }` cho màn danh sách, nơi `runBulk` gọi BatchChangeRoomType / BatchAssignNote (toast / bảng kết quả từng phòng + «thử lại»); «Đóng» ⇒ trả rỗng, KHÔNG ghi.
// ĐỔI KHÁCH SẠN khi hộp đang mở (review Room 2026-12-02, lessons #25): `hotelChanged` (từ `roomContextEffect`) khoá «Xác nhận và chạy» ở CẢ HAI chế độ (Id phòng đã chọn thuộc khách sạn cũ) + hiện câu giải thích; danh sách Loại phòng (chế độ Đổi loại) / Ghi chú được nạp lại.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, ElementRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, catchError, firstValueFrom, map, of } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ROOM_GATE_KIND, RoomCommand, RoomDTO, RoomGateItemDTO, RoomNoteOptionDTO, RoomTypeOptionDTO } from '../room.model';
import { RoomService } from '../room.service';
import { gateItemsOf, optionsOf, positiveIntOrNull, roomContextEffect, summarizeGate } from '../room.util';
import { GATE_COLUMNS } from './room-bulk.columns';
import { applyPickContext, createTurnLoader } from '../blocks/room-blocks.util';

@Component({
  selector: 'app-room-bulk',
  templateUrl: './room-bulk.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [RoomService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomBulkComponent
  extends BaseDialogModuleComponent<RoomDTO, RoomCommand, RoomService>
  implements OnInit {

  override modulePrefix = 'room';

  readonly columns = GATE_COLUMNS;
  /** Khoá theo dõi dòng của bảng (mặc định của bảng là số thứ tự): Id phòng. */
  readonly trackGate = (_index: number, row: RoomGateItemDTO): number => row.roomId;

  /** Địa chỉ ô chọn Loại phòng mới / Ghi chú (ct-select-for-api tự gọi tìm, nối `?key=`). */
  readonly roomTypeApiUrl: string;
  readonly noteApiUrl: string;

  /** Danh sách ban đầu của hai ô chọn (loại phòng đang Sử dụng · ghi chú đang Sử dụng của khách sạn đang mở); lỗi nạp ⇒ rỗng (interceptor đã báo; vẫn gõ ≥ 2 ký tự để tìm). */
  roomTypeOptions$: Observable<RoomTypeOptionDTO[]> = of([]);
  noteOptions$: Observable<RoomNoteOptionDTO[]> = of([]);

  private readonly destroyRef = inject(DestroyRef);
  /** Khung hộp (gốc vùng tìm ô lỗi đầu cho `focusFirstInvalid`). */
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Bộ nạp ghi chú theo SỐ LƯỢT (chế độ Gán ghi chú): phản hồi muộn (của khách sạn trước) không đè danh sách mới; mỗi lượt gán Observable MỚI để ô chọn bỏ cả kết quả tìm cũ. */
  private readonly noteLoader = createTurnLoader<RoomNoteOptionDTO>(
    (done) => this.service.searchAdvancedNotes('').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? optionsOf<RoomNoteOptionDTO>(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options) => { this.noteOptions$ = of(options); this.cdr.markForCheck(); },
  );

  /** Bộ kiểm công tắc «Tôi đã đọc N cảnh báo» (dev 2026-12-24, review UX S5b): có Cảnh báo mà chưa bật ⇒ lỗi `required` mang câu riêng ⇒ bấm «Xác nhận và chạy» hiện câu dưới công tắc + nhảy tới đó, nút KHÔNG xám. Không Cảnh báo / chưa kiểm xong ⇒ hợp lệ. */
  private readonly ackRequired: ValidatorFn = (control): ValidationErrors | null =>
    this.isChangeType && this.gateState === 'ready' && this.summary.warning > 0 && control.value !== true
      ? { required: { messageKey: 'room.bulk.ackRequired' } }
      : null;

  /** Trạng thái lần kiểm cổng: 'idle' (chế độ Gán ghi chú — không kiểm) · 'loading' · 'ready' · 'failed' (phong bì lỗi / lỗi mạng ⇒ khoá nút chạy, fail-closed). */
  gateState: 'idle' | 'loading' | 'ready' | 'failed' = 'idle';

  /** Kết quả cổng từng phòng (mảng MỚI mỗi lần nạp — g-simple-table là OnPush) và bộ đếm Hợp lệ / Cảnh báo / Chặn. */
  gateItems: RoomGateItemDTO[] = [];
  summary = summarizeGate([]);

  /** Dựng hộp: gắn service + dialogRef vào base và khai form theo chế độ — ô bắt buộc (Loại phòng mới HOẶC Ghi chú) + ô tích đã đọc cảnh báo. `data.roomIds` = Id phòng đã chọn (≤ 100). */
  constructor(
    dialogRef: MatDialogRef<RoomBulkComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { kind: 'changeType' | 'assignNote'; roomIds: number[]; roleKey: any; modulePrefix: string; moduleName: string },
    injector: Injector,
  ) {
    super(injector, RoomService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.roomTypeApiUrl = this.service.roomTypeSearchUrl;
    this.noteApiUrl = this.service.advancedNoteSearchUrl;
    const changeType = data.kind === 'changeType';
    this.form = this.fb.group({
      roomTypeId: [null, changeType ? [Validators.required] : []],        // R-02-05-39 · loại mới đang Sử dụng cùng khách sạn — máy chủ kiểm lại, sai ⇒ từ chối cả lô
      advancedNoteId: [null, changeType ? [] : [Validators.required]],    // R-02-05-38 · ghi chú đang Sử dụng — máy chủ kiểm lại
      ack: [false, [this.ackRequired]],                                   // «Tôi đã đọc N cảnh báo» (chỉ bắt buộc khi cổng có Cảnh báo) — công tắc, lỗi hiện dưới công tắc
    });
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *), nạp danh sách ban đầu của ô chọn đang dùng và — chế độ Đổi loại phòng — kiểm cổng GATE-08 cho các phòng đã chọn. Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    if (this.isChangeType) {
      this.roomTypeOptions$ = this.loadRoomTypes();
      void this.loadGate();
    } else {
      this.noteLoader.load();
    }
  }

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG trả giá trị cho màn danh sách nữa (Id phòng đã chọn thuộc khách sạn cũ); người dùng đóng hộp rồi chọn lại phòng ở khách sạn mới. */
  hotelChanged = false;

  /** Nạp danh sách Loại phòng ban đầu (đang Sử dụng; chế độ Đổi loại): phong bì lỗi / lỗi mạng ⇒ rỗng; mỗi lần gọi trả Observable MỚI để ô chọn bỏ cả kết quả tìm cũ. Trả về: Observable danh sách. */
  private loadRoomTypes(): Observable<RoomTypeOptionDTO[]> {
    return this.service.searchRoomTypes('').pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? optionsOf<RoomTypeOptionDTO>(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as RoomTypeOptionDTO[])),
    );
  }

  /**
   * Ngữ cảnh đổi khi hộp đang mở (`roomContextEffect`): đổi khách sạn ⇒ bật `hotelChanged` (nút chạy khoá). Chế độ Đổi loại: nạp lại Loại phòng của khách sạn hiện tại và — nếu khách sạn đổi — bỏ loại đang chọn.
   * Chế độ Gán ghi chú: `account` ⇒ bỏ ghi chú đang chọn + nạp lại; «Tải lại tất cả» ⇒ nạp lại. Tác dụng phụ: GET SearchRoomTypes / SearchAdvancedNotes.
   */
  protected override onContextChanged(change: ContextChange): void {
    const effect = roomContextEffect(change, this.openedDepartment, this.roleContext.currentDepartment);
    if (effect.hotelChanged) this.hotelChanged = true;
    if (this.isChangeType) {
      if (effect.clearCatalogSelection) this.form.get('roomTypeId')?.setValue(null);
      if (effect.reloadLookups) this.roomTypeOptions$ = this.loadRoomTypes();
      this.cdr.markForCheck();
      return;
    }
    if (applyPickContext(change, () => this.form.get('advancedNoteId')?.setValue(null), this.noteLoader)) this.noteLoader.load();
    this.cdr.markForCheck();
  }

  /** Hộp đang ở chế độ «Đổi loại phòng» (có ô Loại phòng mới + bảng cổng); false ⇒ «Gán ghi chú». */
  get isChangeType(): boolean {
    return this.data.kind === 'changeType';
  }

  /** Số phòng đã chọn (hiện trong dòng hướng dẫn). */
  get roomCount(): number {
    return this.data.roomIds.length;
  }

  /**
   * Kiểm cổng GATE-08 cho các phòng đã chọn (POST CheckGate, kind ChangeRoomType; R-02-05-36): MỘT lần cho cả tập, KHÔNG ghi. Thành công ⇒ nạp bảng + bộ đếm; phong bì lỗi / lỗi mạng ⇒ `gateState = 'failed'` (khoá nút chạy — fail-closed;
   * câu của máy chủ hiện bằng toast) và cho «Thử lại». Tác dụng phụ: POST /CheckGate; đặt lại ô tích «đã đọc cảnh báo».
   */
  async loadGate(): Promise<void> {
    this.gateState = 'loading';
    this.form.get('ack')?.setValue(false);
    this.cdr.markForCheck();
    try {
      const res = await firstValueFrom(this.service.checkGate(this.data.roomIds, ROOM_GATE_KIND.ChangeRoomType));
      const m = this.responseAdapter.mutation(res);
      if (!m.ok) { this.gSnack.warn({ title: m.message || this.translate.instant('base.msg-not-data') }); this.gateState = 'failed'; }
      else {
        this.gateItems = gateItemsOf(this.responseAdapter.payload<unknown>(res));
        this.summary = summarizeGate(this.gateItems);
        this.gateState = 'ready';
        this.form.get('ack')?.updateValueAndValidity();   // số Cảnh báo mới ⇒ kiểm lại công tắc
      }
    } catch {
      this.gateState = 'failed';   // lỗi mạng / HTTP: interceptor chung đã báo
    }
    this.cdr.markForCheck();
  }

  /** Nhãn ô tích «Tôi đã đọc N cảnh báo» (N = số phòng Cảnh báo của lần kiểm cổng). */
  get ackLabel(): string {
    return this.translate.instant('room.bulk.ack', { n: this.summary.warning });
  }

  /** Tiêu đề hộp đã dịch: «Đổi loại phòng hàng loạt» / «Gán ghi chú hàng loạt». */
  get titleText(): string {
    return this.translate.instant(this.isChangeType ? 'room.bulkChangeType' : 'room.bulkAssignNote');
  }

  /** Dòng hướng dẫn dưới tiêu đề: «Loại phòng mới áp cho N phòng đã chọn…» / «Ghi chú được gắn cho N phòng đã chọn…». */
  get hintText(): string {
    return this.translate.instant(this.isChangeType ? 'room.bulk.hintType' : 'room.bulk.hintNote', { n: this.roomCount });
  }

  /**
   * Khoá CÓ CHỦ Ý của nút «Xác nhận và chạy» (dev 2026-12-24, review UX S5b — nút KHÔNG xám theo lỗi nhập; lý do khoá hiện ở tooltip): khoá khoá i18n của lý do, hoặc null khi bấm được.
   * Khách sạn đã đổi (Id phòng đã chọn thuộc khách sạn cũ) · cổng đang kiểm / chưa đọc được (fail-closed) · mọi phòng đã chọn đều bị Chặn (không phòng nào chạy được).
   * Chưa chọn Loại phòng / Ghi chú hay chưa bật công tắc «đã đọc cảnh báo» KHÔNG khoá: bấm nút ⇒ hiện lỗi dưới ô + nhảy tới ô lỗi đầu (`confirm`).
   */
  get lockReasonKey(): string | null {
    if (this.hotelChanged) return 'room.hotelChanged';   // khách sạn đã đổi: Id phòng đã chọn thuộc khách sạn cũ ⇒ không chạy
    if (!this.isChangeType) return null;
    if (this.gateState === 'failed') return 'room.bulk.lockFailed';
    if (this.gateState !== 'ready') return 'room.bulk.lockLoading';
    return this.summary.valid + this.summary.warning > 0 ? null : 'room.bulk.lockAllBlocked';
  }

  /** Câu lý do khoá đã dịch (tooltip của nút); '' khi nút bấm được. */
  get lockReason(): string {
    const key = this.lockReasonKey;
    return key ? this.translate.instant(key) : '';
  }

  /** Đủ điều kiện chạy: không khoá có chủ ý VÀ form hợp lệ (đã chọn giá trị; có Cảnh báo thì đã bật công tắc «đã đọc»). Hộp KHÔNG ghi: nút chỉ đóng kèm giá trị. */
  get canConfirm(): boolean {
    return this.lockReasonKey === null && this.form.valid;
  }

  /** Người dùng chọn / xoá Loại phòng mới (hoặc Ghi chú) ở ô chọn: ghi Id vào ô tương ứng (xoá ⇒ null) + đánh dấu đã chạm để hiện «bắt buộc». Tham số: `field` tên ô; `value` giá trị ô chọn phát ra. */
  onPicked(field: 'roomTypeId' | 'advancedNoteId', value: unknown): void {
    const ctrl = this.form.get(field);
    if (!ctrl) return;
    ctrl.setValue(positiveIntOrNull(value));
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
  }

  /** Câu lỗi dưới ô chọn (`ct-select-for-api` KHÔNG phải CVA): lỗi máy chủ (khoá `server`) hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Tham số: `field` tên ô. */
  fieldError(field: 'roomTypeId' | 'advancedNoteId'): string {
    const ctrl = this.form.get(field);
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Hiện mọi lỗi dưới ô (`markAllAsTouched`), vẽ lại (ô chọn chỉ mang `ng-invalid` sau lần vẽ kế) rồi đưa con trỏ tới ô lỗi ĐẦU bằng `focusFirstInvalid` của lõi. */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement, { form: this.form, beforeFocus: () => this.cdr.detectChanges() });
  }

  /** Bấm «Xác nhận và chạy»: đóng hộp và trả `{ roomTypeId }` / `{ advancedNoteId }` cho màn danh sách (chưa đủ điều kiện ⇒ không làm gì). Tác dụng phụ: đóng hộp; màn danh sách mới gọi API ghi. */
  confirm(): void {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.translate.instant('room.hotelChanged') }); return; }
    if (this.lockReasonKey) return;   // khoá có chủ ý (nút đang tắt, có tooltip lý do)
    if (!this.canConfirm) { void this.revealErrors(); return; }   // chuẩn lõi: hiện MỌI lỗi dưới ô + nhảy tới ô lỗi đầu
    this.close(this.isChangeType ? { roomTypeId: positiveIntOrNull(this.form.get('roomTypeId')?.value) } : { advancedNoteId: positiveIntOrNull(this.form.get('advancedNoteId')?.value) });
  }
}
