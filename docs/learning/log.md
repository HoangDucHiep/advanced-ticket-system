# Bài học

Những điều đã học được trong project, gom theo **chủ đề** (không theo ngày). Chỉ giữ khái niệm,
nguyên nhân thật của chỗ vấp và các phép thử âm tính cụ thể. Mục mới thêm ở cuối theo template
trong [`README.md`](README.md). Khái niệm giảng giải đầy đủ: [`concepts.md`](concepts.md).
Câu hỏi chưa có đáp án: [`open-questions.md`](open-questions.md).

---

## Đặc tả và domain modeling

- **Job ≠ hành vi hệ thống.** Job là thứ actor *muốn*; hệ thống *làm* gì để đáp ứng là requirement.
  Trộn hai thứ làm PRD mơ hồ mà vẫn tưởng rõ.
- **Success criteria phải sinh ra được phép đo.** "1000 request tranh 100 vé → đúng 100 thành công"
  sinh ra một test; "hệ thống nhanh và ổn định" không sinh ra gì. Chưa có số đo thì ghi "chốt sau
  baseline", đừng ghi con số cứng rồi đo ra khác.
- **Lớp PRD phải sạch từ khoá kỹ thuật.** Khi quen một khái niệm, nó thành cách nghĩ mặc định
  ("webhook", "idempotency key" lọt vào PRD). Tự kiểm: bỏ từ khoá đó đi, còn mô tả được hành vi không?
- **Actor là vai trò nghiệp vụ.** Stripe là adapter (tầng design), không phải actor.
- **"Hành vi bị cấm" là loại requirement chứng minh được bằng test** ("không bao giờ bán vượt số ghế"),
  nên đặt lên đầu. Một FR = một hành vi; requirement không chứa giải pháp (thay công nghệ mà câu vẫn
  đúng thì mới là requirement).
- **Một invariant phải còn khả thi để vi phạm** thì mới test được. Đặt 10 ghế cho cả giới hạn mỗi đơn
  lẫn mỗi người thì `BR-08` không bao giờ bị vi phạm → không ai test được.
- **Lỗ hổng luật nằm ở ranh giới giữa hai thời điểm.** Thanh toán đến muộn sau khi đơn hết hạn: tiền
  đã lấy mà vé không cấp, không FR nào phủ → phải thêm `FR-39` (hoàn tiền tự động). Hỏi: "hai thứ này
  xảy ra ở hai thời điểm khác nhau thì sao?"
- **Cắt scope không đánh số lại.** Số hiệu đã từng xuất hiện (`FR-26`) là đối tượng có tham chiếu, không
  phải nhãn tuần tự; đánh số lại phá mọi truy vết.
- **Non-requirements chỉ có giá trị khi mỗi mục có lý do cụ thể** (nghiệp vụ / thời gian / quy mô). Mục
  đáng giá nhất là mục nói điều gì không thể quay lại mà không đổi kiến trúc.
- **Không giả lập thanh toán/email/QR là quyết định có lý do**: webhook giả không bao giờ "đến lặp ba
  lần" — đúng tình huống cần chứng minh. Giả lập làm test yếu đi một cách âm thầm, test vẫn xanh.
- **Mô hình tồn kho quyết định bài toán concurrency nào xuất hiện.** Tier-based chỉ là "giảm một số
  đếm"; seat-based sinh ra "giữ n ghế all-or-nothing" và "tránh deadlock khi tranh ghế chồng nhau".
- **Đổi nghiệp vụ khi còn là chữ thì rẻ.** Khi phải vật lộn với từ ngữ, đó là tín hiệu mô hình sai —
  đổi mô hình, đừng sửa từ ngữ. Sau khi đổi mô hình, đọc lại requirement cũ vì câu chữ vẫn mang ngôn ngữ
  mô hình cũ (suýt giới hạn "theo số vé" trong khi ghế đôi tính 2 ghế).
- **ADR bị thay thế chứ không bị xoá** (giữ câu chuyện "đã thử, không đủ, vì sao"). Ghi rõ điều gì sẽ
  khiến ADR bị mở lại. Chỉ viết ADR khi quyết định khó đảo ngược + ngạc nhiên nếu thiếu context + là
  đánh đổi thật.
- **Hai khái niệm dễ nhầm nhất**: `Room seat` (tĩnh, thuộc phòng) vs `Showtime seat` (có trạng thái,
  thuộc một suất, là đơn vị bán). Ba cách đếm ghế (tổng phòng / còn trống / còn bán online) trả lời ba
  câu hỏi khác nhau.
- **Tên trạng thái phải được hỏi, không được đặt** — nó thành tên cột; trùng tên giữa hai context
  (`AwaitingPayment`) gây đọc log sai → đổi `Unpaid`/`Closed` (ADR-0010). Trạng thái "thất bại" thừa
  nếu nghiệp vụ không cần; một trạng thái thừa tốn một transition.
- **Sau mỗi quyết định lớn, rà lại tài liệu cũ.** Một kết quả "không thể xảy ra" mà vẫn có trong danh
  sách (check-in "vé chưa trả tiền") là dấu hiệu tài liệu viết trước khi mô hình chốt. Quyền sở hữu
  ("ai được làm gì trên cái gì") là một phần mô hình, cần luật riêng. Máy trạng thái phải trả lời "khi
  bên kia kết thúc thì tôi đi đâu".
- **Context map**: bounded context là ranh giới *ngôn ngữ*, không phải ranh giới transaction. Tìm ranh
  giới bằng "bất biến nào bị cắt" chứ không theo tên entity (suýt tách `Check-in` riêng, cắt `FR-07`).
  ACL nằm đúng chỗ hai mô hình gặp nhau (`Room seat`→`Showtime seat`; Stripe→`Captured`); bảng "có phải
  cùng nghĩa?" là chỗ phát hiện ACL. Stripe là tầng design, không phải context.
- **Aggregate**: câu hỏi quyết định là "có thay đổi nào mà chỉ một phần thành công thì hệ thống sai
  không?". Aggregate ≠ DB transaction: một transaction cập nhật N dòng vẫn atomic, nên all-or-nothing
  của `BR-02` không cần aggregate chứa N ghế (ADR-0005). Aggregate chỉ là *một* cách bảo vệ invariant;
  điều kiện lệnh (`UPDATE … WHERE state = Available`) còn mạnh hơn read-modify-write vì không có cửa sổ
  TOCTOU.
