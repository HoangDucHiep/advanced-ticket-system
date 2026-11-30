terraform {
  required_version = ">= 1.10"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.0"
    }
  }

  # Partial configuration: bucket, key and region come from backend.hcl (see backend.hcl.example).
  # use_lockfile = S3-native state locking, no DynamoDB table needed.
  backend "s3" {}
}

provider "aws" {
  region = var.region

  default_tags {
    tags = {
      App       = var.app
      ManagedBy = "terraform"
    }
  }
}

data "aws_caller_identity" "current" {}
