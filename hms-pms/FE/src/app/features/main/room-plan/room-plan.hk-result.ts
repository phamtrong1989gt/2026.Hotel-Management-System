// room-plan.hk-result.ts — MỘT lượt «Kết quả lô buồng phòng» (F-05-03 M3 / M4): mở hộp kết quả, giữ bảng, gửi «Thử lại dòng lỗi» (BatchRetry) và «Tiếp tục» (BatchResume).
// LỆNH GHI KHÔNG SỐNG THEO HỘP (R-05-03-19, UI-05-03-21): đóng hộp lúc đang gửi thì lệnh vẫn chạy, sơ đồ vẫn nhận kết quả, RequestId vẫn khép (lessons #22), người dùng được báo.
// Khách sạn / tài khoản đã khác lúc gửi lô ⇒ phản hồi chỉ khép mã, không đụng màn, không mở hộp (lessons #25, A-145).
// Lệnh gửi lại bị phát lại (ERR-DUP) mà còn phòng lỗi ⇒ chỉ BÁO lần trước đã chạy (mã đã khép, bấm nữa là lệnh mới); không tự gửi.
// Máy chủ báo mã đã dùng cho nội dung khác (REQUEST_ID_CONFLICT, không ghi gì) ⇒ báo lỗi RÕ (không xanh, không «chưa rõ kết quả»), mã khép, lần bấm sau dùng mã MỚI (`settleBatch`, cùng luật hộp lô màn Buồng phòng).

import { BatchConfirmDialogComponent } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import type { BatchConfirmData, BatchConfirmResult } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { AsyncSubject, Observable, catchError, finalize, map, of, switchMap, take, throwError } from 'rxjs';
import { RequestIntent } from '../../shared/request-intent.util';
import type { HousekeepingBatchResultDTO, HousekeepingBatchRowCommand, HousekeepingContextDTO } from '../housekeeping/housekeeping.model';
import { readBatchOutcome, showDate, toDateOnly } from '../housekeeping/housekeeping.util';
import type { BatchOutcomeKind } from '../housekeeping/housekeeping.util';
import { finishedItems, refusalText, rowCommandsOf, rowsOfBatch, stoppedDateOf, withCodes } from './room-plan-hk-api.util';
import type { HkBatchRefusal } from './room-plan-hk-api.util';
import type { RoomPlanHost } from './room-plan.host';
import { hkrCounts, hkrLeft, hkrVerdict } from './parts/hkr-view.util';
import { RoomPlanHkResultComponent } from './parts/room-plan-hk-result.component';
import type { RoomPlanHkResultData } from './parts/room-plan-hk-result.component';
import { mergeHousekeepingResults, ownerOf, sameOwner, type HkOwner, type HkRowResult } from './parts/room-plan-hk.util';

/** Thời gian hiện thông báo kết quả của lệnh chạy xong sau khi hộp đã đóng (ms; lỗi thì giữ tới khi tắt). */
export const HK_REPORT_MS = 8000;

/** Số mã phòng chưa đổi tối đa kể trong thông báo đó. */
const REPORT_ROOMS_MAX = 20;

/** Kho mã chờ chỉ trong bộ nhớ trang (không ghi trình duyệt). */
export const NO_STORAGE = { getItem: () => null, setItem: () => undefined, removeItem: () => undefined };

/** Một lô đã chạy xong (hoặc dừng) cần cho xem kết quả. */
export interface RoomPlanHkRun {
  /** Khách sạn + tài khoản lúc GỬI lô. */
  owner: HkOwner;
  target: number;
  rows: HkRowResult[];
  /** RequestId gốc của lô. */
  root: string;
  /** Ngày mong đợi của phần đang dừng (ERR-DAY); null khi lô không dừng. */
  stoppedDate: string | null;
}

