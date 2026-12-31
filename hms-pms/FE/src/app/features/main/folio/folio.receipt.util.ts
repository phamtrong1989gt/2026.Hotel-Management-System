// folio.receipt.util.ts — LOGIC THUẦN của khung xem trước «Phiếu thanh toán» (M20, F-08-07 R-08-07-6…9; dev 2026-12-28 «in cho khách hàng … các con số phải là dương»).
// Khung xem trước phải KHỚP bản in PDF (`PmsReportDocuments.Receipt` ở BE): cùng dòng đầu phiếu, hai bảng, cột chỉ hiện khi có số, dòng theo trang, phần tổng, câu phí / thuế.
// Mọi con số do máy chủ tính sẵn và KHÔNG âm; tệp này chỉ xếp chỗ và đổi thành chữ, không cộng trừ tiền.
import { FolioReceiptBodyDTO, FolioReceiptInfoDTO, FolioReceiptSectionDTO, FolioReceiptTotalDTO } from './folio.model';
import { cleanText, folioDate, folioDateTime, folioMoney, folioNumber } from './folio.util';

/** Hàm dịch của màn (`translate.instant`). */
export type ReceiptTranslate = (key: string, params?: object) => string;

/** Một dòng «nhãn: giá trị» ở đầu phiếu (nhãn đã dịch). */
export interface ReceiptInfoRow { label: string; value: string }

/** Loại hàng: `head` tên trang · `line` giao dịch · `item` sản phẩm con · `total` số cuối của trang · `empty` bảng chưa có dòng nào. */
export type ReceiptRowKind = 'head' | 'line' | 'item' | 'total' | 'empty';

/** Một hàng của bảng trên phiếu: mọi ô đã là chữ, chuỗi rỗng = ô trống như bản in. */
export interface ReceiptRow {
  id: string; kind: ReceiptRowKind; date: string; name: string; quantity: string; price: string; discount: string; total: string; refund: string;
}

/** Một dòng của phần tổng. */
export interface ReceiptTotalRow { key: string; label: string; amount: string; strong: boolean }

/** Toàn bộ nội dung khung xem trước, dựng một lần cho mỗi thân phiếu (và mỗi lần đổi ngôn ngữ). */
export interface ReceiptPreview {
  subtitle: string; info: ReceiptInfoRow[]; services: ReceiptRow[]; showDiscount: boolean; payments: ReceiptRow[]; refundColumn: 'refund' | 'refundOrVoid' | null; totals: ReceiptTotalRow[]; taxNote: string | null;
}

/** Dòng tổng của trang in ngay trong bảng dịch vụ (phần còn lại nằm ở bảng thanh toán) khi phiếu có nhiều trang. */
const SERVICE_TOTAL_KEYS = ['discount', 'adjustment', 'payable', 'payableBack'];
const PAYMENT_TOTAL_KEYS = ['remaining', 'remainingBack'];

/** Ngày giờ «dd/MM/yyyy HH:mm» (không giây) như bản in; trống ⇒ «—». */
function moment(value: string | null | undefined): string {
  const text = folioDateTime(value);
  return text === '—' ? text : text.slice(0, 16);
}

/** «giờ nhận – giờ trả»; sổ quỹ chung không có cả hai ⇒ MỘT gạch. */
function stay(checkIn: string | null | undefined, checkOut: string | null | undefined): string {
  return !checkIn && !checkOut ? '—' : `${moment(checkIn)} – ${moment(checkOut)}`;
}

/** Dựng một hàng, ô không khai thì để trống. */
function row(id: string, kind: ReceiptRowKind, cells: Partial<ReceiptRow>): ReceiptRow {
  return { date: '', name: '', quantity: '', price: '', discount: '', total: '', refund: '', ...cells, id, kind };
}

/** Bốn mục cố định, rồi người đặt (khi khác khách hàng), trang (khi in một phần) và thông tin khách đã nhập của từng trang (R-08-07-6, R-08-07-7). */
export function receiptInfo(body: FolioReceiptBodyDTO, t: ReceiptTranslate): ReceiptInfoRow[] {
  const room = body.roomCode || t(body.folioKey === 0 ? 'folio.receipt.roomShared' : 'folio.receipt.roomUnassigned');
  const lines: [string, string][] = [
    ['customer', body.customerName], ['booking', body.bookingReference], ['room', room], ['stay', stay(body.checkInTime, body.checkOutTime)],
  ];
  if (body.ordererFullName !== body.customerName) lines.push(['orderer', body.ordererFullName]);
  if (body.isPartial && body.page) lines.push(['page', String(body.page)]);
  const manyPages = body.sections.length > 1;
  const guest = body.sections.flatMap((section) => receiptGuestLines(section.info, manyPages).map(({ key, value }) => {
    const label = t(`folio.${key}`);
    return { label: manyPages ? t('folio.receipt.ofPage', { label, page: section.page }) : label, value };
  }));
  return [...lines.map(([key, value]) => ({ label: t(`folio.receipt.${key}`), value })), ...guest];
}

