// edit/ticket-price-early-late-edit.component.ts — M2 «Hộp tiêu đề phụ phí» (screens.yaml TicketPriceEarlyLateForm, master-detail-dialog dialog-xl, createFlow two-phase) + M4 (bật khi có tiêu đề bật khác) + M7 (xoá tiêu đề). Gen bởi fe-developer.
// Phần cha: Tên* · Hoạt động (khoá khi Thêm / tiêu đề tắt chưa có mốc) · Loại phòng* + Nhóm nguồn khách* (hộp Thêm: ô chọn tìm qua API; đã lưu: ô chỉ đọc — R-04-03-8). Dòng chỉ đọc «Cách chọn mốc đang dùng» (UI-04-03-9).
// Hai tab, mỗi tab một lưới mốc (R-04-03-27); chưa lưu tiêu đề thì cả hai khoá kèm câu «Lưu tiêu đề trước để thêm mốc giờ».
// HAI BƯỚC (UI-04-03-3): lưu lần đầu GIỮ hộp mở và chuyển sang chế độ sửa tại chỗ; lưu khi sửa ⇒ đóng hộp. Chân hộp chỉ lưu phần cha, mỗi thao tác mốc lưu ngay.
// ⚠️ ngOnInit KHÔNG `override`.

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { Observable, catchError, firstValueFrom, map, of, shareReplay } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { GTabDirective } from '@ui/tabs/g-tab.directive';
import {
  EAL_NAME_MAX_LENGTH, EAL_TYPE_CHECK_IN, EAL_TYPE_CHECK_OUT, TicketPriceEALCheckInCommand, TicketPriceEALCheckInDTO, TicketPriceEALOptionDTO,
} from '../ticket-price-early-late.model';
import { TicketPriceEarlyLateService } from '../ticket-price-early-late.service';
import {
  buildCreatePayload, buildEditPayload, decideActive, decideName, findOtherActive, isActiveLocked, itemTotalOf, missingToHourOf, numOrNull, syncActiveSwitch,
} from '../ticket-price-early-late.util';
import { TicketPriceEarlyLateItemComponent } from '../item/ticket-price-early-late-item.component';

