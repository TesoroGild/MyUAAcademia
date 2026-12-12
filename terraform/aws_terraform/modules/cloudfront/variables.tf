# modules/cloudfront/variables.tf
variable "name_prefix" {
  type = string
}

variable "s3_bucket_regional_domain_name" {
  type = string
}

variable "eb_cname" {
  type = string
}

variable "origin_verify_secret" {
  type        = string
  sensitive   = true
  description = "Valeur envoyée à l'API dans l'en-tête X-Origin-Verify"
}

variable "tags" {
  type    = map(string)
  default = {}
}