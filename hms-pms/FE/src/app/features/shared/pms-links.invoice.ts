// pms-links.invoice.ts — nửa NẠP CHẬM của lối tắt «Thêm hoá đơn» (A-238): đọc ngữ cảnh hoá đơn của khách sạn → hộp chọn bill (lọc sẵn mã đặt phòng) → màn hoá đơn. Đúng hai bước của màn Hoá đơn điện tử.
import { Injector } from '@angular/core';
import type { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import type { RoleContextService } from '@core/services/role-context.service';
import { EInvoiceBillPickComponent } from '../main/e-invoice/bill-pick/e-invoice-bill-pick.component';
import { EInvoiceFormComponent } from '../main/e-invoice/form/e-invoice-form.component';
import { EInvoiceService } from '../main/e-invoice/e-invoice.service';
import type { EInvoiceBillDTO } from '../main/e-invoice/e-invoice.model';

export interface InvoiceFlowInput {
  dialog: MatDialog;
  roleContext: RoleContextService;
  injector: Injector;
  roleKey: Record<string, string>;
  bookingReference: string;
  onChanged: () => void;
  /** Người dùng còn ở đúng chỗ đã bấm (chưa đổi khách sạn, chưa sang màn khác, chưa đóng hộp đang gọi). */
  stillHere: () => boolean;
}

/** Chạy luồng «Thêm hoá đơn» cho một đơn. Đọc ngữ cảnh lỗi ⇒ báo nguyên văn, không mở. */
export async function openInvoiceFlow(input: InvoiceFlowInput): Promise<void> {
  const { dialog, roleContext, roleKey, bookingReference } = input;
  const injector = Injector.create({ providers: [{ provide: EInvoiceService, useClass: EInvoiceService }], parent: input.injector });
  const hotel = roleContext.currentDepartment;
  const fail = (message?: string | null) => injector.get(GSnackbarService).error({ title: message || injector.get(TranslateService).instant('e-invoice.loadError') });
  let context;
  try {
    const res = await firstValueFrom(injector.get(EInvoiceService).context());
    if (!res?.status || !res.data) { fail(res?.message); return; }
    context = res.data;
  } catch {
    fail();
    return;
  }
  if (!input.stillHere()) return;
  const shared = { roleKey, moduleName: 'EInvoice', modulePrefix: 'e-invoice' };
  const picked = dialog.open(EInvoiceBillPickComponent, {
    data: { dto: { context, addTo: null, exclude: [], bookingReference }, ...shared },
    panelClass: ['dialog-2xl', 'pms-dialog-tall'], autoFocus: false, disableClose: true,
  });
  const bills = (await firstValueFrom(picked.afterClosed())) as EInvoiceBillDTO[] | undefined;
  if (!bills?.length || roleContext.currentDepartment !== hotel) return;
  dialog.open(EInvoiceFormComponent, {
    data: { dto: { id: null, bills, context }, ...shared },
    panelClass: ['dialog-2xl', 'pms-dialog-tall'], autoFocus: false, disableClose: true,
  }).afterClosed().subscribe((result) => { if (result) input.onChanged(); });
}
