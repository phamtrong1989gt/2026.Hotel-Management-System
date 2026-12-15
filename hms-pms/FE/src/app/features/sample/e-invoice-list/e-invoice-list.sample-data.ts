// e-invoice-list.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Hoá đơn điện tử: một danh sách + hộp Thêm hoá đơn» (EInvoice decisions #35). Hình dữ liệu = DTO thật của module;
// hai thứ máy chủ CHƯA trả: mã đặt phòng của từng dòng danh sách (`bookingReferences`) và các lần phát sinh dịch vụ của một bill (`lines`).
import { EINVOICE_STATUS as S, RELATION_TYPE } from '../../main/e-invoice/e-invoice.model';
import type { EInvoiceBillDTO, EInvoiceContextDTO, EInvoiceLineDTO, EInvoiceListItemDTO } from '../../main/e-invoice/e-invoice.model';

/** Một dòng danh sách hoá đơn = DTO thật + mã đặt phòng của các bill (+ bill đã chọn, khi hoá đơn được lập ngay trong bản mẫu). */
export type SampleInvoiceRow = EInvoiceListItemDTO & { bookingReferences: string[]; bills?: SampleBillRow[]; manualLines?: EInvoiceLineDTO[] };

/** Kiểu người mua theo NĐ 254/2026 Phụ lục điểm 4: cá nhân · đơn vị · người tiêu dùng (không cung cấp thông tin). */
export const BUYER_KIND = { Person: 0, Unit: 1, Consumer: 2 } as const;

/** Người mua của bản mẫu (dữ liệu giả). */
export interface SampleBuyer {
  kind: number;
  name: string;
  idCard: string;
  passport: string;
  nationality: number | null;
  foreigner: boolean;
  address: string;
  taxCode: string;
  email: string;
}

/** «Sổ đăng ký» giả cho nút «Tra cứu» theo mã số thuế. */
export const SAMPLE_COMPANIES: Record<string, { name: string; address: string } | undefined> = {
  '0101234567': { name: 'Công ty TNHH Thương mại và Dịch vụ Du lịch Hoàng Long Việt Nam', address: 'Số 25 đường Láng, Đống Đa, Hà Nội' },
  '0309876543': { name: 'Công ty CP Du lịch Biển Xanh', address: 'Số 8 Trần Phú, Nha Trang, Khánh Hoà' },
};

export const SAMPLE_NATIONALITIES = [{ id: 1, name: 'Hàn Quốc' }, { id: 2, name: 'Nhật Bản' }, { id: 3, name: 'Trung Quốc' }, { id: 4, name: 'Hoa Kỳ' }, { id: 5, name: 'Pháp' }];

const EMPTY_BUYER: SampleBuyer = { kind: BUYER_KIND.Person, name: '', idCard: '', passport: '', nationality: null, foreigner: false, address: '', taxCode: '', email: '' };

/** Người mua điền sẵn từ tên khách / đối tác: tên công ty ⇒ đơn vị; «Khách lẻ» ⇒ người tiêu dùng; còn lại ⇒ cá nhân. */
export function buyerOf(name: string, taxCode?: string | null): SampleBuyer {
  if (taxCode || /^(Công ty|Đối tác)/.test(name)) return { ...EMPTY_BUYER, kind: BUYER_KIND.Unit, name, taxCode: taxCode ?? '0101234567', address: 'Số 25 đường Láng, Đống Đa, Hà Nội', email: 'ketoan@vidu.vn' };
  if (name === 'Khách lẻ' || !name) return { ...EMPTY_BUYER, kind: BUYER_KIND.Consumer };
  return { ...EMPTY_BUYER, name, idCard: '001095000123', address: 'Số 12 phố Huế, Hai Bà Trưng, Hà Nội' };
}

const dayBefore = (iso: string, n: number): string => new Date(Date.parse(iso) - n * 86_400_000).toISOString().slice(0, 10);

