// folio.write-base.ts — khung CHUNG của các hộp GHI TIỀN của Folio (M5 · M6 · M8 · M9 · M10 · M13; đợt 2: M11 · M12 · M14 · M15 · M16): nạp ngữ cảnh (ngày hệ thống làm ExpectedDate, điều kiện mở), gửi lệnh theo Ý ĐỊNH
// (lessons #22), phân loại kết cục, dừng sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25), lỗi theo ô, nạp lại ngữ cảnh sau ERR-STATE / ERR-DAY / OK.
// KHÔNG có @Component / lifecycle hook ở lớp nền (huỷ qua `DestroyRef`); mỗi hộp con khai selector, template và form riêng.
import { DestroyRef, Injector } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, firstValueFrom } from 'rxjs';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { UNSAVED_CHANGES_DIALOG_ID, confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { SimpleTableRowTone } from '@ui/simple-table';
import type { RequestIntent } from '../../shared/request-intent.util';
import { FolioContextKind, FolioPostContextDTO, FolioPostResultDTO } from './folio.model';
import { FolioService } from './folio.service';
import { blockedNote, fieldKey, fingerprintOf, folioMoney, folioSegments, mustStop, outcomeKind, typedAmountText } from './folio.util';
import { debtBills, isBlockedRow } from './folio.dot2.util';
import type { FolioBillChoice } from './write-frame/folio-auto-bill.component';
import { IntentSend, dupIsSame, newFolioIntent, sendWithIntent } from './folio.intent';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';

export interface FolioTopNote { tone: 'warn' | 'error'; text: string }

/** Dữ liệu chung mở một hộp ghi từ M1 (`folioKey` 0 = sổ quỹ chung; `onChanged` = M1 nạp lại). */
export interface FolioWriteData {
  reservationId: number;
  bookingReference: string;
  folioKey: number | null;
  page: number | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
  /** Cấu hình «AutoMoveToMain» của tổng quan: hộp Thêm dịch vụ / thu chi ghi vào sổ quỹ chung thay cho Folio đang xem (R-08-02-9). */
  autoMoveToMain?: boolean;
  /** Chỉ hộp Thêm dịch vụ (M5): LOẠI dịch vụ đã bấm ở thanh ghi của M1 (v2.8) — loại đã chốt, hộp không còn cột chọn loại; vắng ⇒ hộp ba cột. */
  typeId?: number;
}

export abstract class FolioWriteBase extends BaseDialogModuleComponent<unknown, unknown, FolioService> {
  override moduleName = 'Folio';
  override modulePrefix = 'folio';

  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: FolioTopNote | null = null;
  context: FolioPostContextDTO | null = null;
  /** Tổng Folio đã ghi dòng cuối: hiện số dư sau khi ghi ở thông báo. */
  lastResult: FolioPostResultDTO | null = null;
  /** Mã giao dịch VƯỚNG (GATE-07) máy chủ trả khi từ chối cả lệnh (`blockedIds`): hộp có bảng giao dịch tô đỏ đúng các dòng này (A-111 · 6c). Xoá ở lần gửi kế tiếp. */
  blockedIds: number[] = [];

  private blockedToneIds: number[] | null = null;
  private blockedToneFn: SimpleTableRowTone<{ id: number }> = () => null;

  /** Tô đỏ dòng vướng ở bảng lõi: bảng chỉ vẽ lại khi ĐẦU VÀO đổi, nên trả một hàm MỚI mỗi lần `blockedIds` đổi. */
  get blockedTone(): SimpleTableRowTone<{ id: number }> {
    if (this.blockedToneIds !== this.blockedIds) {
      const ids = this.blockedIds;
      this.blockedToneIds = ids;
      this.blockedToneFn = (row) => (isBlockedRow(ids, row.id) ? 'error' : null);
    }
    return this.blockedToneFn;
  }

  /** Đang nạp lại ngữ cảnh sau một lệnh ghi: số dư trên hộp còn là số CŨ. Hộp có nút tính theo số dư thì khoá nút đó và Lưu tới khi về. */
  reloading = false;

  protected intent: RequestIntent;
  /** Hộp phải có số dư MỚI mới làm tiếp được: nạp lại hỏng ⇒ hiện lỗi + «Thử lại» thay vì để số cũ. */
  protected readonly retryWhenStale: boolean = false;
  protected destroyed = false;
  /** Ô có trong form nhưng KHÔNG vẽ trên màn: lỗi máy chủ của các ô này hiện ở đầu thân (không đặt lên ô không ai thấy). */
  protected readonly offScreenFields: readonly string[] = [];
  private contextSubscription?: Subscription;

  /** Gắn dịch vụ Folio, bộ giữ mã RequestIntent theo việc và huỷ lượt nạp khi hộp đóng. */
  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>, intentScope: string) {
    super(injector, FolioService, dialogRef);
    this.intent = newFolioIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, intentScope);
    injector.get(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.contextSubscription?.unsubscribe();
    });
  }

  /** Mã đơn đang ghi vào. */
  protected get reservationId(): number { return this.data.reservationId as number; }

  /** Số tiền MỘT kiểu «2.000.000» ở mọi hộp ghi (H2, ui-design.md v2.2 — cùng `money()` của M1, thay `| number` / `formatNumber` cho TIỀN); trống ⇒ «—». */
  money(value: number | null | undefined): string { return folioMoney(value); }

  /** Ngày hệ thống của ngữ cảnh = `ExpectedDate` của lệnh ghi tiền (R-08-02-19). */
  protected get expectedDate(): string | null { return this.context?.systemDate ?? null; }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Nạp ngữ cảnh của hộp (ngày hệ thống, dịch vụ, phòng-đơn, số dư từng bill, điều kiện mở). `after` chạy khi nạp xong, trước khi vẽ. */
  protected loadContext(kind: FolioContextKind, paymentKind: number | null, after?: (ctx: FolioPostContextDTO) => void): void {
    this.contextSubscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    if (this.context === null) this.loadState = 'loading';
    this.contextSubscription = this.service.postContext(this.reservationId, kind, paymentKind).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const ctx = outcome.ok ? this.responseAdapter.payload<FolioPostContextDTO>(res) : null;
        if (!ctx) {
          if (this.context === null || (this.reloading && this.retryWhenStale)) this.loadState = 'failed';
          else this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('folio.loadContextFailed') };
        } else {
          this.context = ctx;
          this.loadState = 'ready';
          this.reloading = false;
          after?.(ctx);
        }
        this.cdr.markForCheck();
      },
      error: () => {
        if (this.context === null || (this.reloading && this.retryWhenStale)) this.loadState = 'failed';
        this.cdr.markForCheck();
      },
    });
  }

  /** Tên đọc được của một giao dịch vướng (hộp Huỷ / Chuyển biết các dòng đã chọn); hộp không có bảng giao dịch ⇒ null. Dùng cho câu báo vướng — Id giao dịch KHÔNG lên chữ chính (dev 2026-12-24, S1c). */
  protected txLabelOf(_id: number): string | null { return null; }

  /** Móc: ngữ cảnh MỚI sau một lệnh vừa về; `rejected` = lệnh bị từ chối (ERR-STATE / ERR-DAY). Hộp nào tính sẵn theo số dư thì ghi đè. */
  protected onContextReloaded(rejected: boolean): void {}

  /** Nạp lại ngữ cảnh sau một lệnh (số trên hộp coi là cũ tới khi bản mới về). */
  private reloadContext(kind: FolioContextKind, paymentKind: number | null, rejected: boolean): void {
    this.reloading = true;
    this.loadContext(kind, paymentKind, () => this.onContextReloaded(rejected));
  }

  /** Hộp không mở được khi ngữ cảnh báo `canOpen = false` (R-08-01-18 e, f; R-08-03-4): nút Lưu khoá, lý do hiện ở đầu thân. */
  get blockedReason(): string | null {
    return this.context && !this.context.canOpen ? this.context.blockedReason || this.translate.instant('folio.blocked') : null;
  }

  /** Đủ điều kiện gửi: đã nạp ngữ cảnh, có ngày hệ thống, hộp không bị chặn, không đang xử lý. */
  protected get canSend(): boolean {
    return this.loadState === 'ready' && this.context !== null && this.expectedDate !== null && this.context.canOpen && !this.saving && !this.asking;
  }

  /**
   * Gửi MỘT lệnh ghi theo ý định và trả kết quả cho `g-dialog-footer`: OK ⇒ thông báo + đóng (hoặc «thêm mới»); ERR-DUP chỉ coi là đã ghi khi đúng lần đang làm; ERR-STATE / ERR-DAY ⇒ nạp lại ngữ cảnh
   * (mã mới theo kết quả của RequestIntent); lỗi theo ô ⇒ trả `field` cho footer; còn lại giữ hộp + giá trị với thông điệp ở ĐẦU thân (R-08-02-*).
   * @param kind loại ngữ cảnh để nạp lại. @param onDupRef tuỳ chọn: xử lý cảnh báo mềm trùng mã tham chiếu (hộp thanh toán) — trả lại kết quả cho footer hoặc `null` để giữ hộp.
   */
  protected async submit(
    draft: object,
    call: (requestId: string) => Observable<unknown>,
    reloadKind: { kind: FolioContextKind; paymentKind: number | null },
    onDupRef?: (sent: IntentSend) => Promise<any> | any,
  ): Promise<any> {
    this.saving = true;
    this.topNote = null;
    this.blockedIds = [];
    const turn = this.roleContext.currentDepartment;
    try {
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), call);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const result = this.responseAdapter.payload<FolioPostResultDTO>(sent.res);
      this.blockedIds = kind === 'ok' || kind === 'dup' ? [] : [...(result?.blockedIds ?? [])];
      if (kind === 'ok' || (kind === 'dup' && dupIsSame(sent))) {
        this.lastResult = result;
        this.data.onChanged?.();
        this.reloadContext(reloadKind.kind, reloadKind.paymentKind, false);
        return { ...(sent.res as object), message: this.successMessage(result, kind === 'dup') };
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là «đã ghi»: kết quả cũ của mã này không chắc khớp nội dung vừa gửi ⇒ giữ hộp, báo kiểm sổ (lessons #22).
        this.data.onChanged?.();
        this.topNote = { tone: 'warn', text: this.translate.instant('folio.duplicateCheck') };
        return null;
      }
      if (kind === 'dupRef' && onDupRef) return await onDupRef(sent);
      if (kind === 'field') {
        const key = fieldKey(sent.outcome.field);
        if (!this.offScreenFields.includes(key) && this.form.get(key)?.enabled) return { ...(sent.res as object), field: key };
      }
      if (kind === 'state' || kind === 'day') {
        this.data.onChanged?.();
        this.reloadContext(reloadKind.kind, reloadKind.paymentKind, true);
      }
      // Câu báo vướng: mọi khối CÙNG loại có câu riêng ⇒ câu của FE kèm TÊN các dòng; khối LẪN loại hoặc loại mang số tiền (công nợ âm) ⇒ mỗi dòng giữ câu máy chủ của chính nó,
      // «Giao dịch 48210» đổi thành tên dòng (không Id trên chữ chính — dev 2026-12-24, S1c; review độc lập R3a / R3b).
      const text = blockedNote(sent.outcome.code, sent.outcome.message ?? '', this.blockedIds, (id) => this.txLabelOf(id), (key, params) => this.translate.instant(key, params)) || this.translate.instant('folio.saveFailed');
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' ? 'warn' : 'error', text };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: interceptor đã báo; giữ giá trị + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Đang hỏi xác nhận: bật TRƯỚC khi mở hộp hỏi nên bấm đúp / Enter lặp không mở hai hộp xác nhận và không gửi hai lệnh (nút footer cũng tự khoá bằng isProcess, đây là lớp chắn thứ hai). */
  protected asking = false;

  /** Hộp xác nhận «Bạn có muốn tạo không?» (R-08-02-*): `true` khi người dùng bấm xác nhận; đóng ⇒ `false` (không ghi); đang hỏi dở thì không mở hộp thứ hai. */
  protected async askConfirm(data: ConfirmationDialogData): Promise<boolean> {
    if (this.asking) return false;
    this.asking = true;
    try {
      const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
      return !!(await firstValueFrom(ref.afterClosed()));
    } finally {
      this.asking = false;
    }
  }

  // ───────────────────────────── Khuôn hộp ghi đợt 1 (bản mẫu folio-adjust-preview, áp màn thật 2026-12-11) ─────────────────────────────

  /** Dấu × và «Đóng»: đang gửi lệnh thì không đóng (kết quả sẽ mất, bấm lại là ghi hai lần); đã gõ mà chưa ghi thì hỏi trước. Hộp Thêm dịch vụ có phần nhập của nhiều dịch vụ nên tự ghi đè. */
  readonly confirmClose: () => Promise<boolean> = async () =>
    !this.saving && (!this.form?.dirty || !!(await firstValueFrom(confirmDiscard(this.dialog, this.translate, { title: this.translate.instant('folio.postCols.discardTitle') }))));

  /** Chân hộp: kèm kết quả = vừa ghi xong (đóng thẳng); không kết quả = bấm «Đóng». */
  readonly footerClose: (result?: unknown) => void = (result) => {
    if (this.saving) return;
    if (result) { this.close(result); return; }
    void this.confirmClose().then((ok) => { if (ok) this.close(null); });
  };

  /** Đường dẫn «Ghi vào …» cạnh tiêu đề: Folio (một hoặc hai đoạn) + «Trang n». */
  protected pathOf(folioKey: number | null, page: number | null): string[] {
    const card = this.context?.rooms.find((r) => r.folioKey === folioKey);
    const segments = folioSegments(card, folioKey, (key, params) => this.translate.instant(key, params));
    return page === null ? segments : [...segments, this.translate.instant('folio.ctx.page', { n: page })];
  }

  /** Các bill còn nợ của đơn cho menu «Đổi bill» (Đền bù, Thu thay). */
  protected debtChoices(): FolioBillChoice[] {
    return debtBills(this.context?.bills ?? []).map((b) => {
      const folioKey = b.folioReservationRoomId ?? 0;
      const target = this.pathOf(folioKey, null).join(' › ') || b.folioName;
      return { folioKey, page: b.page, balance: b.balance, label: this.translate.instant('folio.write.billOption', { target, page: b.page, balance: folioMoney(b.balance) }) };
    });
  }

  /** Một mẫu xác nhận cho mọi hộp ghi: «việc · số tiền · ghi vào …, Trang n», nút xác nhận gọi đúng tên việc; `extra` = các dòng riêng của hộp. */
  protected confirmWrite(action: string, what: string, total: string, path: readonly string[], page: number | null, extra: readonly string[] = [], options: Partial<ConfirmationDialogData> = {}): Promise<boolean> {
    const line = this.translate.instant('folio.post.confirmLine', { service: what, total, target: this.targetText(path, page), page });
    return this.confirmLines(action, line, extra, options);
  }

  /**
   * Mẫu xác nhận của hộp THU CHI (Thanh toán · Đặt cọc · Hoàn tiền · Công nợ · Thanh toán thay): «Thu 500.000 · Tiền mặt · ghi vào P.103 › Folio 10, Trang 2» — ĐỘNG TỪ theo loại + SỐ NGƯỜI GÕ (dương);
   * dấu âm / dương chỉ nằm ở sổ giao dịch, KHÔNG hiện ở câu hỏi (dev 2026-12-24, D1a). Dùng cả cho Đền bù · Giảm giá (Q1): `method` là nơi nói đối tượng (phòng · dịch vụ); `amount` là chuỗi
   * khi số đã dựng sẵn (giảm theo phần trăm: «10%»).
   */
  protected confirmPayment(action: string, verb: string, amount: number | string | null, method: string, path: readonly string[], page: number | null, extra: readonly string[] = [], options: Partial<ConfirmationDialogData> = {}): Promise<boolean> {
    const line = this.translate.instant('folio.post.confirmPayLine', { verb, amount: typeof amount === 'string' ? amount : typedAmountText(amount), method, target: this.targetText(path, page), page });
    return this.confirmLines(action, line, extra, options);
  }

  /** «Ghi vào» của câu xác nhận: đường dẫn nơi ghi; có số trang thì bỏ đoạn «Trang n» cuối đường dẫn (câu đã nói trang riêng). */
  private targetText(path: readonly string[], page: number | null): string {
    return (page === null ? path : path.slice(0, -1)).join(' › ');
  }

  /** Hộp xác nhận chung: tiêu đề + nút theo tên việc, thân = dòng chính + các dòng riêng của hộp. */
  private confirmLines(action: string, line: string, extra: readonly string[], options: Partial<ConfirmationDialogData>): Promise<boolean> {
    return this.askConfirm({
      title: this.translate.instant('folio.write.confirmTitle', { action }), message: [line, ...extra].join('\n'),
      icon: 'help_outline', variant: 'primary', okLabel: action, cancelLabel: this.translate.instant('folio.back'), focusOk: true, ...options,   // UI-08-03-10: Enter, Enter là ghi
    });
  }

  /** Câu thành công: «Đã ghi … Số dư bill: X» (máy chủ trả `billBalance`). */
  protected successMessage(result: FolioPostResultDTO | null, repeated: boolean): string {
    const key = repeated ? 'folio.postedAgain' : 'folio.posted';
    return this.translate.instant(key, { balance: result ? folioMoney(result.billBalance) : '—' });
  }

  /** Cảnh báo mềm của máy chủ (giảm giá vượt số nợ…) gộp thành một dòng. */
  get warningsText(): string {
    return (this.lastResult?.warnings ?? []).join(' ');
  }
}
