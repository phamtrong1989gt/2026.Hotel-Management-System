// folio.split.util.ts — luật thuần của hộp «Chia cho các phòng» (F-08-05 R-08-05-27…36): phiếu nào chia được, các nơi nhận, số điền sẵn và thân lệnh `SplitPayment`.
import type { FolioCardDTO, FolioPostContextDTO, FolioTransactionDTO, SplitPaymentPayload } from './folio.model';

/** Một nơi nhận trong hộp: bill (Folio, trang), số còn nợ lúc mở và số tiền người dùng chia vào. */
export interface FolioSplitLine {
  folioKey: number;
  page: number;
  card: FolioCardDTO;
  debt: number;
  amount: number | null;
  /** Phần Ở LẠI bill đang giữ phiếu, chỉ đổi phòng được tính (R-08-05-38). */
  useRoomKey?: number;
}

/** Khoá ổn định của một nơi nhận: (Folio, trang, phòng tính) — KHÔNG theo chỉ số, nên ô «Chia vào» đi theo đúng bill khi danh sách dựng lại (dev 2026-12-24, S4). */
export function splitLineKey(line: Pick<FolioSplitLine, 'folioKey' | 'page' | 'useRoomKey'>): string {
  return `${line.folioKey}|${line.page}|${line.useRoomKey ?? 0}`;
}

/** Hàm `[trackBy]` của bảng nơi nhận. */
export const trackSplitLine = (_index: number, line: FolioSplitLine): string => splitLineKey(line);

/** Tổng đã chia, số còn ở lại bill cũ và lỗi của cả hộp (`none` = chưa chia gì, `over` = vượt số tiền phiếu, `invalid` = có ô âm / lẻ đồng). */
export interface FolioSplitSummary {
  moved: number;
  remain: number;
  count: number;
  issue: 'none' | 'over' | 'invalid' | null;
}

/** Chia được: phiếu Thanh toán / Đặt cọc còn hiệu lực (không huỷ, không phải dòng điều chỉnh / đối ứng). Máy chủ kiểm lại đủ điều kiện. */
export function canSplit(row: Pick<FolioTransactionDTO, 'nature' | 'paymentKind' | 'total' | 'page' | 'isCancelled' | 'referentType' | 'postMode'>): boolean {
  return row.nature === 1 && (row.paymentKind ?? 0) <= 1 && row.total < 0 && !row.isCancelled && row.page !== 100
    && (row.referentType === null || row.referentType === undefined || row.referentType === 3) && row.postMode !== 1;
}

/**
 * Nơi nhận của phiếu: mọi bill CÒN NỢ của Folio đang mở (trừ bill đang giữ phiếu), thêm Folio đang mở chưa nợ gì (trang 1) để vẫn gán trước được; thêm dòng
 * «ở lại bill này, tính cho phòng X» cho phòng còn thiếu mà tiền dịch vụ không nằm ở bill Folio riêng của phòng (R-08-05-38): ở sổ quỹ chung là mọi phòng, ở Folio
 * phòng chỉ chính phòng đó. Phòng phiếu đang tính cho (`source.attributedTo`) không có dòng — phần ở lại vốn đã tính cho phòng đó.
 * Nơi còn nợ đứng trước. Số điền sẵn: lấy dần số tiền phiếu cho từng nơi còn nợ.
 */
export function splitLines(ctx: Pick<FolioPostContextDTO, 'rooms' | 'bills'>, source: { folioKey: number; page: number; attributedTo?: number | null }, amount: number): FolioSplitLine[] {
  const lines: FolioSplitLine[] = [];
  for (const card of ctx.rooms) {
    if (card.isClosed) continue;
    const here = (page: number) => card.folioKey === source.folioKey && page === source.page;
    const owing = ctx.bills.filter((b) => (b.folioReservationRoomId ?? 0) === card.folioKey && b.balance > 0 && !here(b.page));
    if (owing.length > 0) {
      for (const bill of owing) lines.push({ folioKey: card.folioKey, page: bill.page, card, debt: bill.balance, amount: null });
    } else if (card.folioKey !== source.folioKey && !here(1)) {
      lines.push({ folioKey: card.folioKey, page: 1, card, debt: 0, amount: null });
    }
  }

  for (const card of ctx.rooms) {
    if (card.folioKey === 0 || card.folioKey === source.attributedTo || (source.folioKey !== 0 && card.folioKey !== source.folioKey)) continue;
    const ownDebt = ctx.bills
      .filter((b) => (b.folioReservationRoomId ?? 0) === card.folioKey && b.balance > 0 && !(card.folioKey === source.folioKey && b.page === source.page))
      .reduce((sum, b) => sum + b.balance, 0);
    const due = Math.max(0, (card.roomDue ?? 0) - ownDebt);
    if (due > 0) lines.push({ folioKey: source.folioKey, page: source.page, card, debt: due, amount: null, useRoomKey: card.folioKey });
  }

  lines.sort((a, b) => Number(b.debt > 0) - Number(a.debt > 0));
  let left = amount;
  for (const line of lines) {
    const take = Math.min(line.debt, left);
    if (take > 0) {
      line.amount = take;
      left -= take;
    }
  }

  return lines;
}

/** Cộng các ô đã nhập và so với số tiền phiếu. */
export function splitSummary(lines: readonly Pick<FolioSplitLine, 'amount'>[], amount: number): FolioSplitSummary {
  const typed = lines.map((l) => l.amount ?? 0).filter((v) => v !== 0);
  const moved = typed.reduce((sum, v) => sum + v, 0);
  const invalid = typed.some((v) => v < 0 || !Number.isInteger(v));
  const issue = invalid ? 'invalid' : typed.length === 0 ? 'none' : moved > amount ? 'over' : null;
  return { moved, remain: amount - moved, count: typed.length, issue };
}

/** Thân lệnh: chỉ các ô có tiền; kèm Folio / trang của phiếu lúc mở để máy chủ báo khi đã đổi. */
export function buildSplitPayload(
  row: Pick<FolioTransactionDTO, 'id' | 'folioReservationRoomId' | 'page'>, lines: readonly FolioSplitLine[], reservationId: number, expectedDate: string | null, requestId: string,
): SplitPaymentPayload {
  return {
    reservationId, transactionId: row.id,
    parts: lines.filter((l) => (l.amount ?? 0) > 0).map((l) => ({ folioKey: l.folioKey, page: l.page, amount: l.amount as number, ...(l.useRoomKey ? { useRoomKey: l.useRoomKey } : {}) })),
    expectedFolioKey: row.folioReservationRoomId ?? 0, expectedPage: row.page, expectedDate, requestId,
  };
}
