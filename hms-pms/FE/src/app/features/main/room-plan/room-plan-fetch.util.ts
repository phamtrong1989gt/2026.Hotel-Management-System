// =============================================================================
// room-plan-fetch.util.ts — nạp phòng của NHIỀU nhóm tầng (mỗi nhóm một lời gọi GetRooms ≤ 50 phòng, R-05-01-38) với giới hạn SONG SONG (decisions #24: tối đa 4 lời gọi cùng lúc).
// Hàm thuần rxjs (không Angular, không gọi mạng — nơi gọi đưa vào `fetchPage`); test `scripts/tests/room-plan-fetch.util.test.mjs`.
//   · mỗi nhóm nạp trang 1 … `pages` NỐI liền (làm mới ngầm giữ số trang đã «Xem thêm»); dừng sớm khi đã đủ / hết phòng;
//   · chip nền trống (không có câu truy vấn) ⇒ nhóm rỗng, KHÔNG gọi;
//   · MỘT nhóm lỗi không làm hỏng các nhóm khác: nhóm đó mang `error` (Thử lại ở đúng dòng tầng — decisions #22 «lỗi từng tầng»);
//   · lượt SAU lỗi khi tầng ĐÃ có phòng (review RP-01) ⇒ GIỮ phòng cũ, chỉ gắn `stale` (dải «Không làm mới được» ở đầu trang); chỉ tầng chưa từng có phòng mới hiện dòng lỗi + «Thử lại».
// =============================================================================

import { Observable, catchError, from, map, mergeMap, of, toArray } from 'rxjs';
import { ROOM_PLAN_LOAD_CONCURRENCY } from './room-plan.model';
import type { RoomPlanRoomDTO, RoomPlanRoomsQuery } from './room-plan.model';
import type { RoomPlanGroupView } from './parts/room-plan-calendar.util';

/** Một nhóm cần nạp: khoá, tầng (null = ngoài tập), số phòng ước tính ban đầu (của tóm tắt) và số trang cần nạp nối. */
export interface GroupSeed { key: string; floorId: number | null; outOfSet: boolean; total: number; pages: number; }

/** Một trang GetRooms đã bóc: phòng + tổng số phòng của nhóm theo bộ lọc. */
export interface RoomsPage { items: RoomPlanRoomDTO[]; total: number; }

/** Gọi một trang phòng (lỗi HTTP / `status:false` ⇒ ném lỗi). */
export type FetchRoomsPage = (query: RoomPlanRoomsQuery) => Observable<RoomsPage>;

/** Câu truy vấn GetRooms của một nhóm ở trang `page` (null = chip nền trống, không gọi). */
export type RoomsQueryOf = (seed: GroupSeed, page: number) => RoomPlanRoomsQuery | null;

/**
 * Hàm làm gì: nạp MỘT nhóm — trang 1 … `seed.pages` nối liền (tuần tự, dừng khi đã đủ phòng hoặc trang rỗng); lỗi ⇒ nhóm rỗng mang câu lỗi.
 * @param seed nhóm; @param queryOf dựng truy vấn; @param fetchPage gọi API; @param errorText câu lỗi đã dịch (dùng khi lỗi không có câu riêng);
 * @param previous nhóm đang hiện (cùng bộ lọc) — gọi LÚC LỖI; có phòng ⇒ giữ phòng đó và đánh `stale` thay vì xoá, null / không phòng ⇒ nhóm rỗng mang `error`.
 * @returns nhóm đã nạp (đối tượng MỚI, `open: true`). Tác dụng phụ: gọi `fetchPage` (tối đa `pages` lần).
 */
