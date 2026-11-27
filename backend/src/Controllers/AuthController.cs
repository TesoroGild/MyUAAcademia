using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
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
        IUserProgramService userProgramService) : ControllerBase
    {
        private readonly IAuthService _authService = authService;
        private readonly IMapper _mapper = mapper;
        private readonly IEmployeeInterface _employeeInterface = employeeInterface;
        private readonly IUserInterface _userInterface = userInterface;
        private readonly JwtService _jwtService = jwtService;
        private readonly IConfiguration _configuration = configuration;
        private readonly IUserProgramService _userProgramService = userProgramService;

        //CREATE
        [HttpPost("login")]
        [ProducesResponseType(200, Type = typeof(EmployeeCoDto))]
        [ProducesResponseType(400)]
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
                var token = _jwtService.GenerateToken(userConnected.Code, userConnected.UserRole, userConnected.IsDemo);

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

                var userMapped = _mapper.Map<StudentCoDto>(userConnected);
                userMapped.NeedsProgramChoice = _userProgramService.NeedsProgramChoice(userConnected.PermanentCode);

                return Ok(userMapped);
            }
        }

        [HttpPost("prelogin")]
        [ProducesResponseType(200, Type = typeof(EmployeeCoDto))]
        [ProducesResponseType(400)]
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
                    return StatusCode(StatusCodes.Status403Forbidden, new
                    {
                        code = resetCredentials.Code,
                        message = "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié."
                    });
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
                    return StatusCode(StatusCodes.Status403Forbidden, new
                    {
                        code = resetCredentials.Code,
                        message = "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié."
                    });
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
                    var currentStudentMapped = _mapper.Map<StudentCoDto>(currentStudent);
                    currentStudentMapped.NeedsProgramChoice = _userProgramService.NeedsProgramChoice(currentStudent.PermanentCode);
                    return Ok(currentStudentMapped);
                }

                ModelState.AddModelError("", "Erreur lors de la tentative de connection!");
                return Unauthorized("Informations invalides.");
            }
            else
            {
                var userMapped = _mapper.Map<EmployeeCoDto>(currenEmployee);
                return Ok(userMapped);
            }
        }


        //UPDATE
        [HttpPut("reset/password")]
        [ProducesResponseType(200, Type = typeof(bool))]
        [ProducesResponseType(400)]
        public async Task<IActionResult> UpdatePassword([FromBody] ResetPasswordCredentials resetPasswordCredentials)
        {
            if (resetPasswordCredentials == null) return BadRequest("Format invalide.");

            if (resetPasswordCredentials.UserCode.Contains("-DEMO", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(StatusCodes.Status401Unauthorized, new
                {
                    code = resetPasswordCredentials.UserCode,
                    message = "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié."
                });
            }

            string token = Request.Cookies["RESET_TOKEN"] ?? Request.Cookies["SESSION_ID"];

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

                var hashedPwd = _authService.HashPassword(userCodeFromToken, resetPasswordCredentials.NewPwd);

                resetPasswordCredentials.UserCode = userCodeFromToken;
                resetPasswordCredentials.NewPwd = hashedPwd;

                var res = await _employeeInterface.UpdatePasswordAsync(resetPasswordCredentials);

                if (res <= 0) return StatusCode(500, new { message = "Échec de la mise à jour." });

                if (Request.Cookies.ContainsKey("RESET_TOKEN"))
                {
                    Response.Cookies.Delete("RESET_TOKEN");
                }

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
        public async Task<IActionResult> UpdatePassword1([FromBody] ResetPasswordCredentials resetPasswordCredentials)
        {
            if (resetPasswordCredentials == null) return BadRequest("Format invalide.");

            if (resetPasswordCredentials.UserCode.Contains("-DEMO", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(StatusCodes.Status401Unauthorized, new
                {
                    code = resetPasswordCredentials.UserCode,
                    message = "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié."
                });
            }

            string token = Request.Cookies["RESET_TOKEN"] ?? Request.Cookies["SESSION_ID"];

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

                var hashedPwd = _authService.HashPassword(userCodeFromToken, resetPasswordCredentials.NewPwd);

                resetPasswordCredentials.UserCode = userCodeFromToken;
                resetPasswordCredentials.NewPwd = hashedPwd;

                var res = await _userInterface.UpdatePasswordAsync(resetPasswordCredentials);

                if (res <= 0) return StatusCode(500, new { message = "Échec de la mise à jour." });

                if (Request.Cookies.ContainsKey("RESET_TOKEN"))
                {
                    Response.Cookies.Delete("RESET_TOKEN");
                }

                return Ok(new { message = "Mot de passe mis à jour avec succès." });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Erreur lors de la lecture de l'identité." });
            }
        }
    }
}
