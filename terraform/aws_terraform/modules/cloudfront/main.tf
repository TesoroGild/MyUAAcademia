resource "aws_cloudfront_origin_access_control" "s3_oac" {
  name                              = "${var.name_prefix}-s3-oac"
  origin_access_control_origin_type = "s3"
  signing_behavior                  = "always"
  signing_protocol                  = "sigv4"
}

resource "aws_cloudfront_function" "spa_fallback" {
  name    = "${var.name_prefix}-spa-fallback"
  runtime = "cloudfront-js-2.0"
  comment = "Réécrit les routes SPA vers index.html, sans toucher /api ou /swagger"
  publish = true
  code    = <<-EOF
    function handler(event) {
      var request = event.request;
      var uri = request.uri;

      // Si l'URI n'a pas d'extension de fichier (ex: /dashboard), on la réécrit vers index.html
      if (!uri.includes('.')) {
        request.uri = '/index.html';
      }
      return request;
    }
  EOF
}

# EN-TÊTES DE SÉCURITÉ
# Front (S3) : CSP + HSTS + protections du navigateur.
# Même politique que frontend/app/vercel.json, sauf connect-src : ici l'API est sur la même origine (/api/*).
resource "aws_cloudfront_response_headers_policy" "front_security" {
  name    = "${var.name_prefix}-front-security-headers"
  comment = "CSP, HSTS et protections du navigateur pour le front"

  security_headers_config {
    content_security_policy {
      content_security_policy = "default-src 'self'; script-src 'self' https://gc.zgo.at; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob: https://flowbite.s3.amazonaws.com https://purecatamphetamine.github.io; font-src 'self' data:; connect-src 'self' https://*.goatcounter.com; frame-src 'self' blob:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'"
      override                = true
    }

    strict_transport_security {
      access_control_max_age_sec = 31536000
      include_subdomains         = true
      override                   = true
    }

    content_type_options {
      override = true
    }

    frame_options {
      frame_option = "DENY"
      override     = true
    }

    referrer_policy {
      referrer_policy = "strict-origin-when-cross-origin"
      override        = true
    }
  }

  custom_headers_config {
    items {
      header   = "Permissions-Policy"
      value    = "camera=(), microphone=(), geolocation=()"
      override = true
    }
  }
}

# API et Swagger : pas de CSP (Swagger UI utilise des scripts inline, et une réponse JSON n'en a pas besoin),
# mais HTTPS imposé (HSTS) et pas de devinette du type de contenu.
resource "aws_cloudfront_response_headers_policy" "api_security" {
  name    = "${var.name_prefix}-api-security-headers"
  comment = "HSTS et nosniff pour /api et /swagger"

  security_headers_config {
    strict_transport_security {
      access_control_max_age_sec = 31536000
      include_subdomains         = true
      override                   = true
    }

    content_type_options {
      override = true
    }
  }
}

resource "aws_cloudfront_distribution" "this" {
  enabled             = true
  default_root_object = "index.html"
  price_class         = "PriceClass_100"

  # ORIGINE 1 : le bucket S3 (front)
  origin {
    domain_name              = var.s3_bucket_regional_domain_name
    origin_id                = "s3-front"
    origin_access_control_id = aws_cloudfront_origin_access_control.s3_oac.id
  }

  # ORIGINE 2 : l'environnement EB (back)
  origin {
    domain_name = var.eb_cname
    origin_id   = "eb-back"

    # Prouve à l'API que la requête vient de notre distribution (le visiteur ne voit jamais cet en-tête)
    custom_header {
      name  = "X-Origin-Verify"
      value = var.origin_verify_secret
    }

    custom_origin_config {
      http_port              = 80
      https_port             = 443
      origin_protocol_policy = "http-only"
      origin_ssl_protocols   = ["TLSv1.2"]
    }
  }

  # BEHAVIOR PAR DÉFAUT : tout ce qui n'est pas /api/* va au front (S3)
  default_cache_behavior {
    target_origin_id       = "s3-front"
    viewer_protocol_policy = "redirect-to-https"
    allowed_methods        = ["GET", "HEAD"]
    cached_methods         = ["GET", "HEAD"]

    cache_policy_id            = data.aws_cloudfront_cache_policy.caching_optimized.id
    response_headers_policy_id = aws_cloudfront_response_headers_policy.front_security.id

    function_association {
      event_type   = "viewer-request"
      function_arn = aws_cloudfront_function.spa_fallback.arn
    }
  }

  # BEHAVIOR SPÉCIFIQUE : /api/* va au back (EB)
  ordered_cache_behavior {
    path_pattern           = "/api/*"
    target_origin_id       = "eb-back"
    viewer_protocol_policy = "redirect-to-https"
    allowed_methods        = ["GET", "HEAD", "OPTIONS", "PUT", "POST", "PATCH", "DELETE"]
    cached_methods         = ["GET", "HEAD"]

    cache_policy_id            = data.aws_cloudfront_cache_policy.caching_disabled.id
    origin_request_policy_id   = data.aws_cloudfront_origin_request_policy.all_viewer.id
    response_headers_policy_id = aws_cloudfront_response_headers_policy.api_security.id
  }

  # BEHAVIOR SPÉCIFIQUE : /swagger/* va a la doc swagger
  ordered_cache_behavior {
    path_pattern           = "/swagger/*"
    target_origin_id       = "eb-back"
    viewer_protocol_policy = "redirect-to-https"
    allowed_methods        = ["GET", "HEAD", "OPTIONS"]
    cached_methods         = ["GET", "HEAD"]

    cache_policy_id            = data.aws_cloudfront_cache_policy.caching_disabled.id
    origin_request_policy_id   = data.aws_cloudfront_origin_request_policy.all_viewer.id
    response_headers_policy_id = aws_cloudfront_response_headers_policy.api_security.id
  }

  custom_error_response {
    error_code         = 403
    response_code      = 200
    response_page_path = "/index.html"
  }

  custom_error_response {
    error_code         = 404
    response_code      = 200
    response_page_path = "/index.html"
  }

  restrictions {
    geo_restriction {
      restriction_type = "none"
    }
  }

  viewer_certificate {
    cloudfront_default_certificate = true # ← utilise le certif *.cloudfront.net fourni gratuitement
  }

  tags = var.tags
}

data "aws_cloudfront_cache_policy" "caching_optimized" {
  name = "Managed-CachingOptimized"
}

data "aws_cloudfront_cache_policy" "caching_disabled" {
  name = "Managed-CachingDisabled"
}

data "aws_cloudfront_origin_request_policy" "all_viewer" {
  name = "Managed-AllViewer"
}