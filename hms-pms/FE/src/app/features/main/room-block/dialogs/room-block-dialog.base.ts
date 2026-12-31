// dialogs/room-block-dialog.base.ts — lớp nền TRỪU TƯỢNG (không decorator, như base lõi — fe-patterns §B18) của ba hộp có ô ngày: M2 Khoá phòng · M3 Gia hạn · B6 Khoá hàng loạt.
// Gom phần CHUNG: nạp NGÀY HỆ THỐNG của khách sạn (GetSystemDate — R-02-06-4: KHÔNG dùng đồng hồ máy) với ba trạng thái loading / ready / failed + «Thử lại»; ngày NHỎ NHẤT chọn được cho ô ngày; đồng bộ ô «Ngày cuối dự kiến»
// theo Loại (OutOfOrder: bắt buộc · OutOfService: khoá thật + trống — R-02-06-5). Chưa có ngày hệ thống ⇒ hộp KHOÁ Lưu (fail-closed: luật ghi luôn đòi ngày hệ thống, máy chủ cũng từ chối).
// Gửi lệnh ghi của M2 / M3 ở `submit`: mã ý định theo NỘI DUNG gửi (R-02-06-10), đọc kết quả, câu lỗi chặn. B6 không gửi lệnh nên không gọi.
// KHÔNG có vòng đời Angular ở đây (lớp không decorator không được có `ngOnInit`): ba hộp con tự khai `ngOnInit` rồi gọi `loadSystemDate()`.

import { DestroyRef, Injector, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MatDialogState } from '@angular/material/dialog';
import { Validators, type ValidatorFn } from '@angular/forms';
import { firstValueFrom, type Observable } from 'rxjs';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { RoomBlockDTO, RoomBlockFormData, CreateRoomBlockPayload, ROOM_BLOCK_TYPE } from '../room-block.model';
import { RoomBlockService } from '../room-block.service';
import { BlockRequestIds, blockFieldRule, dateOnlyToDate, plannedEndRequired, readSaveOutcome, systemDateOf } from '../room-block.util';

export abstract class RoomBlockDialogBase extends BaseDialogModuleComponent<RoomBlockDTO, CreateRoomBlockPayload, RoomBlockService> {
  override modulePrefix = 'room-block';

  /** Huỷ các lần đăng ký (nạp ngày hệ thống, đổi Loại) khi hộp đóng. */
  protected readonly destroyRef = inject(DestroyRef);

  /** Ngày hệ thống của khách sạn `yyyy-MM-dd`; null = CHƯA biết (chưa nạp xong hoặc nạp lỗi ⇒ khoá Lưu). */
  systemDate: string | null = null;

  /** Trạng thái lần nạp ngày hệ thống: loading · ready · failed (hiện `g-note` cảnh báo + «Thử lại»). */
  dateState: 'loading' | 'ready' | 'failed' = 'loading';

  /** Câu của máy chủ khi nạp ngày hệ thống lỗi (vd «Khách sạn chưa có ngày hệ thống»); '' khi không có. */
  dateMessage = '';

  /** Câu lỗi CHẶN của máy chủ (thông điệp GATE-08 nguyên văn · «Phòng đã có khoá loại này đang hiệu lực» · «Khoá này đã được đóng» · …) hiện ở `g-note` đầu thân M2 / M3; '' khi không có. Giá trị đã nhập được GIỮ nguyên. */
  blockError = '';

  /** Mã ý định thao tác của lần mở hộp này, mỗi nội dung gửi một mã (R-02-06-10). */
  private readonly requestIds = new BlockRequestIds();

  /** Lệnh ghi đang chờ máy chủ. Nút × vẫn đóng được hộp trong lúc này (chân hộp chỉ khoá nút «Đóng»). */
  private sending = false;

  /** Hộp đã đóng hẳn: phong bì về sau lúc này không còn tới danh sách qua `afterClosed` ⇒ `submit` tự báo. */
  private closed = false;

  /** Validator ô «Ngày bắt đầu» (M2 / B6): luật `validateBlockForm` — bắt buộc · không trước ngày hệ thống · chưa có ngày hệ thống; ô ngày LÕI tự hiện câu dưới ô (UL34). Đọc ngày hệ thống HIỆN TẠI mỗi lần kiểm. */
  protected readonly startDateRule: ValidatorFn = blockFieldRule('startDate', () => this.systemDate);

  /** Validator ô «Ngày cuối khoá dự kiến» (M2 / B6): bắt buộc khi OutOfOrder · không trước ngày bắt đầu (R-02-06-5); gắn / gỡ cùng `Validators.required` ở `syncPlannedEnd`. */
  protected readonly plannedEndRule: ValidatorFn = blockFieldRule('plannedEndDate', () => this.systemDate);