export function fetchGroup(seed: GroupSeed, queryOf: RoomsQueryOf, fetchPage: FetchRoomsPage, errorText: string, previous?: () => RoomPlanGroupView | null | undefined): Observable<RoomPlanGroupView> {
  const base: RoomPlanGroupView = { key: seed.key, floorId: seed.floorId, outOfSet: seed.outOfSet, open: true, rooms: [], total: seed.total, pageIndex: Math.max(1, seed.pages), loading: false, error: '' };
  const first = queryOf(seed, 1);
  if (!first) return of({ ...base, total: 0, pageIndex: 1 });
  const step = (page: number, acc: RoomPlanRoomDTO[]): Observable<RoomsPage> => {
    const q = queryOf(seed, page) ?? first;
    return fetchPage(q).pipe(mergeMap((r) => {
      const items = [...acc, ...r.items];
      return page >= Math.max(1, seed.pages) || !r.items.length || items.length >= r.total ? of({ items, total: r.total }) : step(page + 1, items);
    }));
  };
  return step(1, []).pipe(
    map((r): RoomPlanGroupView => ({ ...base, rooms: r.items, total: r.total, pageIndex: Math.max(1, Math.ceil(r.items.length / Math.max(1, first.pageSize))) })),
    catchError((err: unknown) => {
      const kept = previous?.();
      if (kept && kept.rooms.length) return of<RoomPlanGroupView>({ ...kept, open: true, loading: false, error: '', stale: true });
      return of<RoomPlanGroupView>({ ...base, rooms: [], error: errorMessage(err) || errorText });
    }),
  );
}

/**
 * Hàm làm gì: nạp nhiều nhóm SONG SONG, tối đa `concurrency` lời gọi cùng lúc; kết quả theo ĐÚNG thứ tự của `seeds`.
 * @param seeds các nhóm; @param queryOf / @param fetchPage / @param errorText xem {@link fetchGroup}; @param concurrency trần song song (mặc định 4);
 * @param previousOf nhóm đang hiện theo khoá (xem `previous` của {@link fetchGroup}) — vắng ⇒ nhóm lỗi luôn rỗng.
 * @returns một lần phát duy nhất khi mọi nhóm xong. Tác dụng phụ: gọi `fetchPage`.
 */
export function fetchGroups(seeds: readonly GroupSeed[], queryOf: RoomsQueryOf, fetchPage: FetchRoomsPage, errorText: string, concurrency: number = ROOM_PLAN_LOAD_CONCURRENCY, previousOf?: (key: string) => RoomPlanGroupView | null | undefined): Observable<RoomPlanGroupView[]> {
  if (!seeds.length) return of([]);
  return from(seeds).pipe(
    mergeMap((seed) => fetchGroup(seed, queryOf, fetchPage, errorText, previousOf ? () => previousOf(seed.key) : undefined), Math.max(1, Math.trunc(concurrency) || 1)),
    toArray(),
    map((done) => seeds.map((s) => done.find((g) => g.key === s.key)!)),
  );
}

/**
 * Hàm làm gì: gom MỌI phòng của nhiều nhóm theo cùng bộ lọc (phục vụ «Chọn tất cả theo bộ lọc», decisions #24 mục 4): mỗi nhóm đọc hết các trang, SONG SONG ≤ `concurrency`.
 * @param seeds nhóm (mỗi nhóm `pages` = số trang tối đa cần đọc); @param queryOf / @param fetchPage xem trên.
 * @returns một lần phát: mọi phòng đọc được (nhóm lỗi bị bỏ qua) + cờ `failed` khi có nhóm lỗi. Tác dụng phụ: gọi `fetchPage`.
 */
export function gatherRooms(seeds: readonly GroupSeed[], queryOf: RoomsQueryOf, fetchPage: FetchRoomsPage, concurrency: number = ROOM_PLAN_LOAD_CONCURRENCY): Observable<{ rooms: RoomPlanRoomDTO[]; failed: boolean }> {
  return fetchGroups(seeds, queryOf, fetchPage, '', concurrency).pipe(
    map((groups) => ({ rooms: groups.flatMap((g) => g.rooms), failed: groups.some((g) => !!g.error) })),
  );
}

/** Câu lỗi của một ngoại lệ (rỗng khi không có). */
function errorMessage(err: unknown): string {
  return err instanceof Error ? err.message : '';
}