- **Ba dạng invariant không bảo vệ được bằng transaction đơn lẻ**: tích luỹ xuyên aggregate (`BR-08`),
  quan hệ giữa hai aggregate (`BR-20`), điều phối nhiều bước qua nhiều context (`BR-17`). Cùng gốc:
  ranh giới aggregate ≠ ranh giới transaction. Số dòng không quan trọng bằng tần suất ghi (ghế vật lý
  tĩnh nên `Room` chứa trăm ghế không sao). Hình dạng dữ liệu cũng là cơ chế bảo vệ: `Booking` mang
  tham chiếu suất, `Booking line` không có → "trộn suất" không biểu diễn được.
- **State machine định nghĩa idempotency**; bảng "Transitions bị từ chối" mới nói đường không hợp lệ
  cho kết quả gì (không phải lỗi). "Idempotent" có hai nghĩa: no-op cùng kết quả (`Held→Sold` chạy lại)
  vs bị từ chối trả kết quả khác (check-in lần hai). Ghi rõ đang nói nghĩa nào.
- **Hết hạn định nghĩa bằng thời gian, không bằng worker**: điều kiện `→ Paid` phải kiểm `expires_at`,
  nếu không webhook đến sau hạn nhưng trước lượt quét vẫn thành `Paid`, trái `BR-04` (ADR-0006).
- **Trước khi dựng prototype, hỏi "câu hỏi có phụ thuộc thứ tự *đọc* không".** Race hết hạn vs webhook
  chốt được trên giấy vì cả hai luồng ghi cùng cột trạng thái bằng điều kiện lệnh → chỉ một thắng.
- **Hợp đồng context ghi nơi dữ liệu bị dịch**; đọc chéo qua interface, không đọc bảng của context
  khác (nếu không ranh giới module chỉ còn trên giấy). Hủy suất là ranh giới bị cắt thứ tư và khác ba
  cái trước: nó sinh ra N lượt, mỗi lượt phải idempotent.

## Concurrency và khoá

- **Test concurrency chỉ có giá trị nếu nó fail khi cơ chế bị thay bằng cách sai.** Câu "xử lý
  concurrency" không có giá trị; "test này đỏ nếu bỏ `FOR UPDATE`" thì có.
- **EF Core InMemory không có transaction, row lock, unique constraint** → test trên đó pass dù logic
  concurrency sai. Dùng Postgres thật (Testcontainers).
- **`UPDATE … WHERE id = ANY(...)` không có `ORDER BY`**: thứ tự khoá là chi tiết của planner. Muốn
  chống deadlock phải khoá tường minh `SELECT … ORDER BY id FOR UPDATE`. Test deadlock có thể tình cờ
  xanh vì quét PK đã tăng dần → phép thử âm tính dùng biến thể khoá theo thứ tự của client.
- **Test deadlock chỉ kiểm "cả hai đều có phản hồi" vẫn xanh khi không sắp thứ tự khoá**, vì Postgres
  tự phát hiện deadlock và huỷ một bên.
- **`FOR KEY SHARE` vs `FOR UPDATE`**: hàng trăm lệnh giữ ghế cùng khoá chia sẻ dòng suất mà không chặn
  nhau, còn hủy suất (khoá độc quyền) phải chờ hết — chặn race hủy-suất mà không tuần tự hoá người mua.
- **Thứ tự khoá toàn cục** (suất → quota → đơn → ghế → intent → vé) làm các bài toán không deadlock *với
  nhau*, không chỉ trong từng bài.
- **Lý do chấp nhận một race phải đúng**: `BR-08` chống phe vé, người bị hại là người khác; khoá theo
  (người xem, suất) không phải điểm tranh chấp toàn cục (ADR-0007).
- **Redis cho tối ưu, DB cho đúng đắn**; có chỗ Redis còn không đáng tối ưu (check-in, ADR-0013).
  Cache theo version (ghi đè chỉ khi mới hơn) làm thứ tự đến của cập nhật hết quan trọng.
- **`now()` của Postgres là thời điểm bắt đầu transaction** — mọi so sánh hạn trong một transaction
  dùng chung một mốc.

## Transaction và Unit of Work

- **Ba cách gọi giữa module, chọn bằng hai câu hỏi**: (1) bên gọi cần kết quả để quyết định tiếp?
  → interface. (2) phần sau có phải atomic? → event in-process trong transaction; nếu không hoặc chạm
  hệ thống ngoài → outbox.
- **Hướng phụ thuộc là ràng buộc thứ ba, hay bị quên**: downstream reference `.Contracts` của upstream,
  không ngược lại; upstream muốn kích hoạt downstream thì phát event. Quan hệ hai chiều về dữ liệu vẫn
  phải có một hướng compile-time, nếu không đồ thị module có vòng.
- **"Outbox + outbox" cho hủy suất sai vì mất atomic** (cửa sổ suất đã hủy mà đơn vẫn chờ → cấp vé cho
  suất đã hủy). Event in-tx và interface chạy giống nhau lúc runtime; khác nhau ở ai biết ai lúc
  compile.
- **Một `DbContext` chung làm ranh giới module chỉ còn trên giấy.** Mỗi module một `DbContext`, chung
  connection + transaction giữ được cả ranh giới lẫn atomic.
- **Gọi ra ngoài (Stripe) không nằm trong DB transaction.** Hoàn tiền cần `RefundPending` + outbox +
  idempotency key phía Stripe.
- **Tự động hoá transaction sai ở đúng chỗ quan trọng nhất**: filter "commit khi `Result.IsSuccess`"
  làm hỏng ADR-0011 (giữ ghế thất bại vẫn phải commit kết quả `409` vào bản ghi idempotency). Ranh giới
  transaction phải nằm trong code mà reviewer đọc.
- **Dispose phải chịu được gọi nhiều lần.** `IUnitOfWork` đăng ký bằng factory trỏ tới `NpgsqlUnitOfWork`
  → DI theo dõi dispose của cả hai đăng ký → cùng object `DisposeAsync` hai lần → lần hai rollback
  transaction đã dispose. `/health` không lộ lỗi vì không qua nhánh "không commit"; integration test bắt
  được ngay lần chạy đầu. Không đưa `IDisposable` lên interface do DI sở hữu; `Dispose()` gọi
  `DisposeAsync().GetResult()` là sync-over-async.

## Idempotency

- **Một unique index là một hàng đợi.** Request trùng `Idempotency-Key` chèn cùng khoá sẽ *chờ* request
  đầu commit — không cần trạng thái `InProgress`. Savepoint giữ được kết quả từ chối mà vẫn nhả ghế
  (ADR-0011).