  /** Ngày NHỎ NHẤT chọn được ở ô ngày (`Date` dựng MỘT lần — mảng / đối tượng mới mỗi vòng kiểm tra thay đổi làm control đọc lại input); undefined khi chưa biết. */
  minDate: Date | undefined;

  /** Bộ nhớ của `typeOptions`: danh mục gốc đã dùng và mảng đã dựng (dựng MỘT lần cho một danh mục — mảng mới mỗi vòng kiểm tra thay đổi làm radio vẽ lại). */
  private typeOptionsMemo: { source: unknown; value: Array<{ id: number; name: string; hint: string }> } | null = null;

  /**
   * Hai lựa chọn của ô «Loại» (radio có nhãn + MỘT dòng mô tả «Tên: mô tả» — dev 2026-12-24 chốt review UX, R-02-06-5): lấy tên từ danh mục `roomBlockTypes`, thêm `hint` theo id (OutOfOrder: có ngày cuối · OutOfService: dài hạn, không có ngày cuối).
   * Trả về: mảng cùng một tham chiếu khi danh mục không đổi; rỗng khi danh mục chưa nạp. Id lạ ⇒ `hint` rỗng.
   */
  get typeOptions(): Array<{ id: number; name: string; hint: string }> {
    const source = this.categoryData?.roomBlockTypes;
    if (this.typeOptionsMemo && this.typeOptionsMemo.source === source) return this.typeOptionsMemo.value;
    const hintKey = (id: number): string => (id === ROOM_BLOCK_TYPE.OutOfOrder ? 'room-block.typeHint.outOfOrder' : id === ROOM_BLOCK_TYPE.OutOfService ? 'room-block.typeHint.outOfService' : '');
    const value = (Array.isArray(source) ? source : []).map((t: { id: number; name: string }) => ({
      id: t.id,
      name: t.name,
      hint: hintKey(t.id) ? this.translate.instant(hintKey(t.id)) : '',
    }));
    this.typeOptionsMemo = { source, value };
    return value;
  }

  /**
   * Gắn service + dialogRef vào lớp nền của lõi. Tham số: `injector` của hộp con; `dialogRef` hộp đang mở. TOKEN lớp service (base tự `injector.get`) — KHÔNG truyền instance.
   * Nghe lúc hộp đóng: đóng không kết quả mà còn lần bấm mất phản hồi (có thể đã ghi) ⇒ báo danh sách nạp lại; lệnh còn đang gửi thì để `submit` báo khi có kết quả.
   */
  constructor(injector: Injector, dialogRef: MatDialogRef<any>) {
    super(injector, RoomBlockService, dialogRef);
    dialogRef.afterClosed().subscribe((result) => {
      this.closed = true;
      if (!result && !this.sending && this.requestIds.hasUnanswered) this.refreshList();
    });
  }

  /** Ngày nhỏ nhất của ô ngày (chuỗi `yyyy-MM-dd`): mặc định = ngày hệ thống (R-02-06-4); hộp Gia hạn ghi đè (lớn hơn ngày cuối hiện tại — R-02-06-18). Trả về: ngày hoặc null. */
  protected computeMinDate(): string | null {
    return this.systemDate;
  }

  /** Móc gọi SAU khi nạp được ngày hệ thống (hộp con điền ngày bắt đầu mặc định rồi kiểm lại form). Tham số: `date` ngày hệ thống `yyyy-MM-dd`. */
  protected onSystemDate(date: string): void {
    void date;
  }

