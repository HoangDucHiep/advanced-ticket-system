variable "app" {
  description = "Name used for tags, resource names and the SSM parameter root."
  type        = string
  default     = "ticketsystem"
}

variable "region" {
  description = "AWS region. Singapore is the closest region to Vietnam."
  type        = string
  default     = "ap-southeast-1"
}

variable "domain" {
  description = "Public domain served by Caddy, e.g. tickets.example.com."
  type        = string
}

variable "instance_type" {
  description = "t3.small (2 GB) is on the AWS Free plan list and fits API + Postgres + Redis + Caddy."
  type        = string
  default     = "t3.small"
}

variable "root_volume_gb" {
  description = "Root EBS volume size (gp3)."
  type        = number
  default     = 20
}

variable "github_repo" {
  description = "owner/name of the repository allowed to deploy through OIDC."
  type        = string
  default     = "HoangDucHiep/advanced-ticket-system"
}

variable "github_environment" {
  description = "GitHub Actions environment whose jobs may assume the deploy role."
  type        = string
  default     = "production"
}

variable "create_github_oidc_provider" {
  description = "Set to false if the account already has the token.actions.githubusercontent.com provider."
  type        = bool
  default     = true
}

variable "alert_email" {
  description = "Receives AWS Budget alerts."
  type        = string
}

variable "budget_limit_usd" {
  description = "Monthly budget; alerts at 5 USD actual and at 100 percent forecasted."
  type        = number
  default     = 15
}

variable "route53_zone_id" {
  description = "Optional. When set, Terraform creates the A record; otherwise create it at the registrar."
  type        = string
  default     = ""
}