- **Webhook idempotent theo `event.id`**; thất bại của giao dịch chính rollback thì lần thất bại cũng
  phải idempotent (xem ADR-0011).
- **Hai nghĩa của idempotent** (no-op vs bị từ chối) — xem mục Đặc tả; ghi rõ nghĩa nào trong từng
  transition.

## Test và phép thử âm tính

- **Test chưa từng thấy đỏ thì chưa chứng minh gì.** Mỗi test cần một phép thử âm tính cụ thể:
  - thêm cạnh `Scheduling → Inventory.Contracts` → test quy tắc phụ thuộc đỏ;
  - cho `DbContext` tự mở connection → test Unit of Work đỏ.
- **Architecture test đọc csproj, không đọc assembly**: compiler bỏ reference không dùng khỏi assembly,
  nên assembly không phản ánh "ý định phụ thuộc".
- **`TreatWarningsAsErrors`** biến "build không warning" thành điều compiler kiểm và bắt cả API
  obsolete (constructor không tham số của `PostgreSqlBuilder`, Testcontainers 4.17).
- **Mọi claim hiệu năng/đúng đắn cần số đo hoặc test đi kèm**; đo baseline *trước* khi tối ưu.
- **Câu hỏi kiểm tra phải có đáp án duy nhất và đúng ở thời điểm hỏi** (tự tính lại số liệu trước khi
  hỏi; nói rõ tầng nào đang hỏi — "ghế phòng" hay "ghế suất").

## Hạ tầng .NET

- **Ghim `global.json`**: `dotnet new` dùng SDK mới nhất (11) nếu không ghim. `global.json` /
  `Directory.Build.props` chỉ có hiệu lực từ thư mục chứa nó trở xuống → bố cục `backend/` + `frontend/`
  mỗi toolchain một thư mục gốc.
- **Central Package Management**: template test ghi `Version=` trên `PackageReference` xung đột với CPM
  → xoá `Version=` ở csproj, khai báo ở `Directory.Packages.props`.
- **App đang chạy khoá DLL** làm `dotnet build` báo lỗi copy — không phải lỗi code; tắt app trước.
- **Testcontainers không chạy init script của Compose** → extension (`btree_gist`) phải khai báo trong
  migration (`HasPostgresExtension`), không chỉ trong init script.
