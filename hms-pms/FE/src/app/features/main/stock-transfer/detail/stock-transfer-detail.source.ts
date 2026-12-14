// detail/stock-transfer-detail.source.ts — lượt nạp của «Hộp xem phiếu»: phiếu + hai dòng sổ kho, trả MỘT lần. Tách riêng để nơi mở hộp gọi TRƯỚC khi mở mà không kéo theo component.

import { Observable, forkJoin } from 'rxjs';
import type { ApiResponseData } from '@core/models/app.model';
import type { StockTransferDetailDTO, StockTransferMovementDTO } from '../stock-transfer.model';
import type { StockTransferService } from '../stock-transfer.service';

/** Kết quả một lượt nạp hộp xem phiếu. */
export interface TransferDetailLoad {
  slip: ApiResponseData<StockTransferDetailDTO>;
  lines: ApiResponseData<StockTransferMovementDTO[]>;
}

/** Gọi GetById và GetMovements cùng lúc cho một phiếu. */
export function loadTransferDetail(service: StockTransferService, id: number): Observable<TransferDetailLoad> {
  return forkJoin({ slip: service.detail(id), lines: service.movements(id) });
}