  /**
   * Nạp ngày hệ thống (GET /GetSystemDate, quyền Index): thành công ⇒ `ready` + `minDate` + móc `onSystemDate`; phong bì lỗi / không có ngày ⇒ `failed` kèm câu của máy chủ; lỗi mạng ⇒ `failed` với câu chung
   * (interceptor đã báo). Tác dụng phụ: GET /GetSystemDate; đặt lại câu lỗi cũ trước khi gọi. Gọi lại được từ nút «Thử lại».
   */
  loadSystemDate(): void {
    this.dateState = 'loading';
    this.dateMessage = '';
    this.cdr.markForCheck();
    this.service.getSystemDate().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const m = this.responseAdapter.mutation(res);
        const date = m.ok ? systemDateOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (date) {
          this.systemDate = date;
          this.minDate = dateOnlyToDate(this.computeMinDate()) ?? undefined;
          this.dateState = 'ready';
          this.onSystemDate(date);
        } else {
          this.dateState = 'failed';
          this.dateMessage = m.message || this.translate.instant('room-block.sysDateFailed');
        }
        this.cdr.markForCheck();
      },
      error: () => {
        this.dateState = 'failed';
        this.dateMessage = this.translate.instant('room-block.sysDateFailed');
        this.cdr.markForCheck();
      },
    });
  }

  /**
   * Đồng bộ ô «Ngày cuối khoá dự kiến» theo Loại (R-02-06-5): OutOfOrder ⇒ bắt buộc (có dấu *) + luật so ngày `plannedEndRule` và mở; OutOfService (hoặc chưa chọn Loại) ⇒ XOÁ giá trị + khoá `disabled` thật. Hộp không có ô này (Gia hạn) ⇒ không làm gì.
   * Tác dụng phụ: đổi validator / trạng thái khoá của ô, dựng lại `controlOptions.plannedEndDate` (ô chụp `disabled` lúc dựng — fe-codegen-guide §1f) và đánh dấu vẽ lại.
   */
  protected syncPlannedEnd(): void {
    const ctrl = this.form?.get('plannedEndDate');
    if (!ctrl) return;
    if (plannedEndRequired(this.form.get('type')?.value)) {
      ctrl.setValidators([Validators.required, this.plannedEndRule]);   // luật đứng SAU required: câu riêng «Khoá tạm thời phải có ngày cuối…» đè `required: true`
      ctrl.enable({ emitEvent: false });
    } else {
      ctrl.clearValidators();
      ctrl.setValue(null, { emitEvent: false });
      ctrl.disable({ emitEvent: false });
    }
    ctrl.updateValueAndValidity();
    this.updateControlOptionsValueByName('plannedEndDate');
    this.cdr.markForCheck();
  }

  /**
   * Gửi MỘT lần lệnh ghi của M2 / M3 rồi đọc kết quả (`readSaveOutcome`). Nội dung giống lần bấm trước ⇒ cùng RequestId (đã ghi thì máy chủ trả kết quả cũ ERR-DUP = thành công); nội dung khác ⇒ RequestId khác, là lệnh mới.
   * Lỗi ⇒ câu của máy chủ ở `blockError`, giá trị GIỮ nguyên. ERR-STATE nghĩa là danh sách phía sau đã cũ ⇒ báo nạp lại; nếu trước đó có lần bấm mất phản hồi thì thêm câu «Lần bấm trước có thể đã được ghi…».
   * Hộp đã đóng trước khi có kết quả ⇒ báo danh sách trong mọi trường hợp; bị từ chối thì hiện câu lỗi thành toast vì `blockError` không còn chỗ hiện.
   * Tham số: `draft` thân lệnh (`requestId` để trống); `call` hàm gọi API. Trả về: phong bì thành công, hoặc `null` khi máy chủ từ chối. Lỗi mạng / HTTP ném cho footer bắt. Tác dụng phụ: một lần POST; đổi `blockError`.
   */
  protected async submit<T extends { requestId: string }>(draft: T, call: (payload: T) => Observable<unknown>): Promise<unknown> {
    this.blockError = '';
    const payload = this.requestIds.stamp(draft);
    const res = await this.send(call(payload));
    const outcome = readSaveOutcome(res);
    this.requestIds.answered(payload.requestId, outcome.renewRequestId);
    if (outcome.ok) {
      if (this.closed) this.refreshList(res);
      return res;
    }
    this.blockError = outcome.message || this.translate.instant('room-block.saveFailed');
    const leaving = this.dialogRef?.getState() !== MatDialogState.OPEN;   // đã đóng hoặc đang chạy hiệu ứng đóng
    if (outcome.renewRequestId || leaving) this.refreshList();   // không thành công mà phải đổi mã = ERR-STATE
    if (leaving) this.gSnack.warn({ title: this.blockError });
    else if (outcome.renewRequestId && this.requestIds.hasUnanswered) this.blockError = `${this.blockError.replace(/\.$/, '')}. ${this.translate.instant('room-block.earlierSendMaybeSaved')}`;
    this.cdr.markForCheck();
    return null;
  }

  /** Gửi và chờ phản hồi, bật `sending` trong lúc chờ. Tham số: `request` lời gọi API. Trả về: phong bì. Mất phản hồi ⇒ ném lại lỗi; hộp đã đóng thì báo danh sách nạp lại trước (lệnh có thể đã ghi). */
  private async send(request: Observable<unknown>): Promise<unknown> {
    this.sending = true;
    try {
      return await firstValueFrom(request);
    } catch (err) {
      if (this.closed) this.refreshList();
      throw err;
    } finally {
      this.sending = false;
    }
  }

  /** Báo danh sách phía sau hộp nạp lại. Tham số: `saved` phong bì thành công về sau khi hộp đã đóng. Hộp B6 không có danh sách ⇒ không làm gì. */
  private refreshList(saved?: unknown): void {
    (this.data as RoomBlockFormData | undefined)?.refreshList?.(saved);
  }

  /** Kiểm lại MỘT ô: luật so ngày đọc ô khác / ngày hệ thống, đổi chúng KHÔNG tự kiểm lại ô này. Tham số: `name` tên ô; ô không có ⇒ bỏ qua. Tác dụng phụ: chạy validator của ô (và cập nhật trạng thái form). */
  protected revalidate(name: string): void {
    this.form?.get(name)?.updateValueAndValidity();
  }
}
