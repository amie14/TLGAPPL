using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using TLGAPP.Data;
using TLGAPP.Models;
using Microsoft.Extensions.Localization;
using TLGAPPL.Resources;

namespace TLGAPP.Services
{
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IStringLocalizer<Messages> _localizer;
        private readonly IMailService _mailService;

        public AuthService(
            ApplicationDbContext context,
            IConfiguration configuration,
            IStringLocalizer<Messages> localizer,
            IMailService mailService)
        {
            _context = context;
            _configuration = configuration;
            _localizer = localizer;
            _mailService = mailService;
        }

        public async Task<RegistrationResult> RequestRegistrationAsync(string username, string password, string phoneNumber, string email)
        {
            var existingUserByName = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (existingUserByName != null && (existingUserByName.Status == "Approved" || existingUserByName.Status == "Pending"))
            {
                return new RegistrationResult(false, _localizer["UsernameExists"], "UsernameExists");
            }

            var existingUserByPhone = await _context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber);
            if (existingUserByPhone != null && (existingUserByPhone.Status == "Approved" || existingUserByPhone.Status == "Pending"))
            {
                return new RegistrationResult(false, _localizer["PhoneNumberExists"], "PhoneNumberExists");
            }

            var existingUserByEmail = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (existingUserByEmail != null && (existingUserByEmail.Status == "Approved" || existingUserByEmail.Status == "Pending"))
            {
                return new RegistrationResult(false, _localizer["EmailExists"], "EmailExists");
            }

            var rejectedUser = existingUserByName ?? existingUserByPhone ?? existingUserByEmail;
            if (rejectedUser != null && rejectedUser.Status == "Rejected")
            {
                rejectedUser.Username = username;
                rejectedUser.PhoneNumber = phoneNumber;
                rejectedUser.Email = email;
                rejectedUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
                rejectedUser.Status = "Pending";
                rejectedUser.CreatedAt = DateTime.UtcNow;
                _context.Users.Update(rejectedUser);
                await _context.SaveChangesAsync();
                return new RegistrationResult(true, _localizer["RegistrationResubmitted"]);
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            var newUser = new User
            {
                Username = username,
                PasswordHash = passwordHash,
                PhoneNumber = phoneNumber,
                Email = email,
                Status = "Pending",
                Role = "User",
                CreatedAt = DateTime.UtcNow,
                // --- بداية الإضافة المدمجة ---
                SecurityStamp = Guid.NewGuid().ToString()
                // --- نهاية الإضافة المدمجة ---
            };
            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
            return new RegistrationResult(true, _localizer["RegistrationSuccess"]);
        }

        public async Task<LoginResult> LoginAsync(string phoneNumber, string password)
        {
            var user = await _context.Users.SingleOrDefaultAsync(u => u.PhoneNumber == phoneNumber);

            if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                return new LoginResult(false, null, _localizer["InvalidCredentials"], "InvalidCredentials");
            }

            if (user.Status == "Blocked")
            {
                return new LoginResult(false, null, _localizer["AccountBlocked"], "AccountBlocked");
            }

            if (user.Status == "Pending")
            {
                return new LoginResult(false, null, _localizer["AccountPending"], "AccountPending");
            }

            if (user.Status == "Rejected")
            {
                return new LoginResult(false, null, _localizer["AccountRejected"], "AccountRejected");
            }

            if (user.Status != "Approved")
            {
                return new LoginResult(false, null, _localizer["AccountRejected"], "AccountNotApproved");
            }

            // --- بداية الجزء المدموج ---
            // التأكد من أن المستخدم لديه ختم أمان وتعيينه إذا لم يكن موجودًا
            if (string.IsNullOrEmpty(user.SecurityStamp))
            {
                user.SecurityStamp = Guid.NewGuid().ToString();
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
            }

            var jwtKeyString = _configuration["Jwt:Key"];
            if (string.IsNullOrEmpty(jwtKeyString))
            {
                throw new InvalidOperationException("JWT secret key is not configured.");
            }
            var key = Encoding.ASCII.GetBytes(jwtKeyString);

            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, user.Username),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim("uid", user.UserId.ToString()),
                    // إضافة ختم الأمان كمطالبة جديدة داخل الرمز
                    new Claim("ss", user.SecurityStamp)
                }),
                Expires = DateTime.UtcNow.AddHours(8),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };
            // --- نهاية الجزء المدموج ---

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return new LoginResult(true, tokenString, _localizer["LoginSuccess"], null);
        }

        public async Task<PasswordResetResult> ForgotPasswordAsync(string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                return new PasswordResetResult(true, _localizer["ForgotPasswordSuccess"]);
            }

            var token = new Random().Next(100000, 999999).ToString();

            var resetToken = new PasswordResetToken
            {
                Email = email,
                Token = token,
                ExpiryDate = DateTime.UtcNow.AddMinutes(10)
            };
            _context.PasswordResetTokens.Add(resetToken);
            await _context.SaveChangesAsync();

            var subject = "Your Password Reset Code";
            var body = $"<h1>Password Reset</h1><p>Your password reset code is: <strong>{token}</strong></p><p>This code will expire in 10 minutes.</p>";
            await _mailService.SendEmailAsync(email, subject, body);

            return new PasswordResetResult(true, _localizer["ForgotPasswordSuccess"]);
        }

        public async Task<PasswordResetResult> ResetPasswordAsync(string email, string token, string newPassword)
        {
            var resetToken = await _context.PasswordResetTokens
                .FirstOrDefaultAsync(t => t.Email == email && t.Token == token);

            if (resetToken == null || resetToken.ExpiryDate <= DateTime.UtcNow)
            {
                return new PasswordResetResult(false, _localizer["InvalidToken"]);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                return new PasswordResetResult(false, _localizer["UserNotFound"]);
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            _context.Users.Update(user);

            _context.PasswordResetTokens.Remove(resetToken);

            await _context.SaveChangesAsync();

            return new PasswordResetResult(true, _localizer["PasswordResetSuccess"]);
        }

        public async Task<User?> RegisterAsync(string username, string password)
        {
            if (await _context.Users.AnyAsync(u => u.Username == username))
            {
                return null;
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            var user = new User
            {
                Username = username,
                PasswordHash = passwordHash,
                CreatedAt = DateTime.UtcNow,
                Status = "Approved",
                Email = "default@example.com"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }
    }
}