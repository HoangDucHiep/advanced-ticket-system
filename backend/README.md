# Backend

## Yêu cầu

- .NET SDK `10.0.300` theo `backend/global.json`.
- Docker Engine/Desktop và Docker Compose.

## Chạy môi trường phát triển

Từ thư mục gốc repository, chạy `.\scripts\dev-up.ps1` trên PowerShell hoặc `bash scripts/dev-up.sh` trên Bash. Script tạo `.env` từ `.env.example` nếu chưa có rồi khởi động các service được khai báo trong `docker-compose.yml`.

`docker-compose.yml` hiện chưa khai báo service Mailpit. Khi service này được bổ sung, SMTP dùng `localhost:1025` và giao diện xem thư ở `http://localhost:8025`; `dev-up` sẽ cảnh báo nếu Mailpit chưa có trong Compose.

## Cấu hình và chạy API

Mọi cấu hình và secret ở máy dev nằm trong **một file `.env` ở gốc repository** (git bỏ qua file này). `dev-up` tạo nó từ `.env.example`; mở ra và thay mọi giá trị giả:

- Khối đầu (`POSTGRES_*`, `REDIS_PORT`, `PGADMIN_*`) do Docker Compose đọc.
- Khối API do API đọc khi chạy ở Development: `ConnectionStrings__Postgres` (khớp với `POSTGRES_*`), `Jwt__SigningKey` (ít nhất 32 ký tự ngẫu nhiên), `Seed__Password`, `Stripe__SecretKey` (khoá test `sk_test_...`), `Stripe__WebhookSecret` (`whsec_...` do `stripe listen` in ra). Dấu `__` thành `:`, nên `Stripe__SecretKey` là cấu hình `Stripe:SecretKey`.

Biến môi trường thật cùng tên thắng `.env`. User Secrets cũ vẫn được đọc nhưng `.env` thắng; muốn dọn: `dotnet user-secrets clear --project backend/src/Host/TicketSystem.Api`. Production không đọc `.env`. Không bao giờ commit `.env` hay dán khoá vào lệnh được lưu trong shell history.

Chạy API bằng `dotnet run --project backend/src/Host/TicketSystem.Api`. HTTP lắng nghe tại `http://localhost:5142`; HTTPS tại `https://localhost:7137`. Health check là `http://localhost:5142/health/live` và `http://localhost:5142/health/ready`. Trong môi trường Development, OpenAPI ở `/openapi/v1.json` và Scalar ở `/scalar/v1`.

## Database, test và request mẫu

Migration của từng module nằm ở `Infrastructure/Migrations` của module đó. Ở môi trường Development, API tự áp mọi migration khi khởi động (`Database:MigrateOnStartup` trong `appsettings.Development.json`); ở môi trường khác chỉ áp bằng lệnh tường minh: `dotnet run --project backend/src/Host/TicketSystem.Api -- migrate` (trên server, deploy chạy `docker compose run --rm migrate` trước khi `up -d`). `scripts/dev-reset-db.ps1` (hoặc `.sh`) yêu cầu xác nhận trước khi xóa và tạo lại database rồi chạy lệnh `migrate`; `-Force` trên PowerShell hoặc `--force` trên Bash bỏ qua xác nhận.

Tạo migration mới cho module Identity (từ thư mục `backend`; project khởi động là `TicketSystem.Testing` vì nó có sẵn gói `Microsoft.EntityFrameworkCore.Design`): `dotnet ef migrations add <Tên> --project src/Modules/IdentityAccess/TicketSystem.IdentityAccess --startup-project tests/TicketSystem.Testing --context IdentityDbContext --output-dir Infrastructure/Migrations`.

Để chạy toàn bộ test, vào `backend` rồi chạy `dotnet test`; cần Docker vì integration tests dùng Testcontainers. Chạy riêng nhóm concurrency từ bất kỳ thư mục nào bằng `.\scripts\test-concurrency.ps1` hoặc `bash scripts/test-concurrency.sh`; script chuyển tiếp các đối số bổ sung tới `dotnet test`.

Các request mẫu dạng `.http` thuộc thư mục `backend/http/`; hiện chưa có file mẫu trong repository. Thư mục `scripts/` chứa các script PowerShell (`.ps1`) và Bash (`.sh`) để khởi động dịch vụ, reset database và chạy concurrency tests.

## Tài khoản mẫu (seed)

Lệnh seed tạo mỗi vai trò một tài khoản: `customer@ticket.local`, `manager@ticket.local`, `gate@ticket.local`, `admin@ticket.local`, cùng một mật khẩu lấy từ cấu hình `Seed:Password` (ít nhất 10 ký tự, không được commit). Lệnh chạy lại nhiều lần vẫn an toàn (tài khoản đã có thì bỏ qua) và từ chối chạy khi môi trường là Production.

1. Đặt mật khẩu một lần: `Seed__Password=<ít nhất 10 ký tự>` trong `.env`.
2. Bật dịch vụ: `.\scripts\dev-up.ps1` hoặc `bash scripts/dev-up.sh`.
3. Chạy `.\scripts\dev-seed.ps1` hoặc `bash scripts/dev-seed.sh`; script chạy `migrate` rồi `seed` (tương đương `dotnet run --project backend/src/Host/TicketSystem.Api -- seed`).

Cùng lệnh đó, sau tài khoản, tạo dữ liệu demo của `manager@ticket.local`: 2 phim, 2 phòng (`Demo Small` 100 ghế, `Demo Large` 200 ghế) và 3 suất, trong đó suất của `Demo Small` đang mở bán với đúng 100 ghế: điểm tranh chấp cho test và demo đặt ghế. Dữ liệu đi qua chính các use case nên ghế được sinh như dữ liệu thật; chạy lại thì thấy phòng `Demo Small` đã có và bỏ qua.
