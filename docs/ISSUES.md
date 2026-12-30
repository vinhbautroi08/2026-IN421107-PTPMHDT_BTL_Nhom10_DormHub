# Danh sách Issues mẫu

Tạo mỗi mục thành một GitHub Issue (nhãn gợi ý ghi trong ngoặc), gán cho đúng người, đưa vào Projects Board.
Đây là việc tiếp theo trên bản mã hiện có, mỗi người làm trên nhánh riêng theo `CONTRIBUTING.md`.
Mã nguồn hiện **chưa được chạy thử đầy đủ**, nên việc đầu tiên của mỗi người là chạy hệ thống và ghi lại lỗi gặp phải.

## Chung cho cả nhóm
- **Chạy được hệ thống trên máy mình** `(chore)`: clone, chạy theo README, đăng nhập đủ 4 vai trò. Lỗi nào gặp thì mở issue riêng cho module liên quan.
- **Đọc và giải thích module của mình** `(docs)`: mỗi người viết 5 đến 10 dòng trong `docs/<ten>.md` về luồng chính của module, để ôn vấn đáp.

## Phan Thế Vinh (Auth, Audit, DevOps)
1. **Sửa cảnh báo NU1902/NU1903** `(chore)`: thêm `System.Security.Cryptography.Pkcs` 10.0.0 vào `DormHub.Api.csproj`. Xong khi `dotnet build` không còn cảnh báo.
2. **Viết `AuthHandlerTests`** `(test, auth)`: đăng nhập sai mật khẩu, tài khoản bị khóa, refresh thành công đổi token mới, dùng lại refresh token cũ trả `TOKEN_REUSE_DETECTED` và thu hồi cả chuỗi.
3. **Kiểm tra `docker compose up --build` từ máy sạch** `(infra)`: ghi lại các bước và lỗi vào README nếu cần.
4. **Xác nhận GitHub Actions chạy xanh** `(infra)`: sửa `ci.yml` nếu lỗi; bật branch protection cho `main`.
5. **Test GlobalExceptionHandler** `(test)`: mỗi loại lỗi (Domain, Validation, Concurrency) trả đúng status và `errorCode`.

## Kim Ngọc Diệp (Tòa nhà, Phòng, Sinh viên, Hợp đồng)
1. **Sửa danh sách phòng khi lập hợp đồng** `(fix, contracts)`: `CreateContractModal` đang dùng `roomApi.rooms({ pageSize: 100 })` nên ẩn phòng đầy, không demo được BR-01. Thêm `includeAll: true`.
2. **Mở rộng `ContractHandlerTests`** `(test, contracts)`: gia hạn cập nhật `ExpiresAt` của QR; thanh lý khi còn nợ báo `UNPAID_BILLS_EXIST`; Admin cưỡng chế thành công và có ghi audit log; BR-04 sai giới tính.
3. **Bổ sung `RoomDomainTests`** `(test, rooms)`: giảm sĩ số làm phòng đầy trở lại còn chỗ, giảm sức chứa dưới sĩ số hiện tại bị từ chối.
4. **Kiểm tra chuyển phòng** `(test, contracts)`: chuyển sang phòng đầy hoặc khác giới tính thì không thay đổi gì ở cả hai phòng.
5. **Rà soát form phòng, sinh viên, hợp đồng** `(fix)`: thử nhập sai từng ô, đảm bảo Zod báo lỗi rõ ràng và lỗi từ API hiện đúng thông báo.

## Trương Nguyễn Thiện Nhân (Điện nước, Hóa đơn, PDF)
1. **Viết `TieredPricingStrategyTests`** `(test, billing)`: dùng 0, đúng ranh giới bậc, vượt bậc cuối, biểu giá rỗng báo `TARIFF_NOT_CONFIGURED`.
2. **Viết `UtilityBillingTests`** `(test, billing)`: chia hóa đơn theo số ngày khi có hai sinh viên, tổng các phần luôn bằng tổng hóa đơn, thu một phần rồi thu nốt, phạt trễ hạn một lần, chỉ số mới nhỏ hơn cũ bị từ chối (BR-05).
3. **Kiểm tra chia tiền khi chuyển phòng giữa tháng** `(test, billing)`: số ngày ở mỗi phòng đúng.
4. **Kiểm tra PDF biên lai** `(fix, billing)`: mở file PDF, chữ tiếng Việt hiển thị đúng; sinh viên chỉ thấy phần của mình.
5. **Cho cấu hình mức phạt trễ hạn** `(feat)`: đưa mức 5% vào `appsettings` thay vì mã cứng.

## Kiều Quốc Bảo (QR, Cổng, Dashboard, QA)
1. **Viết `GateAccessHandlerTests`** `(test, gate)`: chữ ký sai (`QR_INVALID_SIGNATURE`), mã bị thu hồi hoặc hết hạn (BR-03), quét trùng cùng hướng trong 60 giây (BR-07), vào/ra liên tiếp khác hướng được chấp nhận, cờ `IsLateCurfew` quanh giờ giới nghiêm.
2. **Chạy và sửa `ApiIntegrationTests`** `(test)`: cần Docker; bổ sung ca BR-01 trả 409 và ca QR bị thu hồi sau khi chuyển phòng trả 403.
3. **Đo độ phủ test** `(chore)`: chạy `dotnet test --collect:"XPlat Code Coverage"`, ghi kết quả và danh sách phần còn thiếu để nhóm bù về mức 80%.
4. **Kiểm tra trang quét cổng** `(test, gate)`: nhập tay, máy quét USB, camera trên Chrome; cảnh báo về trễ hiển thị rõ.
5. **Kiểm tra Dashboard** `(fix, dashboard)`: số liệu khớp với dữ liệu thật sau khi chạy kịch bản demo trong README.

## Cuối dự án (nhóm trưởng điều phối)
- **Kịch bản video demo** `(docs)`: theo checklist Phần 7 của SRS, mỗi người trình bày phần của mình.
- **Minh chứng** `(docs)`: Swagger, coverage, CI xanh, danh sách PR, biểu đồ Contributors, Projects Board.