/** Việc của trang mà lượt kết quả cần. */
export interface RoomPlanHkResultPorts {
  readonly host: RoomPlanHost;
  /** Tên buồng phòng đã dịch. */
  name(hk: number): string;
  /** Phản ánh kết quả lên dữ liệu đang hiện. */
  apply(rows: readonly HkRowResult[]): void;
  /** Khoá thanh lô trong lúc một lệnh gửi lại đang bay; trả hàm mở khoá. */
  lock(total: number): () => void;
  /** Đọc lại sơ đồ (ngầm); `after` chạy khi lượt đọc về và chưa có lô mới. */
  reload(after?: () => void): void;
  /** Ngày hệ thống đã đổi ⇒ đọc lại ngữ cảnh để lô sau gửi đúng ngày. */
  dayChanged(): void;
}

/** Mã từ chối mà bảng đang hiện có thể đã cũ (lô đổi ở nơi khác) ⇒ đọc lại bằng GetBatch; lỗi chung cũng vậy vì không biết đã ghi tới đâu. */
const REREAD_KINDS: readonly BatchOutcomeKind[] = ['stateInvalid', 'running', 'incomplete', 'error'];

/**
 * Hàm làm gì: ý định THEO NỘI DUNG — gửi lại đúng nội dung cũ thì giữ mã (lessons #22); nội dung khác là ý định khác, mã khác.
 * Máy chủ chỉ so ĐÍCH + TẬP PHÒNG của mã đã dùng (REQUEST_ID_CONFLICT) và KHÔNG so ngày / giá trị mong đợi, nên mã còn chờ không được mang sang nội dung khác.
 * @param held các ý định đang giữ; @param content dấu nội dung. @returns ý định của nội dung đó. Tác dụng phụ: có thể thêm vào `held`.
 */
export function intentFor(held: Map<string, RequestIntent>, content: string): RequestIntent {
  const known = held.get(content);
  if (known) return known;
  const intent = new RequestIntent(NO_STORAGE, null);
  held.set(content, intent);
  return intent;
}

/**
 * Khép / trả ý định theo phản hồi (CHUNG cho lô đầu, «Thử lại», «Tiếp tục»): đã NHẬN bảng kết quả (kể cả lô dừng vì đổi ngày — phần còn lại đi bằng «Tiếp tục») hoặc máy chủ báo mã đã dùng cho nội dung khác ⇒ khép (lần gửi sau là MÃ MỚI — lessons #22);
 * máy chủ từ chối kiểu khác ⇒ trả lần gửi (mã giữ nguyên, chưa ghi gì dưới mã đó); mất phản hồi ⇒ giữ mã.
 * @param intent ý định của nội dung; @param requestId mã vừa gửi; @param res phong bì. @returns loại kết cục. Tác dụng phụ: khép / trả lần chờ của `intent`.
 */
export function settleBatch(intent: RequestIntent, requestId: string, res: unknown): BatchOutcomeKind {
  const kind = readBatchOutcome(res);
  if (closesIntent(kind)) intent.settle(requestId);
  else if ((res as { status?: unknown } | null)?.status === false) intent.reject(requestId);
  return kind;
}

/** Kết cục có bảng kết quả để vẽ không (xong · trả kết quả cũ · dừng vì đổi ngày). */
export function hasBatchRows(kind: BatchOutcomeKind): boolean {
  return kind === 'ok' || kind === 'duplicate' || kind === 'stoppedByDay';
}

/**
 * Kết cục có KHÉP ý định không: đã nhận bảng, hoặc REQUEST_ID_CONFLICT (máy chủ không ghi gì nhưng mã đã gắn với nội dung khác ⇒ trả lần gửi rồi bấm lại sẽ gửi LẠI đúng mã đó và bị từ chối mãi).
 * @param kind loại kết cục. @returns khép hay không.
 */
export function closesIntent(kind: BatchOutcomeKind): boolean {
  return hasBatchRows(kind) || kind === 'conflict';
}