/** Thông tin khách của một trang: chỉ dòng CÓ chữ; tên người nhận chỉ ghi khi in nhiều trang (in một trang thì tên đó đã là «Khách hàng»). */
export function receiptGuestLines(info: FolioReceiptInfoDTO | null | undefined, manyPages: boolean): { key: string; value: string }[] {
  if (!info) return [];
  const keys = [...(manyPages ? ['receiverName' as const] : []), 'receiverAddress', 'receiverTaxCode', 'receiverPhone', 'receiverEmail', 'note'] as const;
  return keys.map((key) => ({ key, value: cleanText(info[key]) ?? '' })).filter((x) => x.value !== '');
}

/** Các dòng tổng của một trang có mã trong `keys`, chỉ dùng khi phiếu nhiều trang. */
function pageTotals(section: FolioReceiptSectionDTO, keys: readonly string[], t: ReceiptTranslate): ReceiptRow[] {
  return section.totals.filter((x) => keys.includes(x.key))
    .map((x) => row(`${section.page}-${x.key}`, 'total', { name: t('folio.receipt.ofPage', { label: t(`folio.receipt.total.${x.key}`), page: section.page }), total: folioMoney(x.amount) }));
}

/** Các hàng của bảng «Dịch vụ đã sử dụng». */
function serviceRows(body: FolioReceiptBodyDTO, t: ReceiptTranslate): ReceiptRow[] {
  const manyPages = body.sections.length > 1;
  const rows = body.sections.flatMap((section) => {
    const lines = section.lines.flatMap((line) => [
      row(`${line.id}`, 'line', {
        date: folioDate(line.dateSystem), name: line.serviceName, quantity: folioNumber(line.quantity), price: folioMoney(line.price),
        discount: line.totalDiscount > 0 ? folioMoney(line.totalDiscount) : '', total: folioMoney(line.total),
      }),
      ...line.items.map((item, i) => row(`${line.id}-${i}`, 'item', { name: `— ${item.productName}`, quantity: folioNumber(item.quantity), price: folioMoney(item.price), total: folioMoney(item.total) })),
    ]);
    const totals = pageTotals(section, SERVICE_TOTAL_KEYS, t);
    return manyPages && lines.length + totals.length > 0 ? [pageHead(section, t), ...lines, ...totals] : lines;
  });
  return rows.length ? rows : [row('empty', 'empty', { name: t('folio.receipt.noService') })];
}

/** Các hàng của bảng «Thanh toán»; `total` là cột «Số tiền», `refund` là cột «Hoàn lại khách» / «Hoàn / huỷ». */
function paymentRows(body: FolioReceiptBodyDTO, t: ReceiptTranslate): ReceiptRow[] {
  const manyPages = body.sections.length > 1;
  const rows = body.sections.flatMap((section) => {
    const lines = section.payments.map((x) => row(`${x.id}`, 'line', { date: folioDate(x.dateSystem), name: x.name, total: folioMoney(x.amount, ''), refund: folioMoney(x.refundAmount, '') }));
    return manyPages ? [pageHead(section, t), ...lines, ...pageTotals(section, PAYMENT_TOTAL_KEYS, t)] : lines;
  });
  return rows.length ? rows : [row('empty', 'empty', { name: t('folio.receipt.noPayment') })];
}

/** Hàng tên trang. */
function pageHead(section: FolioReceiptSectionDTO, t: ReceiptTranslate): ReceiptRow {
  return row(`page-${section.page}`, 'head', { name: t('folio.receipt.pageHead', { page: section.page }) });
}

/** «Thành tiền đã gồm phí phục vụ … và thuế ….»; vế bằng 0 thì bỏ, cả hai bằng 0 ⇒ null. */
export function receiptTaxNote(fee: number, tax: number, t: ReceiptTranslate): string | null {
  const key = fee > 0 ? (tax > 0 ? 'both' : 'fee') : tax > 0 ? 'tax' : null;
  return key ? t(`folio.receipt.taxNote.${key}`, { fee: folioMoney(fee), tax: folioMoney(tax) }) : null;
}

/** Phần tổng của phạm vi in, đúng thứ tự máy chủ trả; nhãn theo mã dòng. */
export function receiptTotals(totals: readonly FolioReceiptTotalDTO[], t: ReceiptTranslate): ReceiptTotalRow[] {
  return totals.map((x) => ({ key: x.key, label: t(`folio.receipt.total.${x.key}`), amount: folioMoney(x.amount), strong: x.strong }));
}

/** Dựng toàn bộ khung xem trước từ thân phiếu máy chủ trả. */
export function receiptPreview(body: FolioReceiptBodyDTO, t: ReceiptTranslate): ReceiptPreview {
  const refunds = body.sections.flatMap((s) => s.payments).filter((x) => x.refundAmount !== null && x.refundAmount !== undefined);
  return {
    subtitle: `${body.disclaimer} · ${t('folio.receipt.printedAt', { time: moment(body.printedAt) })}`,
    info: receiptInfo(body, t),
    services: serviceRows(body, t),
    showDiscount: body.sections.some((s) => s.lines.some((x) => x.totalDiscount > 0)),
    payments: paymentRows(body, t),
    refundColumn: refunds.length === 0 ? null : refunds.some((x) => x.isVoid) ? 'refundOrVoid' : 'refund',   // khoản bị huỷ không phải tiền trao cho khách
    totals: receiptTotals(body.totals, t),
    taxNote: receiptTaxNote(body.serviceFeeAmount, body.taxAmount, t),
  };
}
