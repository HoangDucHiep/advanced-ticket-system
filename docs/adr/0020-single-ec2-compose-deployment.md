---
id: 0020
title: Triển khai trên một EC2 bằng Docker Compose; GitHub Actions deploy qua OIDC + SSM
status: accepted
date: 2026-11-30
Related: ADR-0008, ADR-0012
---

# Triển khai trên một EC2 bằng Docker Compose; GitHub Actions deploy qua OIDC + SSM

Chi tiết: [`docs/design/architecture.md`](../design/architecture.md) mục "Triển khai".

## Context

Mỗi ticket từ M0-05 trở đi nên chạy được trên môi trường thật ngay sau khi merge, để lỗi tích hợp (TLS,
reverse proxy, cấu hình, migration) lộ ra sớm thay vì dồn đến lúc ra mắt (M4). Ràng buộc:

- Tài khoản AWS **Free plan**: credit 100–200 USD trong 6 tháng, chỉ dùng được một số loại máy, hết hạn
  thì AWS đóng tài khoản nếu không nâng cấp.
- Repo public: không được có khoá AWS hay mật khẩu trong repo, Actions log hoặc Terraform state.
- Hệ thống cần Postgres (có `btree_gist`), Redis và HTTPS trên domain riêng đã mua.

## Decision

| Hạng mục | Quyết định |
|---|---|
| Topology | **Một EC2 `t3.small`** (2 GB, Amazon Linux 2023), Docker Compose chạy Caddy, API, Postgres, Redis. Port DB / Redis không mở ra ngoài |
| Hạ tầng | **Terraform** (`infra/terraform/`), state ở S3 với khoá S3-native (`use_lockfile`) |
| Image | Build trên GitHub Actions, đẩy lên **GHCR** với tag = git SHA; image runtime chiseled, non-root |
| TLS | **Caddy** tự xin và gia hạn chứng chỉ Let's Encrypt; API chỉ lộ ra mạng Docker nội bộ, tin `X-Forwarded-*` từ Caddy |
| Deploy | **GitHub OIDC** lấy quyền AWS tạm thời; **SSM Run Command** chạy `deploy/deploy.sh <sha>` trên máy. Không có port 22, không có khoá lâu dài |
| Phạm vi quyền | Role deploy chỉ được assume từ environment `production` của repo này; chỉ được `SendCommand` lên đúng instance đó |
| Bí mật runtime | SSM Parameter Store (`/ticketsystem/prod/stack/*` cho compose, `/ticketsystem/prod/app/*` cho ứng dụng); `deploy.sh` ghi ra file quyền 600 trên máy |
| Rollback | `deploy.sh` kiểm `/health/ready` sau khi lên; thất bại thì chạy lại tag tốt gần nhất. Rollback tay = chạy lại workflow với SHA cũ |
| Migration | Áp tường minh trong bước deploy, trước khi bật bản mới (B14); không tự migrate khi khởi động |
| Backup | `pg_dump` hằng đêm lên S3, giữ 7 ngày |
| Chi phí | Khoảng 20 USD/tháng trừ vào credit; AWS Budget cảnh báo ở 5 USD thực tế và 15 USD dự báo; CPU credit `standard` để không phát sinh phí burst |

## Considered Options

| Phương án | Vì sao không chọn |
|---|---|
| RDS + ElastiCache | 50–80 USD/tháng, đốt hết credit Free plan trong 2–3 tháng; dự án học chưa cần failover |
| ECS Fargate + ALB | ALB riêng đã ~16 USD/tháng; thêm task definition, service, target group trong khi chỉ có một instance |
| SSH từ Actions | Phải mở port 22 và lưu private key sống lâu trong GitHub Secrets |
| Access key IAM trong GitHub Secrets | Khoá lâu dài, lộ là mất tài khoản; OIDC cho token hết hạn sau vài phút |
| ECR | Thêm IAM pull và chi phí lưu trữ; repo public nên GHCR public là đủ |
| Nginx + certbot | Thêm cron gia hạn và cấu hình TLS tay; Caddy làm sẵn |
| `t3.micro` (1 GB) | Không đủ RAM cho .NET + Postgres + Redis cùng lúc |
| Init script cho `btree_gist` | Lệch với test (Testcontainers không chạy init script); extension do migration tạo (B14) |

## Consequences

- Một máy là điểm chết duy nhất: máy hỏng thì dịch vụ dừng đến khi dựng lại (`terraform apply` + khôi
  phục backup). Chấp nhận được với dự án học.
- Demo nhiều instance (rate limit Redis dùng chung, M3-04) làm bằng nhiều container API trên cùng máy;
  nhiều EC2 sau ALB là câu hỏi còn mở về chi phí.
- Load test (M3) **không** chạy trên máy này: `t3.small` với CPU credit `standard` bị bóp khi hết credit,
  số đo sẽ sai. M3 đo trên máy local và ghi rõ điều kiện đo.
- Free plan hết hạn sau 6 tháng hoặc khi hết credit. Trước đó: nâng cấp tài khoản, hoặc tải backup rồi
  `terraform destroy`; dựng lại chỉ cần Terraform và `scripts/setup-production.sh`.
- Thêm một nơi giữ cấu hình (SSM). Thiết lập mới của ứng dụng (JWT, Stripe) phải được tạo ở
  `/ticketsystem/prod/app/` trước khi deploy bản dùng nó.
