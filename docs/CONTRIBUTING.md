# Hướng dẫn đóng góp (DormHub)

Mỗi người chỉ commit và push **bằng tài khoản GitHub và máy của chính mình**. Lịch sử commit là bằng chứng đóng góp nên phải phản ánh đúng người làm.

## Thiết lập một lần
```bash
git clone https://github.com/<nhom-truong>/dormhub.git
cd dormhub
git config user.name "Họ tên thật"
git config user.email "email-gắn-với-tài-khoản-GitHub"
```
Chạy được hệ thống trước khi sửa gì (xem README: Docker hoặc chế độ phát triển).

## Nhánh
- `main` luôn build được, không push thẳng.
- Mỗi việc một nhánh, tách từ `main` mới nhất: `<loại>/<module>-<mô tả-ngắn>`.
  Ví dụ: `test/auth-refresh-rotation`, `fix/contracts-room-picker`, `feat/billing-late-penalty-config`.
- Loại: `feat`, `fix`, `test`, `docs`, `refactor`, `chore`.

## Commit
Dạng `<loại>(<module>): <mô tả ngắn, thể mệnh lệnh>`
```
test(auth): cover refresh token reuse detection
fix(contracts): show full rooms in create-contract picker
docs(readme): add test coverage steps
```
- Module: `auth`, `rooms`, `contracts`, `billing`, `gate`, `dashboard`, `infra`.
- Mỗi commit một ý nhỏ, build được. Tên class, file, biến viết **tiếng Anh** (quy ước IN4211); văn bản giao diện giữ tiếng Việt.
- Chỉ `git add` file thuộc việc của mình, không dùng `git add .` khi chưa xem `git status`.
- Không commit `.env`, mật khẩu, `bin/`, `obj/`, `node_modules/`.

## Trước khi tạo Pull Request
```bash
cd backend && dotnet build && dotnet test      # integration test cần Docker
cd ../frontend && npm ci && npm run build
```

## Pull Request
1. `git push -u origin <nhánh>` rồi tạo PR vào `main`.
2. Tiêu đề giống tên commit. Mô tả gồm: làm gì, vì sao, cách kiểm tra, và `Closes #<số issue>`.
3. Cần **ít nhất 1 người khác review**, CI xanh rồi mới merge (chọn Squash and merge).
4. Tác giả PR tự cập nhật nhánh khi có xung đột: `git fetch origin && git rebase origin/main`.

## Quy tắc review
- Kiểm tra quy tắc nghiệp vụ BR-01 đến BR-07 vẫn được bảo vệ ở tầng Domain.
- Handler và Controller không chứa logic nghiệp vụ trái tầng. Không dùng Minimal API.
- Form mới phải có Zod schema, API mới phải có FluentValidation validator.
