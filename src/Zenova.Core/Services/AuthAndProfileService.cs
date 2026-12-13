using System;
using System.Collections.Generic;
using System.Linq;
using Zenova.Core.Models;

namespace Zenova.Core.Services
{
    public sealed class AuthResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
        public UserProfile? User { get; init; }
        public string? Token { get; init; }
    }

    public sealed class AuthAndProfileService
    {
        private readonly Dictionary<string, UserProfile> _usersById = new();
        private readonly Dictionary<string, string> _passwordHashesByUserId = new();
        private readonly Dictionary<string, (string UserId, DateTime ExpiresAtUtc)> _emailVerificationTokens = new();
        private readonly Dictionary<string, (string UserId, DateTime ExpiresAtUtc)> _passwordResetTokens = new();

        public AuthResult RegisterOrSignInWithNewPhone(
            string fullName,
            string email,
            string phoneNumber,
            DateTime dateOfBirth,
            string passwordHash)
        {
            string normalizedEmail = email.Trim().ToLowerInvariant();
            var existingUser = _usersById.Values
                .FirstOrDefault(u => u.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase));

            if (existingUser != null)
            {
                // Email already exists: allow signing in with the same email + a different phone number
                if (!existingUser.PhoneNumber.Equals(phoneNumber.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    existingUser.PhoneNumber = phoneNumber.Trim();
                    existingUser.IsEmailVerified = false;
                    string reverifyToken = IssueEmailVerificationToken(existingUser);

                    return new AuthResult
                    {
                        Success = true,
                        Message = "Existing account found. Phone number updated—please verify your email to complete sign-in.",
                        User = existingUser,
                        Token = reverifyToken
                    };
                }

                return new AuthResult
                {
                    Success = true,
                    Message = "Signed in with existing email and phone number.",
                    User = existingUser
                };
            }

            var newUser = new UserProfile(dateOfBirth)
            {
                FullName = fullName.Trim(),
                Email = normalizedEmail,
                PhoneNumber = phoneNumber.Trim(),
                IsEmailVerified = false
            };

            _usersById[newUser.UserId] = newUser;
            _passwordHashesByUserId[newUser.UserId] = passwordHash;

            string token = IssueEmailVerificationToken(newUser);
            return new AuthResult
            {
                Success = true,
                Message = "Account created. Verification email sent.",
                User = newUser,
                Token = token
            };
        }

        public string IssueEmailVerificationToken(UserProfile user)
        {
            string token = Guid.NewGuid().ToString("N");
            _emailVerificationTokens[token] = (user.UserId, DateTime.UtcNow.AddHours(24));
            user.LastVerificationSentAtUtc = DateTime.UtcNow;
            return token;
        }

        public AuthResult ResendVerificationEmail(string email)
        {
            var user = _usersById.Values
                .FirstOrDefault(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));

            if (user == null)
                return new AuthResult { Success = false, Message = "No account found with that email." };

            if (user.IsEmailVerified)
                return new AuthResult { Success = false, Message = "Email is already verified." };

            string newToken = IssueEmailVerificationToken(user);
            return new AuthResult
            {
                Success = true,
                Message = "A new verification link has been sent.",
                User = user,
                Token = newToken
            };
        }

        public AuthResult VerifyEmail(string token)
        {
            if (!_emailVerificationTokens.TryGetValue(token, out var record))
                return new AuthResult { Success = false, Message = "Invalid verification token." };

            if (DateTime.UtcNow > record.ExpiresAtUtc)
            {
                _emailVerificationTokens.Remove(token);
                return new AuthResult { Success = false, Message = "Verification link expired. Request a new one." };
            }

            if (!_usersById.TryGetValue(record.UserId, out var user))
                return new AuthResult { Success = false, Message = "User not found." };

            user.IsEmailVerified = true;
            _emailVerificationTokens.Remove(token);

            return new AuthResult
            {
                Success = true,
                Message = "Email verified successfully.",
                User = user
            };
        }

        public AuthResult RequestPasswordRecovery(string email)
        {
            var user = _usersById.Values
                .FirstOrDefault(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));

            if (user == null)
                return new AuthResult { Success = false, Message = "No account found with that email." };

            string resetToken = Guid.NewGuid().ToString("N");
            _passwordResetTokens[resetToken] = (user.UserId, DateTime.UtcNow.AddMinutes(30));

            return new AuthResult
            {
                Success = true,
                Message = "Password recovery token generated.",
                User = user,
                Token = resetToken
            };
        }

        public AuthResult ResetPassword(string resetToken, string newPasswordHash)
        {
            if (!_passwordResetTokens.TryGetValue(resetToken, out var record) || DateTime.UtcNow > record.ExpiresAtUtc)
                return new AuthResult { Success = false, Message = "Invalid or expired password recovery token." };

            _passwordHashesByUserId[record.UserId] = newPasswordHash;
            _passwordResetTokens.Remove(resetToken);

            return new AuthResult { Success = true, Message = "Password updated successfully." };
        }

        public AuthResult UpdateProfile(
            string userId,
            string? newFullName = null,
            string? newProfilePicUrl = null,
            string? newCoverPicUrl = null,
            DateTime? newDateOfBirth = null,
            string? idDocumentProofUrl = null)
        {
            if (!_usersById.TryGetValue(userId, out var user))
                return new AuthResult { Success = false, Message = "User not found." };

            if (!string.IsNullOrWhiteSpace(newFullName))
                user.FullName = newFullName.Trim();

            if (newProfilePicUrl != null)
                user.ProfilePictureUrl = newProfilePicUrl;

            if (newCoverPicUrl != null)
                user.CoverPictureUrl = newCoverPicUrl;

            if (newDateOfBirth.HasValue && newDateOfBirth.Value.Date != user.DateOfBirth)
            {
                if (!user.TryUpdateDateOfBirth(newDateOfBirth.Value, idDocumentProofUrl, out string error))
                {
                    return new AuthResult { Success = false, Message = error, User = user };
                }
            }

            return new AuthResult
            {
                Success = true,
                Message = "Profile updated.",
                User = user
            };
        }

        public UserProfile? GetUserById(string userId) =>
            _usersById.TryGetValue(userId, out var user) ? user : null;
    }
}