/** Bill giả cho một hoá đơn có sẵn trong danh sách: mỗi mã đặt phòng một bill hai đêm, tổng đúng bằng tiền hoá đơn. */
export function billsOfInvoice(row: SampleInvoiceRow): SampleBillRow[] {
  if (row.bills) return row.bills;
  const count = row.bookingReferences.length;
  const share = Math.trunc(row.totalAmount / count);
  return row.bookingReferences.map((reference, i) => {
    const amount = i === count - 1 ? row.totalAmount - share * (count - 1) : share;
    const first = Math.trunc(amount / 2);
    const reservationId = 500 + row.id * 10 + i;
    return bill(reservationId, reservationId * 10, 1, reference, row.buyerName ?? '', row.invoiceDate, `${201 + ((row.id + i) % 9)}`,
      [[dayBefore(row.invoiceDate, 2), ROOM_NIGHT, 1, first], [dayBefore(row.invoiceDate, 1), ROOM_NIGHT, 1, amount - first]]);
  });
}

const DIGITS = ['không', 'một', 'hai', 'ba', 'bốn', 'năm', 'sáu', 'bảy', 'tám', 'chín'];

/** Đọc một nhóm ba chữ số; `full` = nhóm không đứng đầu (phải đọc cả «không trăm»). */
function readTriple(n: number, full: boolean): string {
  const hundred = Math.floor(n / 100);
  const ten = Math.floor(n / 10) % 10;
  const unit = n % 10;
  const words: string[] = [];
  if (hundred || full) words.push(DIGITS[hundred], 'trăm');
  if (ten > 1) words.push(DIGITS[ten], 'mươi');
  else if (ten === 1) words.push('mười');
  else if (unit && (hundred || full)) words.push('lẻ');
  if (unit) words.push(unit === 1 && ten > 1 ? 'mốt' : unit === 5 && ten > 0 ? 'lăm' : DIGITS[unit]);
  return words.join(' ');
}

/** Số tiền bằng chữ (dùng cho bản mẫu; màn thật lấy chuỗi máy chủ trả). */
export function moneyInWords(value: number): string {
  const groups: number[] = [];
  for (let rest = Math.abs(Math.round(value)); rest > 0; rest = Math.floor(rest / 1000)) groups.push(rest % 1000);
  if (!groups.length) return 'Không đồng';
  const units = ['', ' nghìn', ' triệu', ' tỷ'];
  const text = groups.map((g, i) => (g ? readTriple(g, i < groups.length - 1) + units[i] : '')).reverse().filter(Boolean).join(' ');
  const sentence = `${value < 0 ? 'âm ' : ''}${text} đồng chẵn`;
  return sentence.charAt(0).toUpperCase() + sentence.slice(1);
}

/** Một lần phát sinh dịch vụ trên một trang Folio. */
export interface SampleServiceLine {
  date: string;
  service: string;
  quantity: number;
  unitPrice: number;
  amount: number;
}

/** Một dòng của hộp chọn = một bill (trang Folio) + các dịch vụ trên trang đó. */
export type SampleBillRow = EInvoiceBillDTO & { id: string; lines: SampleServiceLine[] };

/** Các ca của bản mẫu (`?state=`). */
export const SAMPLE_CASES = ['default', 'empty', 'loading', 'error', 'warning', 'viewer', 'pick', 'pick-add', 'pick-many', 'pick-loading', 'pick-empty', 'pick-error', 'detail-new', 'detail-draft', 'detail-adjust', 'detail-unit', 'detail-issued'] as const;
export type SampleCase = (typeof SAMPLE_CASES)[number];
export const caseOf = (raw: string | null): SampleCase => (SAMPLE_CASES.includes(raw as SampleCase) ? (raw as SampleCase) : 'default');

/** Ngữ cảnh màn giả: bộ chuyển đổi hai bước, đủ khả năng. */
export const SAMPLE_CONTEXT: EInvoiceContextDTO = {
  systemDate: '2026-12-15',
  maxLinesPerInvoice: 100,
  maxOrdersPerInvoice: 20,
  lateInvoiceWarnDays: 1,
  maxIssueAttempts: 5,
  hasActiveConfig: true,
  providerConfigId: 1,
  providerCode: 'SIMULATOR',
  isTestEnvironment: false,
  hasAdapter: true,
  isOneStep: false,
  supportsPreviewDraft: true,
  supportsQuery: true,
  supportsCancel: true,
  supportsAdjust: true,
  supportsReplace: true,
  warnings: [],
};

