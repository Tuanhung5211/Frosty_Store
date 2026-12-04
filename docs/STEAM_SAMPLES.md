# Dữ liệu mẫu từ Steam Store

Các game dưới đây được lấy từ **Steam Store Web API** và trang store công khai, chỉ dùng cho mục đích học tập/demo.

> Bộ dữ liệu hiện có **63 game Steam mẫu**: 6 game ban đầu bên dưới + 57 game mở rộng. Mỗi game có đúng **10 review**.

| Game | Steam AppID | Nguồn |
| --- | ---: | --- |
| Dota 2 | 570 | https://store.steampowered.com/app/570/ |
| Counter-Strike 2 (CS:GO) | 730 | https://store.steampowered.com/app/730/ |
| Ready or Not | 1144200 | https://store.steampowered.com/app/1144200/ |
| OMORI | 1150690 | https://store.steampowered.com/app/1150690/ |
| ULTRAKILL | 1229490 | https://store.steampowered.com/app/1229490/ |
| The NOexistenceN of you AND me | 2873080 | https://store.steampowered.com/app/2873080/ |

## Dữ liệu đã nhập

- Tên, mô tả ngắn, developer, publisher, ngày phát hành
- Mô tả đầy đủ (`detailed_description`) trong mục “Giới thiệu game”, thu gọn mặc định và có nút “Đọc thêm / Thu gọn”
- Giá tham khảo theo region Việt Nam (`cc=vn`)
- Tags lấy từ trang store (đã loại các tag nhạy cảm)
- Ảnh cover header + tối đa 6 screenshot, tải về local tại `Main/wwwroot/images/games/steam/{appid}/`
- Media nằm trong mô tả (ảnh/clip) có thể vẫn stream từ CDN Steam
- Trailer HLS chính thức từ Steam, phát bằng `hls.js` (đã tải local tại `Main/wwwroot/lib/hls/`)
- Cấu hình tối thiểu/đề nghị (đã chuyển HTML thành các trường OS/CPU/RAM/GPU/DirectX/Storage)

Cover, screenshot và avatar review đã được tải local. Media trong mô tả và trailer vẫn stream từ CDN Steam nên cần internet.

## Cách hoạt động

- Snapshot dữ liệu: `Main/Data/SeedData/steam-samples.json` (embedded resource).
- Seeder: `DbSeeder.SeedSteamSamplesAsync` — idempotent theo `Title`, chạy mỗi lần khởi động.
- Game được gắn `IsFrosty = true`, `FrostyKey` dạng `steam-*` và được ưu tiên hiển thị ở đầu tab Hot/New trên trang chủ.
- `Detail.cshtml` tự nhận diện trailer `.m3u8` và dùng `hls.js`; các game cũ vẫn dùng iframe YouTube như trước.

## Review

- Mỗi game mẫu có đúng **10 review thật** lấy từ Steam Community (bộ lọc Top Rated / Most Recent).
- Snapshot: `Main/Data/SeedData/steam-reviews.json` (embedded resource).
- Seeder: `DbSeeder.SeedSteamReviewsAsync` — idempotent theo cặp `(UserId, GameId)`, chỉ chạy sau khi game mẫu đã tồn tại.
- 3 review generic cũ (`TheDrifter`, `Lan N.`, `Potato`) được xoá khỏi game `steam-*`; review của các game Frosty khác không bị ảnh hưởng.
- Ảnh đại diện được tải local tại `Main/wwwroot/images/reviews/steam/{appid}/`.
- `HelpfulCount` / `FunnyCount` lấy từ Steam làm baseline; vote thật trong app cộng/trừ thêm, không bị reset khi seed lại.

## Lưu ý bản quyền

Thông tin và hình ảnh thuộc Valve/nhà phát hành tương ứng. Không dùng cho mục đích thương mại hoặc deploy công khai khi chưa có phép.
