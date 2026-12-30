# DormHub (IN4211, ĐT02) – Quản lý ký túc xá

.NET 10 (Clean Architecture, CQRS/MediatR, PostgreSQL) và React + TypeScript (RSuiteJS, Zustand, Zod), theo SRS v2.0.

## Tình trạng kiểm tra (đọc trước)
| Phần | Đã kiểm tra |
|---|---|
| Frontend | `npm run build` thành công, mở thử các trang với API giả |
| DormHub.Domain | Build thành công, chạy thử các quy tắc nghiệp vụ chính |
| Application, Infrastructure, Api, xUnit, Docker, CI | **Chưa build/chạy** (môi trường tạo mã không tải được NuGet) |

Lần chạy đầu có thể gặp lỗi biên dịch hoặc sai phiên bản gói. Chạy `cd backend && dotnet build` trước.

## Chạy bằng Docker
```bash
cp .env.example .env
docker compose up --build
```
Web: http://localhost:3000, Swagger: http://localhost:8080/swagger

## Chạy khi phát triển
```bash
docker compose up -d dormhub-db          # cần .env
cd backend && dotnet run --project src/DormHub.Api   # http://localhost:5080/swagger
cd frontend && npm ci && npm run dev     # http://localhost:5173
```

## Tạo EF Migration (nên làm ngay sau khi build được)
```bash
cd backend
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate -p src/DormHub.Infrastructure -s src/DormHub.Api -o Persistence/Migrations
docker compose down -v      # xóa DB đã tạo bằng EnsureCreated
```
Khi chưa có migration, API tự tạo bảng bằng `EnsureCreated`.

## Tài khoản mẫu (mật khẩu `Dorm@123`)
`admin`, `manager`, `guard`, `student` (SV0001). Ngoài ra có `SV0002`, `SV0003` chưa có phòng. Đổi mật khẩu/seed trước khi triển khai thật.

## Kịch bản demo
- **BR-01**: xếp `SV0002` vào phòng A-101 (1 chỗ, đã đầy) → 409.
- **BR-03**: `student` sao chép mã QR; `manager` thanh lý hoặc chuyển phòng; `guard` quét mã cũ → 403.
- **BR-07**: `guard` quét một mã hai lần cùng hướng trong 60 giây → 429.
- **Điện nước**: ghi chỉ số phòng A-101 cho tháng trước → sinh hóa đơn → thu tiền → tải PDF.
- **BR-06**: thanh lý khi còn nợ → 409; Admin có thể cưỡng chế.

## Test
```bash
cd backend
dotnet test --collect:"XPlat Code Coverage"   # integration test cần Docker
```
Bộ test hiện là bộ khởi đầu, **chưa đạt** mức 80% của NFR-03.

## Quyết định kỹ thuật (nên nắm khi vấn đáp)
- MediatR 12.4.1 và FluentAssertions 7: các bản mới hơn đổi sang giấy phép thương mại.
- Domain event được xử lý trước `SaveChanges`, nên hợp đồng và QR được lưu cùng một transaction.
- Thêm bảng `room_stays` (không có trong SRS) để chia tiền theo số ngày ở khi có chuyển phòng.
- Phạt trễ hạn 5% một lần (SRS không nêu mức). Tác vụ nền chạy mỗi giờ để hết hạn hợp đồng và đánh dấu quá hạn.
- "Về trễ": quét vào sau giờ giới nghiêm và trước 05:00 (giờ Việt Nam).
- Token lưu ở `localStorage` cho đơn giản; an toàn hơn là cookie HttpOnly.

## Vị trí mã theo phân công (SRS 6.1)
| Thành viên | Phần chính |
|---|---|
| Phan Thế Vinh | Features/Auth, Behaviors, SecurityServices, GlobalExceptionHandler, Docker, CI, axiosClient, AppShell |
| Kim Ngọc Diệp | Entities/Housing + Contract, Features/Buildings, Rooms, Contracts, trang rooms/ và contracts/ |
| Trương Nguyễn Thiện Nhân | Entities/Billing, TieredPricingStrategy, Features/Utilities, ReceiptPdfGenerator, trang utilities/ |
| Kiều Quốc Bảo | Entities/Gate, Features/GatePasses, Dashboard, HmacQrGenerator, trang gate/ và dashboard/, integration test |

## Chưa bao gồm
Báo cáo Word/PDF, slide, video, ảnh minh chứng, lịch sử commit/PR của từng thành viên (Phần 7 của SRS).