/** Khoá câu báo «mã yêu cầu đã dùng cho nội dung khác» của sơ đồ (không bảo «đóng hộp»: đóng hộp kết quả là mất nút «Thử lại» / «Tiếp tục»). */
export const HK_CONFLICT_KEY = 'room-plan.hk.requestIdConflict';

/**
 * Câu báo của một lệnh lô bị máy chủ từ chối (không có bảng): mã đã dùng cho nội dung khác ⇒ câu riêng của sơ đồ (lỗi RÕ, chưa ghi gì — không phải «chưa nhận được kết quả»); còn lại giữ câu của máy chủ.
 * @param kind loại kết cục; @param serverMessage câu máy chủ ('' khi không có); @param translate dịch theo khoá. @returns câu để báo ('' ⇒ nơi gọi dùng câu chung).
 */
export function batchRefusalMessage(kind: BatchOutcomeKind, serverMessage: string, translate: (key: string) => string): string {
  return kind === 'conflict' ? translate(HK_CONFLICT_KEY) : serverMessage;
}

/**
 * Hàm làm gì: hộp xác nhận lô của lõi; khách sạn / tài khoản đổi trong lúc đang hỏi ⇒ đóng hộp, coi như không đồng ý.
 * @param h trang; @param data nội dung hỏi; @param stale đã khác khách sạn / tài khoản chưa.
 * @returns true khi người dùng đồng ý và vẫn đúng chủ. Tác dụng phụ: mở hộp.
 */
export function askBatchConfirm(h: RoomPlanHost, data: BatchConfirmData, stale: () => boolean): Observable<boolean> {
  const ref = h.dialog.open(BatchConfirmDialogComponent, { data, panelClass: 'dialog-md', autoFocus: false, disableClose: true });
  const watch = h.roleContext.changed$.subscribe(() => { if (stale()) ref.close(); });
  // Gỡ theo CHÍNH hộp hỏi, không theo người đang chờ trả lời: hộp kết quả bị đóng trước thì vẫn phải đóng được hộp hỏi.
  ref.afterClosed().pipe(take(1)).subscribe(() => watch.unsubscribe());
  return ref.afterClosed().pipe(take(1), map((res?: BatchConfirmResult) => !!res?.confirmed && !stale()));
}

/**
 * Hàm làm gì: mở hộp kết quả của một lô và nối «Thử lại» / «Tiếp tục». Mã yêu cầu của hai việc này là của RIÊNG lô này (mã còn chờ của lô khác không được dùng lại — lessons #22).
 * @param ports việc của trang; @param run lô vừa chạy. Tác dụng phụ: mở hộp; nút của hộp ghi buồng phòng.
 */
