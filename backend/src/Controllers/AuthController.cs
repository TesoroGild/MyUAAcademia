using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(IAuthService authService, IMapper mapper, IEmployeeInterface employeeInterface,
        IUserInterface userInterface, JwtService jwtService, IConfiguration configuration,
        IUserProgramService userProgramService, IEmployeeService employeeService) : ControllerBase
    {
        private readonly IAuthService _authService = authService;
        private readonly IMapper _mapper = mapper;
        private readonly IEmployeeInterface _employeeInterface = employeeInterface;
        private readonly IUserInterface _userInterface = userInterface;
        private readonly JwtService _jwtService = jwtService;
        private readonly IConfiguration _configuration = configuration;
        private readonly IUserProgramService _userProgramService = userProgramService;
        private readonly IEmployeeService _employeeService = employeeService;

        private StudentCoDto MapStudentWithPhase(Users user)
        {
            var dto = _mapper.Map<StudentCoDto>(user);
            var info = _userProgramService.GetPhaseInfo(user.PermanentCode);
            dto.Phase = info.Phase;
            dto.HasPendingResponse = info.HasPendingResponse;
            return dto;
        }

        private void SetSessionCookie(string token) =>
            Response.Cookies.Append("SESSION_ID", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddHours(2),
                Path = "/"
            });

        private void DeleteSessionCookie() =>
            Response.Cookies.Delete("SESSION_ID", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/"
            });

        private void DeleteResetCookie() =>
            Response.Cookies.Delete("RESET_TOKEN", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/api/Auth/reset"   // le même chemin que celui où le cookie est posé
            });

        [HttpPost("login")]
        [ProducesResponseType(200, Type = typeof(EmployeeCoDto))]
        [ProducesResponseType(400)]
        [EnableRateLimiting("auth")]
        public IActionResult Authenticate([FromBody] LoginCredentials loginCredentials)
        {
            if (loginCredentials == null) return BadRequest("Format invalide.");

            var auth = _authService.AuthenticateEmployee(loginCredentials);
            var userConnected = auth.Employee;

            if (userConnected == null)
            {
                return StatusCode(auth.StatusCode, new { message = auth.ErrorMessage });
            }
            else
            {
                // Mot de passe vérifié : on peut maintenant refuser selon l'état du compte (suspension, contrat)
                var access = _employeeService.CheckAccess(userConnected);
                if (access.IsDenied)
                    return this.Forbidden(access.DeniedCode!, access.Message!);

                var token = _jwtService.GenerateToken(userConnected.Code, access.Role, userConnected.IsDemo);

                Response.Cookies.Append("SESSION_ID", token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.None,
                    Expires = DateTimeOffset.UtcNow.AddHours(2),
                    Path = "/"
                });

                var userMapped = _mapper.Map<EmployeeCoDto>(userConnected);

                return Ok(userMapped);
            }
        }

        [HttpPost("login2")]
        [ProducesResponseType(200, Type = typeof(StudentCoDto))]
        [ProducesResponseType(400)]
        [EnableRateLimiting("auth")]
        public IActionResult AuthenticateStudent([FromBody] LoginCredentialsStudent loginCredentialsStudent)
        {
            if (loginCredentialsStudent == null) return BadRequest("Format invalide.");

            var auth = _authService.AuthenticateUser(loginCredentialsStudent);
            var userConnected = auth.User;

            if (userConnected == null)
            {
                return StatusCode(auth.StatusCode, new { message = auth.ErrorMessage });
            }
            else
            {
                var token = _jwtService.GenerateToken(userConnected.PermanentCode, userConnected.UserRole, userConnected.IsDemo);

                Response.Cookies.Append("SESSION_ID", token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.None,
                    Expires = DateTimeOffset.UtcNow.AddHours(2),
                    Path = "/"
                });

                return Ok(MapStudentWithPhase(userConnected));
            }
        }

        [HttpPost("demo-login")]
        [EnableRateLimiting("demo")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public IActionResult DemoLogin([FromBody] DemoLoginDto dto)
        {
            if (!_configuration.GetValue<bool>("Demo:Enabled")) return NotFound();
            if (dto is null || string.IsNullOrWhiteSpace(dto.Role))
                return BadRequest(new { message = "Rôle démo manquant." });

            // Liste blanche dans DemoAccounts : le client n'envoie jamais de code
            var code = DemoAccounts.Resolve(dto.Role.Trim(), dto.Account);
            if (code is null) return BadRequest(new { message = "Compte démo inconnu." });

            var employee = _employeeInterface.GetEmployee(code);
            if (employee is { IsDemo: true })
            {
                var access = _employeeService.CheckAccess(employee);
                if (access.IsDenied)
                    return this.Forbidden(access.DeniedCode!, access.Message!);

                SetSessionCookie(_jwtService.GenerateToken(employee.Code, access.Role, employee.IsDemo));
                return Ok(_mapper.Map<EmployeeCoDto>(employee));
            }

            var student = _userInterface.GetUser(code);
            if (student is { IsDemo: true })
            {
                SetSessionCookie(_jwtService.GenerateToken(student.PermanentCode, student.UserRole, student.IsDemo));
                return Ok(MapStudentWithPhase(student));
            }

            // Code connu mais compte absent ou non démo : on ne l'ouvre jamais
            return NotFound();
        }

        [HttpPost("prelogin")]
        [ProducesResponseType(200, Type = typeof(EmployeeCoDto))]
        [ProducesResponseType(400)]
        [EnableRateLimiting("auth")]
        public IActionResult AuthenticateUserForReset([FromBody] ResetCredentialsDto resetCredentials)
        {
            if (resetCredentials == null) return BadRequest("Format invalide.");

            var user = _employeeInterface.GetEmployeeForReset(resetCredentials);

            if (user == null)
            {
                return StatusCode(400, new { message = "Identifiants invalides." });
            }
            else
            {
                if (user is { IsDemo : true }) 
                {
                    return this.Forbidden(ForbiddenCodes.DemoAccount, "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié.");
                } 
                else
                {
                    var resetToken = _jwtService.GenerateResetToken(user.Code, user.UserRole);

                    Response.Cookies.Append("RESET_TOKEN", resetToken, new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.None,
                        Expires = DateTimeOffset.UtcNow.AddMinutes(10),
                        Path = "/api/Auth/reset"
                    });

                    var userMapped = _mapper.Map<EmployeeCoDto>(user);

                    return Ok(userMapped);
                }
            }
        }

        [HttpPost("prelogin2")]
        [ProducesResponseType(200, Type = typeof(EmployeeCoDto))]
        [ProducesResponseType(400)]
        [EnableRateLimiting("auth")]
        public IActionResult AuthenticateUser1ForReset([FromBody] ResetCredentialsDto resetCredentials)
        {
            if (resetCredentials == null) return BadRequest("Format invalide.");

            var user = _userInterface.GetUserForReset(resetCredentials);

            if (user == null)
            {
                return StatusCode(400, new { message = "Identifiants invalides." });
            }
            else
            {
                if (user is { IsDemo: true })
                {
                    return this.Forbidden(ForbiddenCodes.DemoAccount, "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié.");
                }
                else
                {
                    var resetToken = _jwtService.GenerateResetToken(user.PermanentCode, user.UserRole);

                    Response.Cookies.Append("RESET_TOKEN", resetToken, new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.None,
                        Expires = DateTimeOffset.UtcNow.AddMinutes(10),
                        Path = "/api/Auth/reset"
                    });

                    var userMapped = _mapper.Map<StudentCoDto>(user);

                    return Ok(userMapped);
                }
            }
        }

        [HttpPost("logout")]
        [ProducesResponseType(200, Type = typeof(bool))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Director)}, {nameof(UserRole.Professor)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Cashier)}, {nameof(UserRole.Student)}")]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("SESSION_ID", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/",
                Expires = DateTime.UtcNow.AddDays(-1)
            });

            return Ok(true);
        }

        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Cashier)}, {nameof(UserRole.Professor)}, {nameof(UserRole.Student)}")]
        [HttpGet("reconnect")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public IActionResult GetCurrentUser()
        {
            var code = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var currenEmployee = _employeeInterface.GetEmployee(code);

            if (currenEmployee == null)
            {
                var currentStudent = _userInterface.GetUser(code);

                if (currentStudent != null)
                {
                    return Ok(MapStudentWithPhase(currentStudent));
                }

                ModelState.AddModelError("", "Erreur lors de la tentative de connection!");
                return Unauthorized("Informations invalides.");
            }
            else
            {
                // Une session ouverte ne survit pas à une suspension ni à la fin d'un contrat
                var access = _employeeService.CheckAccess(currenEmployee);
                if (access.IsDenied)
                {
                    DeleteSessionCookie();
                    return this.Forbidden(access.DeniedCode!, access.Message!);
                }

                // Rôle changé depuis l'émission du jeton (nouveau contrat commencé) : nouveau jeton
                if (User.FindFirstValue(ClaimTypes.Role) != access.Role.ToString())
                    SetSessionCookie(_jwtService.GenerateToken(currenEmployee.Code, access.Role, currenEmployee.IsDemo));

                var userMapped = _mapper.Map<EmployeeCoDto>(currenEmployee);
                return Ok(userMapped);
            }
        }


        //UPDATE
        [HttpPut("reset/password")]
        [ProducesResponseType(200, Type = typeof(bool))]
        [ProducesResponseType(400)]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> UpdatePassword([FromBody] ResetPasswordCredentials resetPasswordCredentials)
        {
            if (resetPasswordCredentials == null || string.IsNullOrWhiteSpace(resetPasswordCredentials.NewPwd))
                return BadRequest(new { success = false, message = "Format invalide." });

            if (!PasswordPolicy.IsValid(resetPasswordCredentials.NewPwd))
                return BadRequest(new { success = false, message = PasswordPolicy.Message });

            string token = Request.Cookies["RESET_TOKEN"];

            if (string.IsNullOrEmpty(token))
                return Unauthorized(new { message = "Action non autorisée." });

            try
            {
                var handler = new JwtSecurityTokenHandler();
                var validationParams = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["ResetKey"])),
                    ValidateIssuer = true,
                    ValidIssuer = _configuration["ResetIssuer"],
                    ValidateAudience = true,
                    ValidAudience = _configuration["ResetIssuer"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                var principal = handler.ValidateToken(token, validationParams, out _);
                var userCodeFromToken = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? principal.FindFirstValue("sub");

                if (string.IsNullOrEmpty(userCodeFromToken))
                    return Unauthorized(new { message = "Token invalide." });

                if (principal.FindFirstValue(ClaimTypes.Role) == nameof(UserRole.Student))
                    return Unauthorized(new { message = "Token invalide." });

                if (_employeeInterface.GetEmployee(userCodeFromToken) is { IsDemo: true })
                    return this.Forbidden(ForbiddenCodes.DemoAccount,
                        "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié.");

                var hashedPwd = _authService.HashPassword(userCodeFromToken, resetPasswordCredentials.NewPwd);

                resetPasswordCredentials.UserCode = userCodeFromToken;
                resetPasswordCredentials.NewPwd = hashedPwd;

                var res = await _employeeInterface.UpdatePasswordAsync(resetPasswordCredentials);

                if (res <= 0) return StatusCode(500, new { message = "Échec de la mise à jour." });

                DeleteResetCookie();

                return Ok(new { message = "Mot de passe mis à jour avec succès." });
            }
            catch (SecurityTokenExpiredException)
            {
                return Unauthorized(new { message = "Token expiré." });
            }
            catch (Exception)
            {
                return Unauthorized(new { message = "Token invalide." });
            }
        }

        [HttpPut("reset/password2")]
        [ProducesResponseType(200, Type = typeof(bool))]
        [ProducesResponseType(400)]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> UpdatePassword2([FromBody] ResetPasswordCredentials resetPasswordCredentials)
        {
            if (resetPasswordCredentials == null || string.IsNullOrWhiteSpace(resetPasswordCredentials.NewPwd))
                return BadRequest(new { success = false, message = "Format invalide." });

            if (!PasswordPolicy.IsValid(resetPasswordCredentials.NewPwd))
                return BadRequest(new { success = false, message = PasswordPolicy.Message });

            string token = Request.Cookies["RESET_TOKEN"];

            if (string.IsNullOrEmpty(token))
                return Unauthorized(new { message = "Action non autorisée." });

            try
            {
                var handler = new JwtSecurityTokenHandler();
                var validationParams = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["ResetKey"])),
                    ValidateIssuer = true,
                    ValidIssuer = _configuration["ResetIssuer"],
                    ValidateAudience = true,
                    ValidAudience = _configuration["ResetIssuer"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                var principal = handler.ValidateToken(token, validationParams, out _);
                var userCodeFromToken = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? principal.FindFirstValue("sub");

                if (string.IsNullOrEmpty(userCodeFromToken))
                    return Unauthorized(new { message = "Token invalide." });

                if (principal.FindFirstValue(ClaimTypes.Role) != nameof(UserRole.Student))
                    return Unauthorized(new { message = "Token invalide." });

                if (_userInterface.GetUser(userCodeFromToken) is { IsDemo: true })
                    return this.Forbidden(ForbiddenCodes.DemoAccount,
                        "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié.");

                var hashedPwd = _authService.HashPassword(userCodeFromToken, resetPasswordCredentials.NewPwd);

                resetPasswordCredentials.UserCode = userCodeFromToken;
                resetPasswordCredentials.NewPwd = hashedPwd;

                var res = await _userInterface.UpdatePasswordAsync(resetPasswordCredentials);

                if (res <= 0) return StatusCode(500, new { message = "Échec de la mise à jour." });

                DeleteResetCookie();

                return Ok(new { message = "Mot de passe mis à jour avec succès." });
            }
            catch (SecurityTokenExpiredException)
            {
                return Unauthorized(new { message = "Token expiré." });
            }
            catch (Exception)
            {
                return Unauthorized(new { message = "Token invalide." });
            }
        }
    }
}
