using TruckTrack.Core.DTOs;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Security;
using TruckTrack.Core.Service;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace TruckTrack.Infra.Service
{
    public class AuthService(
        IUserRepository users,
        IPasswordHasher hasher,
        ITokenService tokens,
        IPasswordResetTokenService resetTokenService,
        IPasswordResetTokenRepository resetTokens,
        IEmailService emailService,
        ILogger<AuthService> logger,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<CreateAccountRequestDto> createAccountValidator,
        IValidator<ChangePasswordRequestDto> changePasswordValidator,
        IValidator<ForgotPasswordRequestDto> forgotPasswordValidator,
        IValidator<ResetPasswordRequestDto> resetPasswordValidator) : IAuthService
    {
        private const string InvalidResetLink = "This password reset link is invalid or expired. Please request a new one.";

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
        {
            var email = dto.Email.Trim();
            var user = await users.GetByEmailAsync(email);

            if (user is null || !user.IsActive || !hasher.Verify(dto.Password, user.PasswordHash))
                throw new UnauthorizedException("Invalid email or password.");

            var (token, expiresAt) = tokens.CreateToken(user);

            return new LoginResponseDto(token, expiresAt, user.Role.Name, user.MustChangePassword);
        }

        public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto dto)
        {
            await registerValidator.ValidateAndThrowAsync(dto);

            var user = await CreateUserAsync(
                dto.FullName, dto.Email, dto.PhoneNumber,
                RoleNames.Driver, dto.Password, mustChangePassword: false);

            return new RegisterResponseDto(user.Id, user.FullName, user.Email, user.Role.Name);
        }

        public async Task<CreateAccountResponseDto> CreateAccountAsync(CreateAccountRequestDto dto)
        {
            await createAccountValidator.ValidateAndThrowAsync(dto);

            var user = await CreateUserAsync(
                dto.FullName, dto.Email, dto.PhoneNumber,
                dto.Role.Trim(), dto.TemporaryPassword, mustChangePassword: true);

            return new CreateAccountResponseDto(
                user.Id,
                user.FullName,
                user.Email,
                user.PhoneNumber,
                user.Role.Name,
                user.MustChangePassword);
        }

        private async Task<User> CreateUserAsync(
            string fullName, string email, string phoneNumber,
            string roleName, string password, bool mustChangePassword)
        {
            email = email.Trim().ToLowerInvariant();
            if (await users.GetByEmailAsync(email) is not null)
                throw new ConflictException("A user with this email already exists.");

            var role = await users.GetRoleByNameAsync(roleName);
            if (role is null)
                throw new BusinessRuleException("Invalid role.");

            var user = new User
            {
                RoleId = role.Id,
                Role = role,
                FullName = fullName.Trim(),
                Email = email,
                PhoneNumber = phoneNumber.Trim(),
                PasswordHash = hasher.Hash(password),
                IsActive = true,
                MustChangePassword = mustChangePassword
            };

            await users.AddAsync(user);
            await users.SaveChangesAsync();

            return user;
        }

        public async Task ChangePasswordAsync(int userId, ChangePasswordRequestDto dto)
        {
            await changePasswordValidator.ValidateAndThrowAsync(dto);

            var user = await users.GetByIdAsync(userId)
                ?? throw new NotFoundException("User not found.");

            if (!hasher.Verify(dto.CurrentPassword, user.PasswordHash))
                throw new BusinessRuleException("The current password is incorrect.");

            user.PasswordHash = hasher.Hash(dto.NewPassword);
            user.MustChangePassword = false;
            await users.SaveChangesAsync();
        }

        public async Task ForgotPasswordAsync(ForgotPasswordRequestDto dto)
        {
            await forgotPasswordValidator.ValidateAndThrowAsync(dto);

            var user = await users.GetByEmailAsync(dto.Email);
            if (user is null || !user.IsActive)
                return;

            var token = resetTokenService.GenerateToken();
            var now = DateTime.UtcNow;
            await resetTokens.AddAsync(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = resetTokenService.HashToken(token),
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(PasswordResetToken.LifetimeMinutes)
            });
            await resetTokens.SaveChangesAsync();

            try
            {
                await emailService.SendPasswordResetAsync(user, token);
            }
            catch (Exception ex)
            {
                // A delivery failure must not reveal whether the account exists.
                logger.LogError("Password reset email delivery failed ({ErrorType}).", ex.GetType().Name);
            }
        }

        public async Task ResetPasswordAsync(ResetPasswordRequestDto dto)
        {
            await resetPasswordValidator.ValidateAndThrowAsync(dto);

            var tokenHash = resetTokenService.HashToken(dto.Token);
            var token = await resetTokens.GetByTokenHashAsync(tokenHash);
            if (token is null || token.UsedAt != null || token.ExpiresAt <= DateTime.UtcNow)
                throw new BusinessRuleException(InvalidResetLink);

            var passwordHash = hasher.Hash(dto.NewPassword);
            // The repository rechecks the token in case another request used it first.
            if (!await resetTokens.TryResetPasswordAsync(token, passwordHash, DateTime.UtcNow))
                throw new BusinessRuleException(InvalidResetLink);
        }
    }
}
