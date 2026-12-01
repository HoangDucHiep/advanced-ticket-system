# Test project của một module

Mỗi module có một project test `tests/Modules/TicketSystem.<Module>.Tests` (B18): unit test domain và integration test
của chính module. Thư mục này có sẵn `Directory.Build.props` cung cấp các gói test, `using` chung và reference tới
`TicketSystem.Testing`, nên project mới chỉ cần khai báo tên.

## Tạo project cho module `Scheduling`

Từ thư mục `backend`:

1. `dotnet new xunit -n TicketSystem.Scheduling.Tests -o tests/Modules/TicketSystem.Scheduling.Tests`, rồi xoá file `UnitTest1.cs`
   và các `PackageReference` / `Using` mà `Directory.Build.props` đã cung cấp (giữ csproj gần như rỗng).
2. Thêm `ProjectReference` tới `src/Modules/Scheduling/TicketSystem.Scheduling` và `.Contracts` (và tới Host nếu cần
   `ApiFactory`, đã đi kèm `TicketSystem.Testing`).
3. `dotnet sln add tests/Modules/TicketSystem.Scheduling.Tests`.
4. Khai báo collection dùng chung container một dòng, vì xUnit v2 chỉ nhận `CollectionDefinition` nằm trong assembly có
   test: một class có `[CollectionDefinition(ContainersFixture.CollectionName)]` và `ICollectionFixture<ContainersFixture>`
   (xem `tests/TicketSystem.IntegrationTests/Foundation/ContainersCollection.cs`).

## Quy ước

- Tên assembly kết thúc bằng `.Tests` để `InternalsVisibleTo` (khai báo ở `src/Modules/Directory.Build.props`) có hiệu
  lực: test thấy được kiểu `internal` của module.
- Unit test domain không cần container. Integration test dùng `ApiFactory` + `ContainersFixture` + `DatabaseReset`, gọi
  qua HTTP thật (C-29), và gắn `[Trait("Category", "Concurrency")]` cho test concurrency để `scripts/test-concurrency` chạy riêng.
- Mẫu hoàn chỉnh nằm ở module mẫu `TicketSystem.Testing/Sample` và `tests/TicketSystem.IntegrationTests/Foundation`.