export const SAMPLE_WARNING = 'Cấu hình nhà cung cấp đang ở chế độ Thử: hoá đơn phát hành lúc này đi vào môi trường thử của nhà cung cấp, không phải hoá đơn thật';

type InvoiceSeed = Partial<SampleInvoiceRow> & Pick<SampleInvoiceRow, 'status' | 'buyerName' | 'totalAmount' | 'invoiceDate' | 'bookingReferences'>;

/** Một hoá đơn giả; trường không nêu lấy giá trị của một nháp thường. */
function invoice(id: number, seed: InvoiceSeed): SampleInvoiceRow {
  return {
    id,
    displayNumber: seed.invoiceNumber ?? `Nháp số ${id}`,
    invoiceType: 0,
    buyerTaxCode: null,
    orderCount: seed.bookingReferences.length,
    billCount: seed.bookingReferences.length,
    lineCount: 3,
    legalInvoiceDate: null,
    invoiceNumber: null,
    seriesSymbol: null,
    lookupCode: null,
    relatedInvoiceId: null,
    relationType: null,
    relationText: null,
    needsRecheck: false,
    issueAttemptCount: 0,
    issueUnknownResult: false,
    lastError: null,
    providerEnvironment: null,
    completedDate: seed.invoiceDate,
    isLate: false,
    createdDate: seed.invoiceDate,
    createdUser: 1,
    createdUserName: 'Nguyễn Thu Hà',
    stamp: seed.invoiceDate,
    ...seed,
  };
}

/** Phần chung của hoá đơn đã phát hành. */
const issued = (no: string, date: string, code: string) => ({ invoiceNumber: no, seriesSymbol: 'C26TAA', legalInvoiceDate: date, lookupCode: code, providerEnvironment: 1, issueAttemptCount: 1 });

