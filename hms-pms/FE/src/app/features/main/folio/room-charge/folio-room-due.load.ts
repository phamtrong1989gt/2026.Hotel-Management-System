// room-charge/folio-room-due.load.ts — lượt nạp của hộp «Tiền phòng»: xem trước CẢ BỐN loại của một đơn cùng lúc, mỗi loại lấy hết trang. M1 gọi TRƯỚC khi mở hộp (openWhenReady), hộp gọi lại khi «Thử lại» và sau khi ghi.
// Một loại nạp lỗi ⇒ cả lượt lỗi: thiếu một loại mà vẫn vẽ thì hộp nói «đã ghi đủ» trong khi còn khoản chưa ghi.
import { EMPTY, Observable, expand, forkJoin, map, reduce } from 'rxjs';
import type { ApiResponseData } from '@core/models/app.model';
import { FOLIO_ROOM_CHARGE_BINDINGS, FolioRoomChargePreviewDTO } from '../folio.model';
import type { FolioService } from '../folio.service';
import { RoomDueList, roomDueList } from '../folio.room-due.util';

/** Số dòng mỗi trang xem trước (trần của máy chủ). */
const DUE_PAGE_SIZE = 100;

/** Máy chủ từ chối lượt xem trước: `message` = câu của máy chủ (trống ⇒ hộp dùng câu chung). */
export class RoomDueLoadError extends Error {}

/** Nạp các khoản tiền phòng còn thiếu của đơn. `read` đọc phong bì (null ⇒ bị từ chối). */
export function loadRoomDue(service: FolioService, reservationId: number, read: (res: unknown) => FolioRoomChargePreviewDTO | null): Observable<RoomDueList> {
  const page = (bindingCode: string, pageIndex: number): Observable<{ dto: FolioRoomChargePreviewDTO; pageIndex: number }> =>
    service.roomChargePreview({ bindingCode, reservationId, pageIndex, pageSize: DUE_PAGE_SIZE }).pipe(map((res: ApiResponseData<FolioRoomChargePreviewDTO>) => {
      const dto = read(res);
      if (!dto) throw new RoomDueLoadError(res?.message ?? '');
      return { dto, pageIndex };
    }));
  const all = (bindingCode: string): Observable<FolioRoomChargePreviewDTO[]> => page(bindingCode, 1).pipe(
    expand((x) => (x.dto.rows.length > 0 && x.pageIndex * DUE_PAGE_SIZE < x.dto.totalCount ? page(bindingCode, x.pageIndex + 1) : EMPTY)),
    reduce((list, x) => [...list, x.dto], [] as FolioRoomChargePreviewDTO[]),
  );
  return forkJoin(FOLIO_ROOM_CHARGE_BINDINGS.map(all)).pipe(map((lists) => roomDueList(lists.flat())));
}
