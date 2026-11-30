output "elastic_ip" {
  description = "Point the domain A record here."
  value       = aws_eip.app.public_ip
}

output "instance_id" {
  value = aws_instance.app.id
}

output "deploy_role_arn" {
  description = "GitHub repository variable AWS_ROLE_ARN."
  value       = aws_iam_role.deploy.arn
}

output "backup_bucket" {
  value = aws_s3_bucket.backup.bucket
}

output "param_root" {
  description = "Runtime configuration lives under <param_root>/stack and <param_root>/app."
  value       = local.param_root
}