/** Danh sách hoá đơn giả, mới nhất trước — đủ mọi trạng thái. */
export function sampleInvoices(): SampleInvoiceRow[] {
  return [
    invoice(14, { status: S.Draft, buyerName: 'Nguyễn Văn Minh', totalAmount: 1_300_000, invoiceDate: '2026-12-15', bookingReferences: ['BK-2026-00006'] }),
    invoice(13, { status: S.Draft, buyerName: 'Công ty TNHH Thương mại và Dịch vụ Du lịch Hoàng Long Việt Nam', buyerTaxCode: '0101234567', totalAmount: 8_450_000, invoiceDate: '2026-12-14', bookingReferences: ['BK-2026-00008', 'BK-2026-00009'], needsRecheck: true }),
    invoice(12, { status: S.Draft, buyerName: 'Trần Thị Bích Ngọc', totalAmount: -200_000, invoiceDate: '2026-12-14', bookingReferences: ['BK-2026-00002'], relationType: RELATION_TYPE.Adjustment, relatedInvoiceId: 4, relationText: 'Điều chỉnh cho 00000001' }),
    invoice(11, { status: S.Draft, buyerName: 'Lê Hoàng Cường', totalAmount: 2_150_000, invoiceDate: '2026-12-13', bookingReferences: ['BK-2026-00013'] }),
    invoice(10, { status: S.Signed, buyerName: 'Công ty CP Du lịch Biển Xanh', buyerTaxCode: '0309876543', totalAmount: 5_600_000, invoiceDate: '2026-12-12', bookingReferences: ['BK-2026-00007'] }),
    invoice(9, { status: S.Signed, buyerName: 'Phạm Minh Dũng', totalAmount: 1_980_000, invoiceDate: '2026-12-12', bookingReferences: ['BK-2026-00005'], issueAttemptCount: 2, issueUnknownResult: true, lastError: 'Quá 60 giây chưa nhận được phản hồi của nhà cung cấp' }),
    invoice(8, { status: S.Issued, buyerName: 'Hoàng Thu Hà', totalAmount: 3_200_000, invoiceDate: '2026-12-11', bookingReferences: ['BK-2026-00004'], ...issued('00000006', '2026-12-11', 'A7F3K9Q2') }),
    invoice(7, { status: S.Issued, buyerName: 'Đối tác Agoda', buyerTaxCode: '0312345678', totalAmount: 12_400_000, invoiceDate: '2026-12-10', bookingReferences: ['BK-2026-00014', 'BK-2026-00015', 'BK-2026-00016'], ...issued('00000005', '2026-12-10', 'M2D8P4W1') }),
    invoice(6, { status: S.Adjusted, buyerName: 'Vũ Đức Long', totalAmount: 2_750_000, invoiceDate: '2026-12-08', bookingReferences: ['BK-2026-00003'], relationText: 'Đã điều chỉnh bởi 00000007', ...issued('00000004', '2026-12-08', 'Q5N1B6C3') }),
    invoice(5, { status: S.Replaced, buyerName: 'Đỗ Mai Phương', totalAmount: 1_450_000, invoiceDate: '2026-12-07', bookingReferences: ['BK-2026-00001'], relationText: 'Đã thay thế bởi 00000008', ...issued('00000003', '2026-12-07', 'Z9X4V2T8') }),
    invoice(4, { status: S.Issued, buyerName: 'Trần Thị Bích Ngọc', totalAmount: 4_100_000, invoiceDate: '2026-12-05', bookingReferences: ['BK-2026-00002'], ...issued('00000001', '2026-12-05', 'K3H7J2L9') }),
    invoice(3, { status: S.Cancelled, buyerName: 'Công ty CP Du lịch Biển Xanh', totalAmount: 900_000, invoiceDate: '2026-12-04', bookingReferences: ['BK-2026-00007'], ...issued('00000002', '2026-12-04', 'R8S5D1F6') }),
    invoice(2, { status: S.Issued, buyerName: 'Đặng Quốc Bảo', totalAmount: 760_000, invoiceDate: '2026-12-02', bookingReferences: ['BK-2026-00010'], ...issued('00000007', '2026-12-02', 'G4W7E2Y5') }),
    invoice(1, { status: S.Issued, buyerName: 'Lý Thị Mai Phương', totalAmount: 2_300_000, invoiceDate: '2026-12-01', bookingReferences: ['BK-2026-00017'], ...issued('00000008', '2026-12-01', 'U6I3O8P1') }),
  ];
}

type LineSeed = [date: string, service: string, quantity: number, unitPrice: number];

const ROOM_NIGHT = 'Tiền phòng theo ngày';
/** Dữ liệu giả: mọi dịch vụ chịu 8% (`taxRateType` 2). */
const TAX_PERCENT = 8;
const TAX_TYPE_8 = 2;

const dayText = (iso: string): string => `${iso.slice(8, 10)}/${iso.slice(5, 7)}/${iso.slice(0, 4)}`;
const nextDay = (iso: string): string => new Date(Date.parse(iso) + 86_400_000).toISOString().slice(0, 10);

/**
 * Dòng hoá đơn của các bill đã chọn. `groupRoom`: các đêm LIỀN NHAU của một phòng, cùng giá thành MỘT dòng «Tiền phòng … từ ngày … đến ngày …» (ngày cuối = ngày trả phòng);
 * đổi giá hoặc đứt đêm thì sang dòng khác. Dịch vụ khác giữ mỗi lần phát sinh một dòng. Đơn giá / tiền thuế chia ngược từ giá đã gồm thuế, như máy chủ.
 */