- **Định dạng và cơ chế là hai quyết định khác nhau**: chốt shape JSON lỗi (problem+json) chưa nói lỗi
  đi từ domain tới HTTP bằng đường nào → `building-blocks.md`. Không phải "best practice" nào cũng hợp:
  generic repository, success envelope, MediatR đều có lý do cụ thể để không dùng ở đây (mục "Không
  chọn" của ADR-0016/0017).

## Quy trình làm việc

- **Ranh giới buộc dừng phải nằm ở file luôn trong context** (`AGENTS.md`) và kiểm được bằng exit
  checklist — "chốt hết đặc tả rồi làm một lần" thất bại vì không có gì buộc dừng, không phải vì thiếu
  cảnh báo.
- **Đưa tiêu chí trước, lựa chọn sau.** Người học không chọn được khi câu hỏi đưa lựa chọn trước khi có
  tiêu chí; chưa biết đáp án thì giảng bằng ví dụ cụ thể rồi mới hỏi. Một vòng hỏi một quyết định
  (tối đa hai nếu liên quan).
- **Đọc phần chữ, không chỉ đọc sơ đồ.** Mũi tên context map nói `Booking` upstream của `Ticketing`,
  nhưng phần chữ R4/R6 ghi ngược lại; lập luận theo sơ đồ dẫn tới kết luận sai.
- **Script ghi file tiếng Việt có thể làm hỏng ký tự** (`Add-Content` từng khối, `Write` nội dung dài
  → U+FFFD). Sau khi ghi: đọc lại và quét regex ký tự thay thế; script sửa file phải đọc → sửa → ghi
  *toàn bộ* file (một lần ghi mảnh regex đã làm mất nội dung).
- **Tiêu chí hoàn thành là câu hỏi cần trả lời, không phải ô checkbox.** Làm theo gợi ý của ticket
  (dựng prototype) thay vì đặc tính của câu hỏi là sai nguyên nhân.
- **Ticket code viết trước khi có design thì lệch tên và cơ chế**; rà lại ticket ngay khi design chốt,
  không đợi lúc bắt đầu code.
- **Khi AI tự viết glossary, đừng thêm từ mới.** Glossary là bản gom từ UL, context map, state machines,
  không phải chỗ đặt từ `_Avoid_` mới.
- **Số ticket là ID, không phải thứ tự** — chèn T28 thay vì đánh số lại T16–T27.

---

## Nhật ký ticket

<!-- Mục mới thêm ở đây theo template trong README.md -->

## 2026-11-26 — M0-01 Results
**Làm gì**: Viết `Result`, `Result<T>`, `Error`, `ErrorType`, `PagedResponse<T>` ở `Shared.Abstractions/Results/` theo 10 test đỏ; thêm project `TicketSystem.Shared.Tests` vào `.sln`.
**Vì sao làm thế này**: Lỗi nghiệp vụ là lỗi đã biết, xác định được, nên trả bằng `Result` thay vì exception: rẻ hơn và không bị bỏ sót `catch`. `Result` có constructor `protected` để `Result<T>` kế thừa được; `Result<T>` là `sealed` với constructor `private` để không tạo được instance không hợp lệ. `Result<T>.Failure` che `Result.Failure` và cần `new` (bỏ thì CS0108 thành lỗi build do `TreatWarningsAsErrors`).
**Phương án khác và vì sao không**: Exception cho lỗi nghiệp vụ (đắt, dễ bị `catch` nuốt); FluentResults/ErrorOr/OneOf (xem B1).
**Test chứng minh, đỏ khi nào**: `Failure_value_access_throws` đỏ đúng trên bản đầu `_value ?? throw`, vì với `Result<int>` thì `default` là `0` nên `Value` không ném mà trả `0`, người gọi tưởng thành công. Sửa bằng cách kiểm `IsFailure` thay vì kiểm `null`, và dùng `[AllowNull]` thay `!`. Các test còn lại đã chạy phép thử âm tính (bảng ở brief).
**Vấp ở đâu**: Kiểm "giá trị có null không" để suy ra thất bại chỉ đúng với kiểu tham chiếu; phải dựa vào trạng thái thất bại của lớp cha. Hai `Error` cùng `Code` nhưng khác `Extensions` không bằng nhau vì `Extensions` là reference type, nên test so `Code`/`Type`, không so cả `Error`.
**Còn mở**: —

## 2026-11-27 — M0-02 Domain primitives
**Làm gì**: Viết `IEntityId` / `IEntityId<TSelf>`, `EntityId.New<TId>()`, `IDomainEvent`, `ValueObject`, `Entity<TId>`, `AggregateRoot<TId>` ở `Shared.Abstractions/Domain/` theo 9 test (21 case) ở `Shared.Tests/Domain/`.
**Vì sao làm thế này**: Nếu handler quên gọi `DequeueDomainEvents` thì event vẫn còn trong aggregate (không được publish); gọi hai lần thì chỉ lần đầu có event. GUID v7 có timestamp nên sắp xếp được, tối ưu hơn cho index của database so với bản cũ (v4 ngẫu nhiên).
**Phương án khác và vì sao không**: Mỗi typed id tự gọi `Guid.CreateVersion7()`, typed id tự chặn `Guid.Empty` (B9 "Không chọn").
**Test chứng minh, đỏ khi nào**: 8 phép thử âm tính, mỗi cái làm đỏ đúng test của nó: `NewGuid` → `TypedId_new_is_uuidv7_and_ordered`; bỏ so `GetType()` → `Entities_with_different_id_or_type_are_not_equal`; `Dequeue` trả list nội bộ hoặc không `Clear` → `Dequeue_returns_events_and_clears`; `Id` có `set` → `Entity_has_no_public_setters`; bỏ chặn id rỗng → `TypedId_default_is_rejected_by_entity`; hash theo tham chiếu → `Entities_with_same_id_are_equal`; `ValueObject` có property `set` → `ValueObject_is_immutable`.
**Vấp ở đâu**: UUIDv7 chỉ tăng dần giữa các mili-giây; trong cùng mili-giây phần đuôi là ngẫu nhiên, nên test thứ tự phải tạo id cách nhau ≥ 1 ms.
**Còn mở**:
- Vì sao `ValueObject` chỉ là record marker, không cần `GetEqualityComponents()`.
- Vì sao `Entity.Equals` phải tự so `GetType()` dù `record` tự so kiểu.

## 2026-11-27 — M0-03 Application primitives
**Làm gì**: Viết `ICommand` / `IQuery`, `ICommandHandler` / `IQueryHandler`, `ICurrentUser`, `IOutboxWriter` ở `Shared.Abstractions/Application/`; `IIntegrationEvent`, `IEventPublisher`, `IEventHandler<T>` ở `Shared.Abstractions/Events/`; quét đăng ký `AddApplicationHandlers`, decorator log + trace, bus in-process ở `Shared.Infrastructure`. Spec tách integration event khỏi domain event (ADR-0019).
**Vì sao làm thế này**: Domain event là chuyện nội bộ của aggregate; event cho module khác là hợp đồng phẳng ở `.Contracts`, do module phát dịch ra và làm giàu được (ví dụ ghế của phòng cho `ShowtimeCreated`). Bus chạy đồng bộ trong transaction nên handler lỗi ở module nhận làm rollback cả module phát — giữ atomic cho năm ranh giới bị cắt. Decorator chỉ quan sát, không mở transaction (B7).
**Phương án khác và vì sao không**: Một loại event cho cả hai (domain bị trói vào hợp đồng, không làm giàu được payload); integration event luôn qua outbox (mất atomic); MediatR (license, che luồng gọi).
**Test chứng minh, đỏ khi nào**: Bus nuốt exception ⇒ `Failing_event_handler_rolls_back_whole_use_case` và `Failing_integration_handler_rolls_back_publisher` đỏ (chạy lại trên code cuối); dispatch theo kiểu khai báo ⇒ `EventBus_dispatches_by_runtime_type` đỏ; bỏ decorator ⇒ mọi `HandlerDecoratorTests` đỏ; đăng ký Singleton ⇒ `Handlers_and_bus_are_scoped` đỏ; quét cả lớp abstract ⇒ `Scan_ignores_non_handlers_and_abstracts` đỏ.
**Vấp ở đâu**: Placeholder trong message template là **tên trường** của structured log — `{HandlerName}` ở log bắt đầu và `{Handler}` ở log kết thúc là hai trường khác nhau, truy vấn theo `Handler` bỏ sót log bắt đầu (2 test đỏ). Visual Studio tự chèn `<Compile Include>` vào `.csproj` SDK-style ⇒ `NETSDK1022` duplicate item.
**Còn mở**:
- Vì sao domain event không được đặt ở `.Contracts`, và lớp dịch thuộc module nào.
- Bus đồng bộ trong transaction so với publish sau commit: được gì, mất gì.

## 2026-11-30 — M0-04 Persistence foundation
**Làm gì**: `ModuleDbContext` (schema mặc định, snake_case, enum ⇒ `text`, `DateTimeOffset` chuẩn hoá UTC, converter cho mọi typed id), `DapperTypeHandlers` (typed id + `DateTimeOffset`), `ModuleMigrator`, cấu hình bảng outbox dùng chung (`AddOutbox`). Module mẫu chỉ trong test có migration thật sinh bằng `dotnet ef`, kèm `btree_gist`.
**Vì sao làm thế này**: Quy ước đặt một lần ở base context nên 6 module không lệch nhau và khớp `data-model.md` mà không cần `HasColumnName`. Extension khai báo trong migration, nên DB trống của Testcontainers giống môi trường thật mà không cần init script.
**Phương án khác và vì sao không**: Mỗi module tự cấu hình (lệch nhau, chỉ lộ khi tích hợp); init script cho extension (test lệch dev); migrate bên trong `IUnitOfWork` (Npgsql dò DB bằng câu lệnh có thể lỗi ⇒ `25P02`, transaction hỏng); tự migrate khi khởi động ở mọi môi trường (nhiều instance tranh nhau).
**Test chứng minh, đỏ khi nào**: Bỏ snake_case ⇒ 14 test đỏ (cả test cũ); bỏ converter UTC ⇒ `DateTimeOffset_is_timestamptz` và 2 test ghi EF đỏ; bỏ handler typed id hoặc `RemoveTypeMap` của Dapper ⇒ 2 test Dapper đỏ; bỏ enum ⇒ text hoặc converter typed id ⇒ fixture vỡ (EF báo mô hình lệch snapshot / không map được property).
**Vấp ở đâu**:
- Expression tree không gọi được member static abstract (`CS8927`), nên converter typed id phải đi qua một hàm helper.
- Converter typed id phải đăng ký ở `ConfigureConventions`, không đặt ở `OnModelCreating`: EF cần biết đó là kiểu scalar trước khi dò property.
- Npgsql từ chối ghi `timestamptz` có offset khác 0.
- Dapper có ánh xạ sẵn cho `DateTimeOffset`, ánh xạ này thắng handler tự viết nếu không `RemoveTypeMap`.
- `dotnet add package` kéo bản 11.0 (net11) và `Design` 10.0.0 có dependency dính lỗ hổng: phải ghim phiên bản.
**Còn mở**:
- Typed id của module khác (đi qua `.Contracts`) chưa được quét: `ModuleDbContext` chỉ quét assembly của chính nó.

## 2026-11-30 — M0-05 Web foundation
**Làm gì**: `Shared.Infrastructure/Web/`: `ToProblem` + bảng `ErrorType → status`, `GlobalExceptionHandler` (`IExceptionHandler`), `AddApiErrorHandling` / `UseApiErrorHandling`, `AddApiJson`, `ApiControllerBase.FromResult`, `AddApiDocs` / `MapApiDocs` (OpenAPI built-in + Scalar chỉ ở Development); host đăng ký `TimeProvider.System`. 11 test (16 case) qua `WebApplicationFactory<Program>` với controller chỉ có trong test.
**Vì sao làm thế này**: Mọi lỗi cùng đi qua `ProblemDetailsFactory` / `IProblemDetailsService`, nên cùng chạy một hook `CustomizeProblemDetails` (gắn `traceId`, điền `code` + `action` cho lỗi do framework sinh) và shape giống hệt nhau dù lỗi đến từ `Result`, exception, model binding hay route 404. `FromResult` nhận delegate cho nhánh thành công vì chỉ controller biết cần 200, 201 (kèm `Location`) hay 204.
**Phương án khác và vì sao không**: Middleware try/catch tự viết và exception filter MVC (filter chỉ thấy lỗi bên trong action); map exception → status (đưa exception trở lại luồng nghiệp vụ); Swashbuckle (trùng tài liệu built-in; Scalar chỉ là UI).
**Test chứng minh, đỏ khi nào**: Mỗi test đã thấy đỏ đúng lý do trước khi có code (500 thay vì 4xx, `text/plain` thay vì problem+json, enum ra số, `/openapi` và `/scalar` 404, `TimeProvider` chưa đăng ký). Khi gõ code, `problem.Extensions["actions"]` (thừa chữ s) làm đỏ `Problem_body_has_code_title_action_traceid`.
**Vấp ở đâu**:
- Writer của problem details dùng JSON options của **Http**, không phải của MVC: phải cấu hình cả hai.
- Trang lỗi Development che `UseExceptionHandler` cho tới khi có handler; test 500 chạy ở Development vì đó là môi trường dễ lộ nhất.
- `UseStatusCodePages` chỉ ra problem+json khi đã `AddProblemDetails`.
- Handler trả `true` thì framework không tự log exception: phải tự `LogError`.
- Test `OpenApi_ui_only_in_development` chỉ có phần Production sẽ xanh ngay từ đầu; phải có thêm phần Development mới đỏ được.
**Còn mở**:
- `OperationCanceledException` khi client ngắt: nhánh log `Information` và status 499 chưa có test.
- Vì sao `ApiControllerBase` không tự chọn status thành công; ba lối lỗi gặp nhau ở cơ chế nào (người học chưa trả lời được câu 3 và 4 của ticket).

## 2026-12-01 — M0-07 Observability foundation
**Làm gì**: `Shared.Infrastructure/Observability/`: `LogFormatting.Json` (CLEF rendered), `CorrelationIdMiddleware` (nhận / sinh / thay `X-Correlation-Id`, đẩy vào `LogContext`, trả lại ở response), `AddApiLogging`, `UseApiObservability` (correlation rồi request logging), `MapHealthEndpoints` (`/health/live`, `/health/ready`). Host: Serilog, health check gắn tag `ready` + timeout 3 giây, `/health` cũ bị gỡ; `deploy.sh`, smoke test CI và `setup-production.sh` trỏ `/health/ready`. `traceId` của lỗi đổi sang W3C trace-id 32 hex. 11 case test với Postgres + Redis thật (Testcontainers) và sink log trong bộ nhớ.
**Vì sao làm thế này**: Người dùng chụp lỗi gửi `traceId` thì lọc `@tr` ra đúng dòng log; traceparent đầy đủ có span-id nên không khớp dòng nào. Correlation ID do client đặt, nối được nhiều request; `traceId` do server sinh cho một request. Live không chạm dependency để orchestrator không restart app chỉ vì DB chậm; ready kiểm Postgres + Redis nhưng không gọi hệ thống ngoài.
**Phương án khác và vì sao không**: Cắt correlation ID quá dài (vẫn giữ rác, có thể trùng); `ILogger.BeginScope` (dòng request logging đi thẳng qua Serilog nên không có scope); `Log.Logger` tĩnh (nhiều host test chạy song song giành nhau); stop container để giả lập mất dependency (đổi cổng khi start lại, flaky) nên dùng cổng không ai nghe.
**Test chứng minh, đỏ khi nào**: 11 lần cố ý phá code đều làm đúng test đỏ: live chạy mọi check ⇒ `Live_returns_200…`; bỏ tag ready của Redis / Postgres ⇒ hai test `503`; gán header thẳng thay vì `OnStarting` ⇒ case `/boom` của `Correlation_id_is_echoed…`; bỏ `PushProperty` ⇒ `Correlation_id_is_in_log_scope`; `traceId` về `Activity.Id` hoặc log chữ thuần ⇒ `Problem_trace_id_is_found_in_logs`; nhận header nguyên văn ⇒ `Hostile_correlation_id_is_sanitized`; giữ `/health` ⇒ `Old_health_endpoint_is_gone`.
**Vấp ở đâu**:
- `ProblemDetailsFactory` tự điền `traceId` dạng traceparent cho lỗi validation trước khi hook chạy: `TryAdd` không ghi đè được, phải gán bằng indexer.
- `UseExceptionHandler` xoá header response: header correlation phải đặt qua `Response.OnStarting`.
- Correlation phải đứng ngoài request logging, nếu không dòng "request xong" mất `CorrelationId`.
- Cần `Enrich.FromLogContext()`; thiếu thì `PushProperty` không có tác dụng.
**Còn mở**:
- Chưa chạy demo tay (Redis tắt thật, đọc `docker logs`); mới có integration test chứng minh.
- Rollback về image trước M0-07 sẽ trượt health check một lần (image cũ không có `/health/ready`); chấp nhận.
- Ba câu review của ticket chưa trả lời; mục "Vì sao" ở trên là đáp án để đối chiếu.

## 2026-12-01 — M0-06 Auth foundation
**Làm gì**: `Shared.Infrastructure/Web/`: `JwtOptions` (+ `ValidateOnStart`) và `AddJwtAuthentication` (issuer, audience, khoá HS256, hạn dùng, `MapInboundClaims = false`). `IdentityAccess.Contracts`: `Roles` (bốn hằng số, tên policy trùng tên vai trò) và `IUserRoleProvider`. `IdentityAccess/Auth/` (`internal`): `CurrentUser`, `RoleRequirement`, `RoleAuthorizationHandler`, `UnavailableUserRoleProvider` (giữ chỗ, fail closed). `ICurrentUser` đổi từ `IsInRole` đồng bộ sang `GetRoleAsync(ct)`. Host: `UseAuthentication` + `UseAuthorization` sau error handling. 20 case test (`Auth/`), controller chỉ có trong test, bản giả contract vai trò.
**Vì sao làm thế này**: Token chỉ nói "ai gọi" (`sub`); vai trò hỏi qua contract mỗi request nên thu quyền có hiệu lực ngay (BR-26). Phần cần tên vai trò nằm trong `IdentityAccess` vì `Shared` không được chứa thuật ngữ glossary và không được reference module. Vai trò hỏi một lần mỗi request (service scoped) dù policy và use case cùng đọc.
**Phương án khác và vì sao không**: Vai trò trong claim (thu quyền chậm tới khi token hết hạn); `IsInRole` đồng bộ (chặn luồng chờ I/O); bản giữ chỗ trả vai trò cố định (fail open); fallback policy bắt đăng nhập mọi endpoint (mọi endpoint công khai phải gắn `[AllowAnonymous]`; để từng ticket tự gắn policy); ASP.NET Core Identity (bảng riêng, lệch data-model).
**Test chứng minh, đỏ khi nào**: Bỏ `UseAuthorization` ⇒ 7 test đỏ; handler đọc `IsInRole` + `MapInboundClaims = true` ⇒ `Role_claim_in_token_is_ignored` đỏ; cache vai trò tĩnh ⇒ `Role_change_visible_on_next_request` đỏ; tắt `ValidateIssuer` / `ValidateAudience` / `ValidateLifetime` / bỏ `ValidAlgorithms` ⇒ đúng một case `Invalid_token_returns_401` đỏ; bỏ `ValidateOnStart` hoặc `ValidateDataAnnotations` ⇒ 4 case khởi động đỏ; `MapInboundClaims = true` một mình ⇒ `CurrentUser_exposes_id_and_role` đỏ (`sub` bị đổi tên); thêm fallback policy ⇒ `Endpoint_without_a_policy_stays_public` đỏ.
**Vấp ở đâu**:
- Mặc định của .NET đổi claim `role` thành `ClaimTypes.Role`: tắt `MapInboundClaims` mới ngăn được client tự phong quyền qua `IsInRole` / `[Authorize(Roles = …)]`.
- Với `MapInboundClaims = false`, test `Role_claim_in_token_is_ignored` vẫn xanh dù handler đọc `IsInRole`: test chỉ đỏ khi có cả hai lỗi. Chính cờ này mới là chốt chặn.
- `ValidateIssuerSigningKey` không test nào chứng minh được (khoá cấu hình tĩnh, chữ ký sai đã bị loại); chỉ giữ như lớp phòng thủ thêm.
- Khoá ký HS512 trong test phải từ 64 ký tự; fallback policy không áp lên endpoint đã có `[AllowAnonymous]` / `[Authorize]`, nên cần một controller không có attribute nào để canh.
- Development bật `ValidateOnBuild` nên `CurrentUser` cần `IUserRoleProvider` mặc định, nếu không host không dựng được.
**Còn mở**:
- Người học trả lời câu 1 đúng ý chính; câu 2 chưa đủ ý (nói "phá ranh giới module" nhưng chưa nêu lợi ích đo được); câu 3 chưa trả lời được. Giải thích ở chat để đối chiếu.
- Deploy cần tham số SSM `/ticketsystem/prod/app/Jwt__SigningKey` trước khi merge.
- M1-01 phải thay `UnavailableUserRoleProvider` bằng bản thật (Redis theo `role_version`, rơi về DB khi Redis lỗi) và xoá bản giữ chỗ.

## 2026-12-01 — M0-10 CI/CD và deploy EC2 (đóng ticket)
**Làm gì**: Đóng các mục "Done khi" cần máy thật, do AI chạy theo yêu cầu người học: tạo tham số SSM `/ticketsystem/prod/app/Jwt__SigningKey` (SecureString, sinh ngẫu nhiên, không lộ giá trị), bật lại EC2 đã tắt, deploy `main` (M0-06) bằng `workflow_dispatch`. Sửa `deploy.yml`: nếu sau 60 giây lệnh SSM chưa tới instance nào ⇒ đỏ ngay với thông báo "Is the EC2 instance stopped?". Thêm `.gitattributes` ép `*.sh` dùng LF.
**Vì sao làm thế này**: Hai lần deploy trước đỏ sau 13 phút với lỗi `instanceId 'None'` vì EC2 đang tắt; người đọc log không thấy nguyên nhân. Báo lỗi ngay khi không có instance online biến lỗi hạ tầng thành thông báo hiểu được. LF cho shell script vì script chạy trên Linux nhưng được sửa trên Windows.
**Phương án khác và vì sao không**: Chờ lâu hơn hoặc thử lại (vẫn đỏ, chỉ chậm hơn); một bước kiểm trước bằng `ssm:DescribeInstanceInformation` (bản đầu tiên, deploy sau M0-08 đỏ vì role deploy không có quyền đó; thêm quyền vào Terraform rộng hơn mức cần, nên chuyển sang đếm thời gian chờ ngay trong vòng chờ lệnh).
**Test chứng minh, đỏ khi nào**: Phép thử âm: chạy `deploy.sh` với tag không tồn tại qua SSM ⇒ `deploy of … failed`, tự chạy lại `cd208fe`, `/health/ready` vẫn 200, `.last-good` không đổi. Reboot: `aws ec2 reboot-instances` ⇒ máy lên lúc 12:14, bốn container tự lên sau 40 giây, `/health/ready` 200, `/health` 404. Backup: chạy `ticketsystem-backup.service` tay ⇒ có `postgres/2026-12-01T1213Z.dump` trong bucket. Từ ngoài: port 22, 5432, 6379 đóng; 80, 443 mở. Budget `ticketsystem-monthly` 15 USD, cảnh báo 5 USD thực tế và 100% dự báo; CPU credit `standard`.
**Vấp ở đâu**:
- Deploy sau M0-06 đỏ vì EC2 tắt, và production thiếu `Jwt__SigningKey` (M0-06 bắt buộc, thiếu thì host không khởi động).
- File dump 855 byte: database chưa có bảng nào (migration thật đầu tiên ở M1-01), nên chưa chứng minh được restore.
- Log container có dòng `libgssapi_krb5.so.2` không tải được (Npgsql thử Kerberos trên image chiseled); không ảnh hưởng kết nối, ghi lại để biết khi đọc log.
**Còn mở**:
- Chưa thử khôi phục từ dump (cần dữ liệu thật, M1-01).
- EC2 chạy 24/7 tốn credit; người học đã chọn tắt máy sau khi xong M0.

## 2026-12-01 — M0-08 Test foundation
**Làm gì**: Project `tests/TicketSystem.Testing`: `ContainersFixture` (Postgres + Redis dựng một lần mỗi collection), `DatabaseReset` (Respawn), `ApiFactory` (container + `FakeTimeProvider` + JWT + bản giả vai trò), `TestTokens`, `ConcurrencyRunner`, `CapturingSink`, cờ `Concurrency:UnsafeVariant`; ba factory cũ của M0-05 / M0-06 / M0-07 thành lớp con mỏng của `ApiFactory`. Module mẫu hai schema chỉ trong test (aggregate, value object, handler, endpoint có policy, migration, domain event ra integration event, nhận trong cùng transaction). Sáu arch test mới trong `TicketSystem.ArchitectureTests`, mỗi luật kèm kiểu mẫu sai. Template project test module (`tests/Modules`) và `InternalsVisibleTo` (`src/Modules`). Ticket này AI viết cả test lẫn code (người học giao trọn M0-08 đến M0-10), khác mode `pair-tdd` gốc.
**Vì sao làm thế này**: Mọi ticket sau chia sẻ một bộ công cụ nên test concurrency chạy cùng một cách. Luật kiến trúc viết thành hàm thuần trên tập kiểu để chứng minh được nó đỏ khi gặp kiểu sai; production code chưa có vi phạm nào để bắt. Cờ unsafe nằm hoàn toàn trong code test nên production không mang cơ chế sai.
**Phương án khác và vì sao không**: Dựng DB lại cho mỗi test (chậm); đọc cờ unsafe trong production (kéo cơ chế sai vào bản chạy thật); thư viện arch test như NetArchTest / ArchUnitNET (thêm phụ thuộc, khó chạy trên kiểu mẫu tự dựng; reflection đủ cho sáu luật); `System.Threading.Barrier` (chặn luồng).
**Test chứng minh, đỏ khi nào**: 14 lần cố ý phá code đều làm đúng test đỏ: collection thay bằng fixture mỗi class ⇒ `StartCount` là 2; bỏ `TablesToIgnore` của Respawn ⇒ mất bảng lịch sử migration; `TimeProvider.System` ⇒ giờ thật thay giờ giả; token ký sai khoá ⇒ 401; chạy tuần tự hoặc so le thay vì rào ⇒ `MaxInFlight` là 1 hoặc 4 thay vì 8; cờ unsafe trỏ về cơ chế đúng ⇒ không còn nhiều người thắng; log chữ thuần ⇒ lỗi parse JSON; bỏ `[Required]` ⇒ mã lỗi khác; publish sau commit ⇒ 500; không phát integration event ⇒ module thứ hai không ghi dòng nào; bỏ `[Authorize]` ⇒ 500 thay vì 401; aggregate cho claim hai lần ⇒ 200 thay vì 409. Sáu luật arch: mỗi luật có kiểu mẫu sai và test `*_rule_detects_*` khẳng định nó bị báo.
**Vấp ở đâu**:
- Tên bảng lịch sử migration thật là `__ef_migrations_history` (quy ước snake_case), không phải `__EFMigrationsHistory` như ticket ghi; Respawn phải bỏ qua cả hai tên ở mọi schema.
- xUnit v2: `CollectionDefinition` phải nằm trong assembly có test, nên mỗi project test tự khai báo một dòng.
- Controller public không nhận được command `internal` (CS0051): luật "chỉ module và controller là public" phải thêm ngoại lệ cho command / query / request / response của `.Application`.
- Test "không có rào" (tạo task rồi chạy ngay, không cổng) không phát hiện được vì action chờ 50 ms nên vẫn chồng lấn; chỉ phát hiện được kiểu so le.
- Project `TicketSystem.Testing` là thư viện nên phải đặt `IsTestProject=false`, nếu không `dotnet test` cố chạy nó và host test sập.
**Còn mở**:
- Luật `Domain/` không chạm hạ tầng chỉ quét chữ ký, field và biến cục bộ, không quét thân phương thức: `new SqlConnection()` không lộ ra chữ ký thì không bị bắt.
- Chưa có lần phá code riêng cho nhánh "handler lỗi ⇒ rollback cả hai module" (lần phá "publish sau commit" làm test đỏ sớm hơn, ở nhánh thành công).
- Ticket ghi `pair-tdd` nhưng người học chưa viết dòng code nào ở ticket này.

## 2026-12-01 — M0-09 Tooling và CI
**Làm gì**: `AnalysisLevel=latest-recommended` + `EnforceCodeStyleInBuild` ở `Directory.Build.props`, sửa hoặc cấu hình hết cảnh báo lộ ra (build 0 cảnh báo, vẫn `TreatWarningsAsErrors`). CI: bước `dotnet format --verify-no-changes`, `dotnet test` xuất trx + coverage Cobertura, upload artifact `test-results`. Mailpit trong `docker-compose.yml`, đóng câu Q31. `scripts/` (dev-up, dev-reset-db, test-concurrency, mỗi cái có `.ps1` và `.sh`), `backend/README.md`, `backend/http/` (health, OpenAPI). Phần cơ khí do Antigravity CLI (Mailpit, `.http`, Q31) và Copilot CLI (scripts, README) viết; subagent sửa cảnh báo; AI review và chạy thử.
**Vì sao làm thế này**: Format và báo cáo giao cho máy để không ai phải nhớ. Luật analyzer mặc định bỏ sót những lỗi như log tính tham số khi level tắt (CA1873), phương thức lẽ ra static (CA1822), mảng hằng cấp phát lại (CA1861). Chỉ tắt luật khi design đã quy định điều ngược lại, và ghi lý do cạnh luật.
**Phương án khác và vì sao không**: `#pragma` / `[SuppressMessage]` rải trong code (khó thấy, khó tìm); đổi tên `Result<T>.Success`, `Error`, `IEventHandler<T>` cho vừa luật (mâu thuẫn tên trong design); bỏ cả `insert_final_newline` (83/139 file đã có newline cuối, nên đổi cấu hình ít tốn hơn đổi 76 file); coverage làm cổng chặn (C-30).
**Test chứng minh, đỏ khi nào**: Làm bẩn một file (thụt lề sai, dòng trắng thừa) ⇒ `dotnet format --verify-no-changes` thoát mã 2 báo WHITESPACE, hoàn tác ⇒ mã 0. `test-concurrency` ở cả hai shell chỉ chạy đúng 2 test có `Category=Concurrency`, không chạy cả bộ. `dev-reset-db`: tạo bảng, reset ⇒ bảng biến mất, trả lời `no` ở lời nhắc ⇒ không đổi gì.
**Vấp ở đâu**:
- `psql --command` không nội suy biến `:name`, chỉ nội suy khi SQL đi qua stdin: bản script đầu (do Copilot CLI viết) hỏng ở lần chạy đầu, phải đổi sang pipe vào stdin.
- Cảnh báo CA1822 trên action `Boom` của controller test: biến thành `static` làm test đỏ vì MVC không định tuyến action tĩnh, nên giữ instance và tắt luật cho đúng file đó.
- Cổng 5432 / 6379 trên máy người học đã bị container khác chiếm: `dev-up` báo lỗi cổng; đặt `POSTGRES_PORT` / `REDIS_PORT` trong `.env` để chạy song song, nhưng script vẫn in cổng mặc định.
**Còn mở**:
- Người học chưa tự chạy README từ máy sạch.
- `dev-up` in cổng cố định thay vì đọc `.env`.
- `dev-reset-db` chưa chạy migration thật (chưa có migration, M1-01).

## 2026-12-02 — M1-01 Identity: đăng ký, đăng nhập, `/me`, contract vai trò, seed
**Làm gì**: Module thật đầu tiên theo khuôn M0. Domain `User` (aggregate, `Register` luôn ra `Customer`, `Provision` cho seed), value object `Email` (trim, chữ thường, kiểm định dạng), `Role`, `UserErrors`, domain event `UserRegistered`. Handler register / login / me theo bảng bước B7. `UserRepository` dịch `23505` của đúng index `ux_users_email` thành `EMAIL_TAKEN`. `Pbkdf2CredentialHasher` (PasswordHasher của ASP.NET Core, hash giả khi email lạ), `JwtAccessTokenIssuer` (HS256 bằng chính `JwtOptions`, claim `sub` + `jti`, 15 phút, không có `role`), `DatabaseUserRoleProvider` thay bản giữ chỗ fail-closed của M0-06. Cơ chế dùng chung: `IModuleMigration` + lệnh `migrate` + cờ `Database:MigrateOnStartup`, `IModuleSeeder` + lệnh `seed` (từ chối ở Production). Migration `AddUsers` kèm `REVOKE UPDATE, DELETE` cho `role_changes`; service `migrate` trong compose production. AI viết test và bản tham chiếu, người học gõ production code theo hướng dẫn.
**Vì sao làm thế này**: Token chỉ nói "ai gọi", vai trò đọc DB mỗi request nên thu quyền có hiệu lực ngay (BR-26); cache Redis chờ tới khi có luồng đổi vai trò (M2-04). Unique index là chốt chặn thật cho đăng ký song song, bước kiểm trước chỉ cho lỗi đẹp ở đường thường. Ba lối ra lỗi login giống hệt nhau, và hash vẫn chạy khi email lạ, để không lộ email nào tồn tại. Role provider dùng connection riêng vì authorization chạy trước khi handler mở unit of work.
**Phương án khác và vì sao không**: Vai trò trong claim (thu quyền chậm); chỉ kiểm email trong code (đua thì trùng); hai mã lỗi login khác nhau (dò được email); `INSERT` tay khi seed (bỏ qua luật domain); tự migrate khi khởi động ở mọi môi trường (nhiều instance tranh nhau); response nằm ở `Api/Responses` (controller public không dùng được kiểu internal, Application không được phụ thuộc Api).
**Test chứng minh, đỏ khi nào**: 37 test; khi dựng bản tham chiếu đã phá code 19 lần: bỏ dịch `23505` ⇒ 19/20 request song song ra 500; trả thêm `passwordHash` ⇒ lộ trường; đăng ký ra `Administrator` ⇒ sai vai trò; email lạ trả lỗi khác ⇒ 404 thay 401; đọc vai trò từ claim ⇒ `/me` thấy vai trò cũ; còn bản giữ chỗ ⇒ admin 403; ký sai khoá / issuer / thời hạn ⇒ token bị từ chối; seed không kiểm tồn tại ⇒ trùng; bỏ CHECK chữ thường / vai trò / REVOKE ⇒ test migration đỏ; bỏ `[MinLength(10)]` ⇒ 201 thay 400; không chữ thường hoá ⇒ 500 vì CHECK chặn; bỏ `[Authorize]` ở `me` ⇒ 404. Bỏ bước `EmailExistsAsync` thì không test nào đỏ: đúng như thiết kế, constraint mới là chốt chặn.
**Vấp ở đâu**:
- Test seed đỏ trên máy người học vì host test ở Development nạp user-secrets (có `Seed:Password`); `ApiFactory` giờ bỏ nguồn user-secrets để test không phụ thuộc máy.
- `[property: Required]` trên record positional làm mọi request 500; attribute phải đặt trên tham số.
- Migration sinh ra là class public và dính CA1861: `.editorconfig` đánh dấu `generated_code`, arch rule miễn `Infrastructure.Migrations`; dòng REVOKE viết tay sẽ mất nếu sinh lại migration.
- `dotnet ef` dùng `tests/TicketSystem.Testing` làm startup project (có gói Design, không đòi cấu hình host).
**Còn mở**:
- Câu review 2 mới nêu được constraint, chưa nêu vì sao giữ cả bước kiểm trước; câu 3 nhầm rằng DB chuẩn hoá chữ thường (thực ra domain chuẩn hoá, CHECK chỉ từ chối). Đáp án ở chat.
- Chưa có test đo thời gian (timing) giữa email lạ và sai mật khẩu.
- `REVOKE` chỉ là lớp chặn lỡ tay; bảo đảm thật cần tách role migration và role ứng dụng.
