# M0-10: CI/CD và deploy lên EC2 — image GHCR, Terraform, OIDC + SSM, Caddy

Mode: ai-implements
Status: done
Blocked by: M0-04
Traces to: —
Concurrency: —
Branch: m0-10-cicd-deploy

## Mục tiêu
Merge vào `main` là tự lên `https://<domain>` qua CI, để mọi ticket sau lộ lỗi tích hợp (TLS, proxy,
cấu hình, migration) ngay khi merge thay vì dồn đến M4.

## Phạm vi
AI viết phần này; người học review và chạy các bước cần tài khoản của mình bằng `scripts/setup-production.sh`.

**Trong:**
- `backend/Dockerfile` (chiseled, non-root), forwarded headers trong host.
- `deploy/`: compose production, Caddyfile, `deploy.sh` (kèm rollback), `backup.sh`.
- `infra/terraform/`: EC2, Elastic IP, security group, IAM (instance + OIDC deploy role), bucket backup, budget.
- Workflow: build image trên PR, `deploy.yml` (tự động sau CI trên `main`, chạy tay để rollback), `infra.yml`.
- Wizard `scripts/setup-production.sh`.

**Ngoài:**
- `/health/live` + `/health/ready` (M0-07); khi đó smoke test đổi sang `/health/ready`.
- Service `migrate` trong compose: thêm khi có migration thật đầu tiên (M1-01).
- Nhiều instance sau load balancer.

## Đọc trước
- [ADR-0020](../../../docs/adr/0020-single-ec2-compose-deployment.md).
- [`architecture.md`](../../../docs/design/architecture.md) — mục "Triển khai".
- [`building-blocks.md`](../../../docs/design/building-blocks.md) — mục "B14 — Persistence foundation" (migration).

## Test
Ticket `ai-implements`: không có test đỏ. Đã kiểm ở local:

| Kiểm | Kết quả mong đợi |
|---|---|
| `docker build` image | Thành công |
| Compose production với `DOMAIN=localhost` | `https://localhost:<port>/health` trả 200; HTTP chuyển sang HTTPS; Postgres / Redis không publish port |
| `deploy.sh good` rồi `deploy.sh missing` (registry local, `aws` giả) | Lần hai exit 1, tự quay về `good`, site vẫn trả `Healthy` |
| `terraform fmt -check`, `terraform validate` | Xanh |
| `actionlint` (kèm shellcheck) | Không lỗi |

## Câu hỏi review
1. Vì sao role deploy chỉ assume được từ environment `production`, không phải từ mọi workflow của repo?
2. Vì sao mật khẩu Postgres được sinh một lần và không bao giờ ghi đè?
3. Load test M3 vì sao không chạy trên máy này?

## Done khi
- [x] Merge một PR ⇒ `deploy` xanh ⇒ `https://<domain>/health/ready` trả 200 với chứng chỉ Let's Encrypt (từ M0-07 đổi từ `/health`)
- [x] Phép thử âm tính: chạy `deploy` tay với SHA chưa có image ⇒ workflow đỏ, site vẫn chạy bản cũ
- [x] Reboot EC2 ⇒ stack tự lên lại
- [x] Chạy `ticketsystem-backup.service` tay ⇒ có file dump trong bucket backup
- [x] Từ ngoài: port 22, 5432, 6379 đóng
- [x] Budget đã tạo; instance có CPU credit `standard`
