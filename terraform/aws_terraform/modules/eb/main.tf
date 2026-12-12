# Roles
resource "aws_iam_role" "eb_ec2_role" {
  name = "${var.app_name}-eb-ec2-role"

  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Action    = "sts:AssumeRole"
      Effect    = "Allow"
      Principal = { Service = "ec2.amazonaws.com" }
    }]
  })
}

resource "aws_iam_role_policy_attachment" "eb_ec2_web" {
  role       = aws_iam_role.eb_ec2_role.name
  policy_arn = "arn:aws:iam::aws:policy/AWSElasticBeanstalkWebTier"
}

resource "aws_iam_role_policy_attachment" "eb_ec2_ecr" {
  role       = aws_iam_role.eb_ec2_role.name
  policy_arn = "arn:aws:iam::aws:policy/AmazonEC2ContainerRegistryReadOnly"
}

resource "aws_iam_role_policy_attachment" "eb_ec2_ssm" {
  role       = aws_iam_role.eb_ec2_role.name
  policy_arn = "arn:aws:iam::aws:policy/AmazonSSMManagedInstanceCore"
}

resource "aws_iam_instance_profile" "eb_ec2_profile" {
  name = "${var.app_name}-eb-ec2-profile"
  role = aws_iam_role.eb_ec2_role.name
}

resource "aws_iam_role" "eb_service_role" {
  name = "${var.app_name}-eb-service-role"

  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Action    = "sts:AssumeRole"
      Effect    = "Allow"
      Principal = { Service = "elasticbeanstalk.amazonaws.com" }
    }]
  })
}

resource "aws_iam_role_policy_attachment" "eb_service_enhanced" {
  role       = aws_iam_role.eb_service_role.name
  policy_arn = "arn:aws:iam::aws:policy/service-role/AWSElasticBeanstalkEnhancedHealth"
}

resource "aws_iam_role_policy_attachment" "eb_service_managed" {
  role       = aws_iam_role.eb_service_role.name
  policy_arn = "arn:aws:iam::aws:policy/service-role/AWSElasticBeanstalkService"
}

# Instance
resource "aws_elastic_beanstalk_application" "this" {
  name        = var.app_name
  description = "Application ${var.app_name} managée par Terraform"

  tags = var.tags
}

resource "aws_elastic_beanstalk_environment" "this" {
  name                = "${var.app_name}-back-eb-env"
  application         = aws_elastic_beanstalk_application.this.name
  solution_stack_name = var.solution_stack_name

  setting {
    namespace = "aws:ec2:vpc"
    name      = "VPCId"
    value     = var.vpc_id
  }

  setting {
    namespace = "aws:ec2:vpc"
    name      = "Subnets"
    value     = var.subnet_id
  }

  setting {
    namespace = "aws:autoscaling:launchconfiguration"
    name      = "InstanceType"
    value     = var.instance_type
  }

  setting {
    namespace = "aws:autoscaling:launchconfiguration"
    name      = "SecurityGroups"
    value     = var.security_group_id
  }

  # Sans cette option, EB attache aussi son groupe de sécurité par défaut, qui ouvre les ports 80 et 22
  # à tout Internet : notre groupe (port 80 réservé à CloudFront, SSH depuis notre IP) serait contourné.
  setting {
    namespace = "aws:autoscaling:launchconfiguration"
    name      = "DisableDefaultEC2SecurityGroup"
    value     = "true"
  }

  setting {
    namespace = "aws:autoscaling:launchconfiguration"
    name      = "IamInstanceProfile"
    value     = aws_iam_instance_profile.eb_ec2_profile.name
  }

  # setting {
  #   namespace = "aws:autoscaling:asg"
  #   name      = "MinSize"
  #   value     = var.min_instances
  # }

  # setting {
  #   namespace = "aws:autoscaling:asg"
  #   name      = "MaxSize"
  #   value     = var.max_instances
  # }

  setting {
    namespace = "aws:elasticbeanstalk:environment"
    name      = "EnvironmentType"
    value     = var.environment_type
  }

  setting {
    namespace = "aws:elasticbeanstalk:environment"
    name      = "ServiceRole"
    value     = aws_iam_role.eb_service_role.arn
  }

  #aws:elasticbeanstalk:application:environment
  setting {
    namespace = "aws:elasticbeanstalk:application:environment"
    name      = "DATABASE_URL"
    value     = "Host=${var.rds_endpoint};Database=${var.rds_db_name};Username=${var.rds_username};Password=${var.rds_password}"
  }

  setting {
    namespace = "aws:elasticbeanstalk:application:environment"
    name      = "ASPNETCORE_URLS"
    value     = "http://+:8080"
  }

  setting {
    namespace = "aws:elasticbeanstalk:application:environment"
    name      = "AWS_SECRETS_ENABLED"
    value     = "true"
  }

  # CloudFront puis nginx d'Elastic Beanstalk : deux proxys devant l'API, pour lire la vraie IP du visiteur
  setting {
    namespace = "aws:elasticbeanstalk:application:environment"
    name      = "ForwardedHeaders__ForwardLimit"
    value     = "2"
  }

  # Connexion démo : désactivée par défaut dans appsettings.json, activée ici pour la démo AWS
  setting {
    namespace = "aws:elasticbeanstalk:application:environment"
    name      = "Demo__Enabled"
    value     = "true"
  }

  # Vérification de l'en-tête d'origine : présente seulement quand enforce_origin_verify = true
  dynamic "setting" {
    # for_each sur un booléen : Terraform refuse une valeur sensible comme for_each
    for_each = var.enforce_origin_verify ? [1] : []
    content {
      namespace = "aws:elasticbeanstalk:application:environment"
      name      = "OriginVerify__Secret"
      value     = var.origin_verify_secret
    }
  }

  tags = var.tags
}

resource "aws_iam_policy" "eb_secrets_read" {
  name = "${var.app_name}-secrets-read"

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect = "Allow"
      Action = "secretsmanager:GetSecretValue"
      Resource = [
        "arn:aws:secretsmanager:us-east-1:*:secret:myua-secrets-*"
      ]
    }]
  })
}

resource "aws_iam_role_policy_attachment" "eb_ec2_secrets" {
  role       = aws_iam_role.eb_ec2_role.name
  policy_arn = aws_iam_policy.eb_secrets_read.arn
}