# Backend

## Yêu cầu

- .NET SDK `10.0.300` theo `backend/global.json`.
- Docker Engine/Desktop và Docker Compose.

## Chạy môi trường phát triển

Từ thư mục gốc repository, chạy `.\scripts\dev-up.ps1` trên PowerShell hoặc `bash scripts/dev-up.sh` trên Bash. Script tạo `.env` từ `.env.example` nếu chưa có rồi khởi động các service được khai báo trong `docker-compose.yml`.

`docker-compose.yml` hiện chưa khai báo service Mailpit. Khi service này được bổ sung, SMTP dùng `localhost:1025` và giao diện xem thư ở `http://localhost:8025`; `dev-up` sẽ cảnh báo nếu Mailpit chưa có trong Compose.

## Cấu hình và chạy API

Từ thư mục gốc, đặt cấu hình cục bộ bằng User Secrets:

- `dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=ticketsystem;Username=ticket;Password=<mật khẩu trong .env>" --project backend/src/Host/TicketSystem.Api`
- `dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379" --project backend/src/Host/TicketSystem.Api`
- `dotnet user-secrets set "Jwt:SigningKey" "<khóa ngẫu nhiên ít nhất 32 ký tự>" --project backend/src/Host/TicketSystem.Api`

`Jwt:SigningKey` phải dài ít nhất 32 ký tự và tuyệt đối không được commit. Không đưa mật khẩu hoặc khóa thật vào lệnh được lưu trong shell history.

Chạy API bằng `dotnet run --project backend/src/Host/TicketSystem.Api`. HTTP lắng nghe tại `http://localhost:5142`; HTTPS tại `https://localhost:7137`. Health check là `http://localhost:5142/health/live` và `http://localhost:5142/health/ready`. Trong môi trường Development, OpenAPI ở `/openapi/v1.json` và Scalar ở `/scalar/v1`.

## Database, test và request mẫu

Migration hiện chưa có; migration đầu tiên dự kiến ở M1-01. `scripts/dev-reset-db.ps1` (hoặc `.sh`) yêu cầu xác nhận trước khi xóa và tạo lại database; `-Force` trên PowerShell hoặc `--force` trên Bash bỏ qua xác nhận. Script hiện chỉ in bước áp dụng migration, chưa chạy migration thật.

Để chạy toàn bộ test, vào `backend` rồi chạy `dotnet test`; cần Docker vì integration tests dùng Testcontainers. Chạy riêng nhóm concurrency từ bất kỳ thư mục nào bằng `.\scripts\test-concurrency.ps1` hoặc `bash scripts/test-concurrency.sh`; script chuyển tiếp các đối số bổ sung tới `dotnet test`.

Các request mẫu dạng `.http` thuộc thư mục `backend/http/`; hiện chưa có file mẫu trong repository. Thư mục `scripts/` chứa các script PowerShell (`.ps1`) và Bash (`.sh`) để khởi động dịch vụ, reset database và chạy concurrency tests.