export function openRoomPlanHkResult(ports: RoomPlanHkResultPorts, run: RoomPlanHkRun): void {
  const h = ports.host;
  const retryIntents = new Map<string, RequestIntent>();
  const resumeIntents = new Map<string, RequestIntent>();
  let rows = run.rows;
  let stoppedDate = run.stoppedDate;
  let boxOpen = true;
  const t = (key: string, params?: Record<string, unknown>): string => h.translate.instant(key, params);
  const stale = (): boolean => !sameOwner(run.owner, ownerOf(h.roleContext));
  const rowOf = (id: number): HkRowResult | undefined => rows.find((r) => r.roomId === id);
  const fingerprint = (items: readonly HousekeepingBatchRowCommand[]): string => items.map((x) => `${x.batchId}.${x.itemNo}:${x.expectedHousekeepingStatus}`).join(',');

  /** Gộp một bảng máy chủ trả vào bảng đang hiện và phản ánh lên sơ đồ. «Trước đó» = giá trị đang hiện trước lần này; dòng đã xử lý từ trước giữ nguyên. */
  const accept = (result: HousekeepingBatchResultDTO, ids?: number[]): HkRowResult[] => {
    const before = (id: number): number | undefined => { const row = rowOf(id); return row?.outcome === 'done' ? row.from : row?.to; };
    const next = withCodes(rowsOfBatch(result, run.target, before, ids), (id) => rowOf(id)?.code);
    rows = mergeHousekeepingResults(rows, next);
    stoppedDate = stoppedDateOf(result) ?? stoppedDate;
    if (!h.destroyed && !stale()) ports.apply(next);
    return next;
  };

  /** Đọc lại cả bảng của lô (GetBatch); đọc không được hoặc đã đổi khách sạn ⇒ giữ bảng đang hiện. */
  const reread = (): Observable<HkRowResult[] | undefined> => h.housekeeping.getBatch(run.root).pipe(
    map((res) => {
      const result = h.adapter.payload<HousekeepingBatchResultDTO>(res);
      if (!h.adapter.mutation(res).ok || !result || stale()) return undefined;
      accept(finishedItems(result));
      return rows;
    }),
    catchError(() => of(undefined)),
  );

  /** Lệnh gửi lại không thành: (đọc lại bảng khi cần rồi) ném câu máy chủ kèm bảng mới. Còn phải đọc bảng thì báo NGAY — lượt đọc chậm / treo không được giữ câu báo (xong, hộp hoặc `send` báo lại). */
  const failed = (serverMessage: string, withReread: boolean, action: 'retry' | 'resume'): Observable<never> => {
    if (withReread && !stale()) h.gSnack.error({ title: serverMessage || t(`room-plan.hk.result.${action}Failed`) });
    return (withReread ? reread() : of(undefined)).pipe(
      switchMap((fresh) => throwError((): HkBatchRefusal => ({ serverMessage, rows: fresh }))),
    );
  };

  /** Hộp đã đóng lúc lệnh còn chạy ⇒ báo kết quả bằng thông báo: câu kết luận + các phòng chưa đổi. */
  const report = (): void => {
    const verdict = hkrVerdict(hkrCounts(rows), '', ports.name(run.target));
    const left = hkrLeft(rows);
    const kind = verdict.tone === 'success' ? 'success' : verdict.tone === 'error' ? 'error' : 'warn';
    const codes = `${left.slice(0, REPORT_ROOMS_MAX).join(', ')}${left.length > REPORT_ROOMS_MAX ? '…' : ''}`;
    h.gSnack[kind]({
      title: t(verdict.title.key, verdict.title.params),
      ...(left.length ? { description: t('room-plan.hk.result.leftRooms', { rooms: codes }) } : {}),
      ...(kind === 'error' ? {} : { duration: HK_REPORT_MS }),
    });
  };

  /** Gửi một lệnh ghi NGAY và giữ nó sống độc lập với hộp: hộp chỉ nghe kết quả, đóng hộp không huỷ lời gọi. `action` chọn câu của «Thử lại» / «Tiếp tục». */
  const send = (command$: Observable<unknown>, ids: number[], intent: RequestIntent, requestId: string, action: 'retry' | 'resume'): Observable<HkRowResult[]> => {
    const out = new AsyncSubject<HkRowResult[]>();
    let replayed = false;
    const unlock = ports.lock(ids.length);
    command$.pipe(
      catchError(() => failed('', true, action)),   // mất phản hồi: không biết máy chủ đã ghi chưa
      switchMap((res: unknown) => {
        const kind = settleBatch(intent, requestId, res);
        if ((kind === 'stoppedByDay' || kind === 'dayChanged') && !h.destroyed && !stale()) ports.dayChanged();
        const result = h.adapter.payload<HousekeepingBatchResultDTO>(res);
        replayed = kind === 'duplicate';
        if (hasBatchRows(kind) && result) return of(accept(result, ids));
        // 'conflict' không có trong REREAD_KINDS: máy chủ không ghi gì ⇒ không đọc lại bảng; mã đã khép (settleBatch) nên bấm lại là mã MỚI.
        return failed(batchRefusalMessage(kind, h.adapter.mutation(res).message ?? '', t), REREAD_KINDS.includes(kind), action);
      }),
      finalize(unlock),
    ).subscribe({
      next: (next) => {
        if (!boxOpen && !stale()) { if (!h.destroyed) ports.reload(); report(); }
        out.next(next);
        const errors = hkrCounts(rows).error;
        if (replayed && errors && boxOpen && !stale()) h.gSnack.warn({ title: t(`room-plan.hk.result.${action}RanBefore`, { n: errors }) });
      },
      error: (error: unknown) => {
        if (!boxOpen && !stale()) {
          const say = (): void => { if (!stale()) h.gSnack.error({ title: refusalText(error) || t(`room-plan.hk.result.${action}Failed`) }); };
          say();
          if (!h.destroyed) ports.reload(say);   // báo lại sau lượt đọc: thông báo chung của lượt đọc hỏng có thể đã đè
        }
        out.error(error);
      },
      complete: () => out.complete(),
    });
    return out;
  };

  const data: RoomPlanHkResultData = {
    target: run.target,
    results: run.rows,
    retry: (ids) => {
      const items = rowCommandsOf(rows, ids);
      const content = `retry|${run.root}|${fingerprint(items)}`;
      const intent = intentFor(retryIntents, content);
      const attempt = intent.next(content);
      const command$ = h.housekeeping.batchRetry({ requestId: attempt.requestId, batchRequestId: run.root, items });
      return send(command$, ids, intent, attempt.requestId, 'retry');
    },
    // «Tiếp tục» sau ERR-DAY: đọc ngày hệ thống MỚI trước, hộp xác nhận nêu ngày cũ → mới (R-05-03-21), đồng ý mới gửi.
    resume: (ids, onStart) => h.housekeeping.getContext().pipe(
      // Chưa gửi gì ⇒ không được nói «có thể một số phòng đã đổi».
      catchError(() => throwError((): HkBatchRefusal => ({ serverMessage: t('room-plan.hk.result.resumeNotSent') }))),
      switchMap((res) => {
        const expectedDate = toDateOnly(h.adapter.payload<HousekeepingContextDTO>(res)?.systemDate);
        if (!expectedDate) return throwError((): HkBatchRefusal => ({ serverMessage: h.adapter.mutation(res).message || t('room-plan.hk.result.resumeNotSent') }));
        if (stale()) return of(null);
        const status = ports.name(run.target);
        return askBatchConfirm(h, {
          title: t('room-plan.hk.confirm.resumeTitle', { n: ids.length, status }),
          message: t('room-plan.hk.confirm.resumeMessage', { n: ids.length, from: showDate(stoppedDate), to: showDate(expectedDate) }),
          itemNames: ids.slice(0, 40).map((id) => rowOf(id)?.code ?? String(id)),
          confirmLabel: t('room-plan.hk.confirm.resumeOk'), confirmColor: 'primary', cancelLabel: t('room-plan.hk.confirm.cancel'),
        }, stale).pipe(switchMap((ok) => {
          if (!ok) return of(null);
          onStart();
          const items = rowCommandsOf(rows, ids);
          const content = `resume|${run.root}|${expectedDate}|${fingerprint(items)}`;
          const intent = intentFor(resumeIntents, content);
          const attempt = intent.next(content);
          const command$ = h.housekeeping.batchResume({ requestId: attempt.requestId, batchRequestId: run.root, expectedDate, items });
          return send(command$, ids, intent, attempt.requestId, 'resume');
        }));
      }),
    ),
  };

  const box = h.dialog.open(RoomPlanHkResultComponent, { data, panelClass: 'dialog-md', autoFocus: false, disableClose: true });
  // Từ lúc BẮT ĐẦU đóng (hiệu ứng chưa xong) người dùng đã không còn thấy bảng ⇒ kết quả về lúc này phải báo.
  box.beforeClosed().subscribe(() => { boxOpen = false; });
  box.afterClosed().subscribe(() => { if (!stale()) ports.reload(); });
}
