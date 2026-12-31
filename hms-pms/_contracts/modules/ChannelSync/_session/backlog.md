# Backlog — ChannelSync

- [x] Pha FE: nối `channel-sync-board`, `channel-sync-holds`, hộp nhật ký, hộp dữ liệu gửi nhận theo `screens.yaml`; khung giữ chỗ phải hiện dòng `channelOrder` là đơn kênh chờ, không đếm vào Booked · VIBE · FE.
- [x] Pha FE: kết quả đẩy chạy thử trả ô `tested` và số đếm `Tested`; đừng nhận ra theo đầu câu chữ · VIBE · FE.
- [x] `ChannelSyncLogWriter` (#49): bộ che cắt 100.000 ký tự chưa ghi «(đã cắt)» (R-16-08-3); chặn lặp một giờ (R-16-08-2) mới có ở lượt đẩy, lượt nhận đơn chưa có · VIBE · BE. — XONG đợt sửa điểm 19 (2026-12-30).
- [ ] Chuyển khu làm phòng rời quỹ; đêm mới cuối khoảng lúc Đóng ngày: hiện để đối soát ba mức lo · VIBE · BE.
- [ ] Chỉ mục cho danh sách nhật ký; nhả hạn thuê đẩy giữa các đoạn để đẩy tay không phải chờ lượt tự động dài · VIBE · BE.
- [x] Pha FE: `LastPullAt` nay là lượt kéo đơn ĐẠT gần nhất; chữ trên màn đi kèm `LastPullOk = false` phải đọc là «lần nhận đơn đạt gần nhất», không phải giờ của lượt hỏng · VIBE · FE.