@Component({
  selector: 'app-ticket-price-early-late-edit',
  templateUrl: './ticket-price-early-late-edit.component.html',
  imports: [SharedModule, CtSelectForApiComponent, GTabsComponent, GTabDirective, TicketPriceEarlyLateItemComponent],
  providers: [TicketPriceEarlyLateService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceEarlyLateEditComponent
  extends BaseDialogModuleComponent<TicketPriceEALCheckInDTO, TicketPriceEALCheckInCommand, TicketPriceEarlyLateService>
  implements OnInit {

  override modulePrefix = 'ticket-price-early-late';

  private readonly destroyRef = inject(DestroyRef);

  /** Địa chỉ hai ô chọn của hộp Thêm (chỉ bản ghi đang Sử dụng của khách sạn đang mở, R-04-03-2). */
  readonly roomTypeApiUrl: string;
  readonly partnerGroupApiUrl: string;

  /** Danh sách ban đầu của hai ô chọn (hiện ngay khi mở; gõ để tìm tiếp). */
  roomTypeOptions$: Observable<TicketPriceEALOptionDTO[]> = of([]);
  partnerGroupOptions$: Observable<TicketPriceEALOptionDTO[]> = of([]);

  readonly typeCheckIn = EAL_TYPE_CHECK_IN;
  readonly typeCheckOut = EAL_TYPE_CHECK_OUT;

  /** Tab đang mở (0 đến sớm · 1 về muộn). */
  tabIndex = 0;

  /** Định nghĩa hai tab kèm số mốc; dựng lại khi số đếm đổi (giữ tham chiếu ổn định giữa các lần vẽ). */
  tabs: GTabDef[] = [];

  /** Dựng hộp: gắn service + dialogRef và khai form phần cha (R-04-03-5/7/9). */
  constructor(
    dialogRef: MatDialogRef<TicketPriceEarlyLateEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: TicketPriceEALCheckInCommand | null; dto: TicketPriceEALCheckInDTO | null; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, TicketPriceEarlyLateService, dialogRef);
    this.roomTypeApiUrl = this.service.activeRoomTypeSearchUrl;
    this.partnerGroupApiUrl = this.service.activePartnerGroupSearchUrl;
    this.form = this.fb.group({
      id: [0],
      name: [null, [Validators.required, notBlank, Validators.maxLength(EAL_NAME_MAX_LENGTH)]],
      isActive: [false],
      roomTypeId: [null, [Validators.required]],
      partnerGroupId: [null, [Validators.required]],
      roomTypeName: [{ value: null, disabled: true }, [Validators.required]],             // ô chỉ đọc khi đã lưu — `required` chỉ để nhãn có dấu *
      partnerGroupName: [{ value: null, disabled: true }, [Validators.required]],
    });
  }

  /**
   * Khoá công tắc TRƯỚC khi base chụp `controlOptions` (fe-codegen-guide §1f) rồi nạp form: có dto ⇒ GetById (bản mới nhất, kèm số mốc và cảnh báo) rồi tính lại khoá và tab;
   * không có (Thêm) ⇒ nạp danh sách ban đầu của hai ô chọn.
   */
  ngOnInit() {
    if (isActiveLocked(this.isCreate, this.data.dto)) this.form.get('isActive')?.disable();
    this.rebuildTabs();
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => this.applyDetail(),
      TicketPriceEALCheckInCommand,
    );
    if (this.isCreate) this.loadInitialOptions();
  }

  /** Hộp đang Thêm (chưa có bản ghi đã lưu). */
  get isCreate(): boolean { return !this.data?.dto?.id; }

  /** Id tiêu đề đã lưu; 0 khi đang Thêm. */
  get headerId(): number { return this.data?.dto?.id ?? 0; }

  /** Tiêu đề hộp theo chế độ (đổi tại chỗ sau lần lưu đầu). */
  get dialogTitle(): string {
    return this.translate.instant(this.isCreate ? 'ticket-price-early-late.modal-create' : 'ticket-price-early-late.modal-edit');
  }

  /** Công tắc đang bị khoá vì chưa có mốc ⇒ hiện ghi chú «Chỉ bật được khi có ít nhất một mốc giờ». */
  get showLockNote(): boolean { return isActiveLocked(this.isCreate, this.data?.dto); }

  /** Chữ «Cách chọn mốc đang dùng» theo `hourTierMode` của khách sạn (chỉ đọc; sửa ở màn Giá theo giờ); trống khi chưa biết. */
  get hourTierModeText(): string {
    const mode = numOrNull(this.data?.dto?.hourTierMode);
    return mode === null ? '' : this.translate.instant(`ticket-price-early-late.hourTierMode-${mode}`);
  }

  /** Giờ cuối chưa có giá của một loại (R-04-03-31). */
  missingToHour(type: number): number | null { return missingToHourOf(this.data?.dto, type); }

  /** Câu lỗi dưới ô chọn (ct-select-for-api không tự đọc control): lỗi máy chủ gắn lên ô, hoặc «bắt buộc» sau khi chạm. */
  selectError(name: 'roomTypeId' | 'partnerGroupId'): string {
    const ctrl = this.form.get(name);
    const server = ctrl?.errors?.['server'];
    if (typeof server === 'string') return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Ghi Id người dùng vừa chọn vào ô (xoá ⇒ null) và đánh dấu đã sửa / đã chạm. */
  onPicked(name: 'roomTypeId' | 'partnerGroupId', value: unknown): void {
    const ctrl = this.form.get(name);
    if (!ctrl) return;
    const id = numOrNull(value);
    ctrl.setValue(id !== null && id > 0 ? id : null);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
  }

  /** Nạp lại bản chi tiết sau mỗi thao tác mốc (số đếm, cảnh báo, khoá công tắc; ô Tên và công tắc chưa sửa theo bản mới) — KHÔNG ghi đè ô người dùng đang sửa. */
  reloadDetail(): void {
    const id = this.headerId;
    if (!id) return;
    this.service.getById(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((res) => {
      if (!this.responseAdapter.mutation(res).ok) return;
      const dto = this.responseAdapter.payload<TicketPriceEALCheckInDTO>(res);
      if (!dto) return;
      this.data.dto = dto;
      this.applyDetail();
    });
  }

  /** Lưu phần cha: Thêm ⇒ giữ hộp (trả null), Sửa ⇒ trả phong bì cho footer đóng hộp; footer đặt lỗi dưới đúng ô theo `field`. */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return isEdit ? this.saveEdit() : this.saveCreate();
  };

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-142 — khuôn floor-edit, lessons #25) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. Công khai: mẫu HTML truyền xuống lưới mốc ⇒ hộp mốc / nút xoá mốc đối chiếu cùng mốc (A-143). */
  readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa; người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('ticket-price-early-late.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.headerId).subscribe({ next: done, error: () => done(null) });
  };

  /** Móc trước khi xoá (R-04-03-22): đọc lại số mốc; còn mốc ⇒ chặn kèm câu «Không thể xoá vì còn N mốc giờ», không hỏi; không đọc được ⇒ chặn (fail-closed). */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.headerId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    const res = await firstValueFrom(this.service.getById(id));
    const m = this.responseAdapter.mutation(res);
    const total = m.ok ? itemTotalOf(this.responseAdapter.payload<TicketPriceEALCheckInDTO>(res)) : null;
    if (total === null) return { ok: false, message: m.message };
    return total > 0 ? { ok: false, message: this.translate.instant('ticket-price-early-late.deleteBlocked', { n: total }) } : { ok: true };
  };

  /** Câu hỏi của hộp xác nhận xoá tiêu đề (M7). */
  get deleteConfirmMessage(): string {
    return this.translate.instant('ticket-price-early-late.confirm.delete.message', { name: this.data?.dto?.name ?? '' });
  }

  /**
   * Thêm tiêu đề (không gửi `isActive`): trả NGUYÊN phong bì cho footer. Footer có `[stayOpenOnCreate]` nên «Lưu» ở chế độ Thêm GIỮ hộp và chuyển sang chế độ sửa tại chỗ (lõi đổ `data.dto` / `data.command`, nạp lại chi tiết bằng `GetById`
   * rồi `applyDetail()` mở khoá tab + công tắc); «Lưu và thêm mới» làm trống form để nhập tiêu đề kế tiếp. Lỗi ⇒ footer đặt lỗi dưới đúng ô theo `field`.
   */
  private saveCreate(): Promise<any> {
    return firstValueFrom(this.service.create(buildCreatePayload(this.form.getRawValue()) as TicketPriceEALCheckInCommand));
  }

  /**
   * Sửa tiêu đề (R-04-03-11, R-04-03-47): ĐỌC LẠI bản chi tiết trước (người khác có thể vừa đổi tên hoặc bật / tắt tiêu đề này), không đọc được ⇒ không ghi. Ô Tên và công tắc người dùng CHƯA chạm giữ giá trị đang lưu; giá trị sắp gửi là «bật» mà cùng
   * (loại phòng, nhóm) có tiêu đề bật khác ⇒ hỏi M4 nêu tên tiêu đề sẽ tắt, «Huỷ» ⇒ không ghi; không tìm được ⇒ không ghi. Máy chủ vẫn tự đối chiếu khi ghi.
   */
  private async saveEdit(): Promise<any> {
    const opened = this.data.dto;   // bản người dùng đang nhìn (GetById lúc mở / lần nạp lại gần nhất) — mốc khoá lạc quan A-141 lấy từ ĐÂY, không từ bản đọc lại
    const read = await firstValueFrom(this.service.getById(this.headerId));
    const readResult = this.responseAdapter.mutation(read);
    const fresh = readResult.ok ? this.responseAdapter.payload<TicketPriceEALCheckInDTO>(read) : null;
    if (!fresh?.id) return readResult.ok ? this.errorResult(this.translate.instant('base.msg-not-data')) : read;
    // Quyết định lấy lựa chọn của người dùng TRƯỚC khi áp bản mới (áp bản mới có thể khoá và đặt lại công tắc).
    const toggle = this.form.get('isActive');
    const decision = decideActive(toggle?.value, toggle?.dirty === true, fresh);
    this.data.dto = fresh;
    this.applyDetail();
    const name = this.form.getRawValue().name;
    if (decision.askOther) {
      const res = await firstValueFrom(this.service.searchPaged({ roomTypeId: fresh.roomTypeId, partnerGroupId: fresh.partnerGroupId, isActive: true, pageIndex: 1, pageSize: 20 }));
      const m = this.responseAdapter.mutation(res);
      const other = m.ok ? findOtherActive<TicketPriceEALCheckInDTO>(this.responseAdapter.payload<unknown>(res), fresh.id) : undefined;
      if (other === undefined) return this.errorResult(m.message || this.translate.instant('base.msg-not-data'));
      if (other && !(await this.confirmActivate((name ?? '').trim(), other.name))) return null;
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đọc lại / hỏi M4 ⇒ không gửi (lessons #25)
    // Khoá lạc quan (A-141; A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): gửi mốc của bản LÚC MỞ; người khác đã đổi / bật-tắt tiêu đề sau đó ⇒ máy chủ trả ERR-STATE ⇒ báo, GIỮ hộp
    // (bản mới đã đổ vào form ở trên — ô chưa chạm nhận giá trị mới) để người dùng xem lại rồi Lưu lần nữa với mốc mới.
    const res = await firstValueFrom(this.service.edit(withEditStamp(buildEditPayload({ name, isActive: decision.isActive }, fresh), opened) as unknown as TicketPriceEALCheckInCommand));
    const m = this.responseAdapter.mutation(res);
    if (!isStaleReply(m)) return res;
    this.gSnack.warn({ title: m.message ?? '' });
    this.cdr.markForCheck();
    return null;
  }

  /** Hộp M4 «Bật tiêu đề …?»: «Bật» ⇒ true, «Huỷ» ⇒ false. */
  private async confirmActivate(name: string, otherName: string): Promise<boolean> {
    const data: ConfirmationDialogData = {
      title: this.translate.instant('ticket-price-early-late.confirm.activate.title', { name }),
      message: this.translate.instant('ticket-price-early-late.confirm.activate.message', { other: otherName }),
      okLabel: this.translate.instant('ticket-price-early-late.confirm.activate.ok'),
      cancelLabel: this.translate.instant('ticket-price-early-late.confirm.cancel'),
      variant: 'warn',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  /** Áp bản chi tiết vào hộp: tên tra cứu cho ô chỉ đọc, ô Tên chưa sửa theo bản mới, khoá / mở công tắc (mở khoá tại chỗ phải cập nhật `controlOptions`) và số đếm trên tab. */
  private applyDetail(): void {
    const dto = this.data?.dto;
    this.form.patchValue({ roomTypeName: dto?.roomTypeName ?? null, partnerGroupName: dto?.partnerGroupName ?? null });
    const nameBox = this.form.get('name');
    if (nameBox) {
      const name = decideName(nameBox.value, nameBox.dirty, dto);
      if (name !== nameBox.value) nameBox.setValue(name);
    }
    const toggle = this.form.get('isActive');
    if (toggle) {
      const locked = isActiveLocked(this.isCreate, dto);
      const next = syncActiveSwitch(locked, toggle.dirty, toggle.value, dto);
      toggle.setValue(next.value);
      if (!next.touched) toggle.markAsPristine();
      if (locked) toggle.disable(); else toggle.enable();
      this.updateControlOptionsValueByName('isActive');
    }
    this.rebuildTabs();
    this.cdr.markForCheck();
  }

  /** Dựng lại hai tab: nhãn kèm số mốc; chưa lưu tiêu đề thì cả hai khoá. */
  private rebuildTabs(): void {
    const locked = this.isCreate;
    const label = (key: string, count: number | null | undefined) => {
      const text = this.translate.instant(key);
      return numOrNull(count) === null ? text : `${text} (${count})`;
    };
    this.tabs = [
      { id: 'checkIn', label: label('ticket-price-early-late.tabCheckInSom', this.data?.dto?.checkInSomItemCount), disabled: locked },
      { id: 'checkOut', label: label('ticket-price-early-late.tabCheckOutMuon', this.data?.dto?.checkOutMuonItemCount), disabled: locked },
    ];
  }

  /** Nạp danh sách ban đầu của hai ô chọn (hộp Thêm); lỗi ⇒ danh sách rỗng, người dùng vẫn gõ để tìm. */
  private loadInitialOptions(): void {
    const options = (source: Observable<any>) => source.pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<TicketPriceEALOptionDTO[]>(res) ?? [] : [])),
      catchError(() => of([] as TicketPriceEALOptionDTO[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.roomTypeOptions$ = options(this.service.searchActiveRoomTypes());
    this.partnerGroupOptions$ = options(this.service.searchActivePartnerGroups());
  }
}
