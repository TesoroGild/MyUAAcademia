variable "my_ip" {
  type        = string
  description = "Ton IP publique actuelle, pour l'accès SSH"
}

variable "enforce_origin_verify" {
  type        = bool
  default     = false
  description = "Allume la vérification de X-Origin-Verify par l'API. À passer à true seulement quand CloudFront envoie déjà l'en-tête (distribution « Deployed »)."
}
