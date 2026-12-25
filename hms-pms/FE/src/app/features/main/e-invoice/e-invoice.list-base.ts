// e-invoice.list-base.ts — LỚP NỀN chung của bốn màn danh sách hoá đơn (M1 nháp · M2 bill chưa lập · M3 chọn bill · M6 chờ ký / đã ký · M8 đã phát hành): quyền fail-closed (RD-75),
// ngữ cảnh màn (GET GetContext — thanh cảnh báo R-09-01-57 / R-09-02-14 / R-09-02-35 + khả năng bộ chuyển đổi bật / khoá nút), ô lọc theo `param` của cột (lessons #23),
// gửi lệnh theo ý định (lessons #22), dừng sau `await` khi rời màn / đổi khách sạn (lessons #25), mở hộp chi tiết (M11).

import { DestroyRef, Directive, Injector, OnInit } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { ApiResponseData } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { BaseMainModuleComponent } from '@ui/base/base-main-module.component';
import { RequestIntent } from '../../shared/request-intent.util';
import { EINVOICE_PAGE_SIZE, EINVOICE_PAGE_SIZES, EINVOICE_ROLE_ACTIONS, EInvoiceContextDTO, EInvoiceWriteResultDTO } from './e-invoice.model';
import { EInvoiceService } from './e-invoice.service';
import { failClosedRoleKeys, mustStop } from './e-invoice.util';
import { newEInvoiceIntent, sendEInvoiceCommand, sendFailureKey } from './e-invoice.command';
import { EInvoiceDetailComponent } from './detail/e-invoice-detail.component';

@Directive()
export abstract class EInvoiceListBase<T> extends BaseMainModuleComponent<T, EInvoiceService> implements OnInit {
  override moduleName = 'EInvoice';
  override modulePrefix = 'e-invoice';
  override pageSizeOptions = EINVOICE_PAGE_SIZES;

  /** Ngữ cảnh màn (null khi chưa tải / tải lỗi — nút phụ thuộc khả năng bị khoá). */
  ctx: EInvoiceContextDTO | null = null;
  /** Đã có kết quả của GetContext (kể cả lỗi) — dải cảnh báo chỉ GIỮ CHỖ tới lúc này; về rồi mà không có cảnh báo thì thu lại, không chiếm chỗ thường trực (dev 2026-12-24, R7). */
  ctxLoaded = false;
  /** Đang gửi một lệnh (khoá nút / menu). */
  running = false;

  protected destroyed = false;
  private readonly intents = new Map<string, RequestIntent>();

  /** Gắn dịch vụ hoá đơn và đánh dấu đã huỷ khi rời trang. */
  protected constructor(injector: Injector) {
    super(injector, EInvoiceService);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** Cỡ trang mặc định 20 (EInvoiceRules.DefaultPageSize). */
  protected override get defaultPageSize(): number { return EINVOICE_PAGE_SIZE; }

  /** Vòng đời lớp nền + nạp ngữ cảnh màn. */
  override ngOnInit(): void {
    super.ngOnInit();
    void this.loadContext();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey(): void {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, EINVOICE_ROLE_ACTIONS);
  }

  /** Đổi tài khoản / khách sạn ⇒ bỏ ý định cũ, nạp lại ngữ cảnh + lưới (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    this.intents.clear();
    if (change.kind === 'account') {
      void this.loadContext();
      this.search();
    }
  }

  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của cột (`param` — lessons #23). */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc vào `params`. */
  setFindValue(col: any, value: unknown): void {
    (this.params as Record<string, unknown>)[this.findKey(col)] = value;
  }

  /** Nạp ngữ cảnh màn (GetContext). */
  protected async loadContext(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.context());
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.ctx = res?.status ? (res.data ?? null) : null;
    } catch {
      this.ctx = null;
    }
    this.ctxLoaded = true;
    this.cdr.markForCheck();
  }

  /** M11 — hộp chi tiết + chuỗi quan hệ (quyền Detail). */
  openDetail(row: { id: number } | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(EInvoiceDetailComponent, row, 'dialog-xl', () => undefined);
  }

  /** Ý định của một nơi gửi (giữ qua các lần bấm của cùng màn). */
  protected intentOf(scope: string): RequestIntent {
    let intent = this.intents.get(scope);
    if (!intent) {
      intent = newEInvoiceIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope);
      this.intents.set(scope, intent);
    }
    return intent;
  }

  /**
   * Gửi một lệnh ghi không qua hộp (Đối soát, Xoá nháp đã xác nhận…): khoá nút khi đang gửi; thành công ⇒ toast + nạp lại; từ chối ⇒ toast câu máy chủ; mất phản hồi ⇒ báo giữ mã.
   * `doneKey` = khoá câu thành công, hoặc HÀM trả khoá theo KẾT CỤC (Đối soát — dev 2026-12-24, D8a): hàm được gọi sau khi lệnh OK, có thể đọc lại trạng thái dòng; lệnh trùng thì vẫn báo «đã xử lý».
   * Trả về: dữ liệu kết quả khi thành công, null khi không.
   */
  protected async runCommand(kind: string, scope: string, content: Record<string, unknown>,
    call: (requestId: string) => Observable<ApiResponseData<EInvoiceWriteResultDTO>>, doneKey: string | ((data: EInvoiceWriteResultDTO | null) => Promise<string>)): Promise<EInvoiceWriteResultDTO | null> {
    if (this.running) return null;
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    try {
      const sent = await sendEInvoiceCommand(this.responseAdapter, this.intentOf(scope), kind, content, call);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return null;
      if (sent.lost || sent.forbidden) {
        this.gSnack.error({ title: this.translate.instant(sendFailureKey(sent)) });
        return null;
      }
      if (sent.outcome?.ok) {
        // Lệnh trùng ⇒ câu «đã xử lý ở lần trước» (không đoán kết cục); còn lại ⇒ khoá cố định hoặc khoá do hàm quyết sau khi đọc lại trạng thái.
        const key = sent.outcome.duplicate ? 'e-invoice.duplicate' : typeof doneKey === 'string' ? doneKey : await doneKey(sent.data);
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return null;
        this.gSnack.success({ title: this.translate.instant(key) });
        this.searchPage();
        return sent.data;
      }
      this.gSnack.error({ title: sent.outcome?.message || this.translate.instant('e-invoice.failed') });
      if (sent.outcome?.code === 'ERR-STATE') this.searchPage();
      return null;
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }
}