export function sampleInvoiceLines(bills: readonly SampleBillRow[], groupRoom: boolean): EInvoiceLineDTO[] {
  const lines: EInvoiceLineDTO[] = [];
  const add = (description: string, unit: string, quantity: number, amount: number, sourceCount: number): void => {
    const beforeTax = Math.round(amount / (1 + TAX_PERCENT / 100));
    lines.push({
      lineNo: lines.length + 1, description, unit, quantity, unitPrice: Math.round((beforeTax / quantity) * 100) / 100,
      amountBeforeTax: beforeTax, taxRateType: TAX_TYPE_8, taxAmount: amount - beforeTax, isDiscountLine: false, sourceCount,
    });
  };
  for (const b of bills) {
    const roomText = b.folioReservationRoomId === null ? '' : ` - Phòng ${b.folioName}`;
    const rooms = groupRoom ? b.lines.filter((l) => l.service === ROOM_NIGHT).sort((x, y) => x.date.localeCompare(y.date)) : [];
    for (let start = 0; start < rooms.length;) {
      let end = start;
      while (end + 1 < rooms.length && rooms[end + 1].unitPrice === rooms[start].unitPrice && rooms[end + 1].date === nextDay(rooms[end].date)) end++;
      const nights = rooms.slice(start, end + 1);
      // Chia thuế từng đêm rồi cộng (như máy chủ khi gộp) để tổng khớp số đã ghi ở Folio.
      const before = nights.reduce((sum, n) => sum + Math.round(n.amount / (1 + TAX_PERCENT / 100)), 0);
      const amount = nights.reduce((sum, n) => sum + n.amount, 0);
      lines.push({
        lineNo: lines.length + 1, description: `Tiền phòng ${b.folioName} từ ngày ${dayText(rooms[start].date)} đến ngày ${dayText(nextDay(rooms[end].date))}`, unit: 'đêm',
        quantity: nights.length, unitPrice: Math.round((before / nights.length) * 100) / 100, amountBeforeTax: before, taxRateType: TAX_TYPE_8, taxAmount: amount - before,
        isDiscountLine: false, sourceCount: nights.length,
      });
      start = end + 1;
    }
    for (const l of b.lines) {
      if (groupRoom && l.service === ROOM_NIGHT) continue;
      add(`${l.service}${roomText} - ${dayText(l.date)}`, l.service === ROOM_NIGHT ? 'đêm' : 'lần', l.quantity, l.amount, 0);
    }
  }
  return lines;
}

/** Một bill giả; tổng tiền và số dịch vụ suy từ các dòng. `blocked` = câu vướng (bill không dùng được). */
function bill(reservationId: number, folioReservationRoomId: number | null, page: number, bookingReference: string, partnerName: string, completedDate: string, folioName: string,
  seeds: LineSeed[], extra: { blocked?: string; inDraft?: string } = {}): SampleBillRow {
  const lines = seeds.map(([date, service, quantity, unitPrice]) => ({ date, service, quantity, unitPrice, amount: quantity * unitPrice }));
  return {
    id: `${reservationId}:${folioReservationRoomId ?? 0}:${page}`,
    reservationId, folioReservationRoomId, page, bookingReference, partnerName, completedDate, folioName,
    revenueCount: lines.length,
    revenueTotal: lines.reduce((sum, line) => sum + line.amount, 0),
    hasGuestInfo: true,
    revenuePageCount: 1,
    isEligible: !extra.blocked,
    issues: [],
    eligibilityText: extra.blocked ?? 'Dùng được',
    inDraftIds: [],
    inDraftText: extra.inDraft ?? null,
    hasAdjustmentTransaction: false,
    isLocked: false,
    lines,
  };
}

/** Dữ liệu phát sinh dịch vụ chưa nằm trong hoá đơn (cùng vài dòng không dùng được để thấy cách hiện). */
export function sampleBills(): SampleBillRow[] {
  return [
    bill(21, 211, 1, 'BK-2026-00021', 'Nguyễn Văn Minh', '2026-12-15', '402', [['2026-12-14', 'Tiền phòng theo ngày', 1, 1_200_000], ['2026-12-15', 'Ăn sáng', 2, 100_000]]),
    bill(22, 221, 1, 'BK-2026-00022', 'Khách lẻ', '2026-12-14', '305', [['2026-12-12', 'Tiền phòng theo ngày', 1, 900_000], ['2026-12-13', 'Tiền phòng theo ngày', 1, 900_000], ['2026-12-13', 'Nước suối minibar', 3, 20_000], ['2026-12-14', 'Giặt là', 1, 150_000]]),
    bill(22, null, 1, 'BK-2026-00022', 'Khách lẻ', '2026-12-14', 'Sổ quỹ chung', [['2026-12-14', 'Đưa đón sân bay', 1, 350_000]]),
    bill(23, 231, 1, 'BK-2026-00023', 'Công ty TNHH Thương mại và Dịch vụ Du lịch Hoàng Long Việt Nam', '2026-12-13', '201', [['2026-12-11', 'Tiền phòng theo ngày', 1, 1_500_000], ['2026-12-12', 'Tiền phòng theo ngày', 1, 1_500_000]]),
    bill(23, 232, 1, 'BK-2026-00023', 'Công ty TNHH Thương mại và Dịch vụ Du lịch Hoàng Long Việt Nam', '2026-12-13', '202', [['2026-12-12', 'Tiền phòng theo ngày', 1, 1_500_000], ['2026-12-13', 'Ăn sáng', 2, 100_000]]),
    bill(24, 241, 1, 'BK-2026-00024', 'Trần Thị Bích Ngọc', '2026-12-12', '501', [['2026-12-11', 'Tiền phòng theo ngày', 1, 2_000_000]], { inDraft: 'Có trong Nháp số 11' }),
    bill(24, 241, 2, 'BK-2026-00024', 'Trần Thị Bích Ngọc', '2026-12-12', '501', [['2026-12-12', 'Ăn tối tại nhà hàng', 1, 620_000], ['2026-12-12', 'Đồ uống', 4, 45_000]]),
    bill(25, 251, 1, 'BK-2026-00025', 'Đối tác Agoda', '2026-12-10', '103', [['2026-12-09', 'Tiền phòng theo ngày', 1, 850_000]], { blocked: 'Đã nằm trong hoá đơn 00000005' }),
    bill(26, 261, 1, 'BK-2026-00026', 'Đặng Quốc Bảo', '2026-12-09', '104', [['2026-12-09', 'Tiền phòng theo giờ', 1, 0]], { blocked: 'Không có tiền dịch vụ' }),
    // Ví dụ của dev cho «Gom tiền phòng»: phòng P201 ở 01/12 – 05/12, bốn đêm × 1.200.000.
    bill(20, 201, 1, 'BK-2026-00020', 'Nguyễn Hoàng Nam', '2026-12-05', 'P201', [['2026-12-01', ROOM_NIGHT, 1, 1_200_000], ['2026-12-02', ROOM_NIGHT, 1, 1_200_000], ['2026-12-03', ROOM_NIGHT, 1, 1_200_000], ['2026-12-04', ROOM_NIGHT, 1, 1_200_000], ['2026-12-04', 'Nước suối minibar', 2, 20_000]]),
    bill(27, 271, 1, 'BK-2026-00027', 'Vũ Đức Long', '2026-12-05', '306', [['2026-12-04', 'Tiền phòng theo ngày', 1, 1_100_000], ['2026-12-05', 'Phụ thu trả phòng muộn', 1, 300_000]]),
    bill(28, null, 1, 'BK-2026-00028', 'Công ty CP Du lịch Biển Xanh', '2026-12-01', 'Sổ quỹ chung', [['2026-12-01', 'Thuê phòng họp', 1, 2_500_000], ['2026-12-01', 'Tiệc trà', 20, 60_000]]),
    bill(29, 291, 1, 'BK-2026-00029', 'Lý Thị Mai Phương', '2026-11-28', '401', [['2026-11-27', 'Tiền phòng theo ngày', 1, 1_350_000]]),
  ];
}

/** Ca nhiều dữ liệu: lặp các bill mẫu sang đơn khác, để thấy phân trang và «Chọn tất cả». */
export function manySampleBills(): SampleBillRow[] {
  const base = sampleBills();
  return Array.from({ length: 11 }, (_, copy) => base.map((b) => {
    const reservationId = b.reservationId + copy * 100;
    return { ...b, id: `${reservationId}:${b.folioReservationRoomId ?? 0}:${b.page}`, reservationId, bookingReference: `BK-2026-${String(reservationId).padStart(5, '0')}` };
  })).flat();
}
