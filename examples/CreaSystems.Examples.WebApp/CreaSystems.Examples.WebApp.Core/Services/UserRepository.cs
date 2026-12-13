//-------------------------------------------------------------------------------------------------------
// <copyright file="UserRepository.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Security.Claims;
using CreaSystems.MqttBroker.Web.Services;
using CreaSystems.Examples.WebApp.Core.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Services
{
    /// <summary>
    /// Stores application users in one JSON file.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="UserRepository"/> class.
    /// </remarks>
    /// <param name="filePath">The path of the users file.</param>
    public sealed class UserRepository(string filePath)
    {
        #region Variables

        /// <summary>
        /// The configuration key of the users file.
        /// </summary>
        public const string _usersFilePathKey = "Storage:UsersFilePath";

        /// <summary>
        /// The users file used when none is configured.
        /// </summary>
        public const string _defaultUsersFilePath = "App_Data/users.json";

        /// <summary>
        /// The built-in administrator user name.
        /// </summary>
        public const string _builtInUserName = "admin";

        /// <summary>
        /// The authentication role used for administrators.
        /// </summary>
        public const string _adminRole = "Admin";

        /// <summary>
        /// The default password of the built-in administrator account.
        /// </summary>
        private const string _defaultAdminPwd = "admin";

        /// <summary>
        /// The JSON file store for users.
        /// </summary>
        private readonly JsonFileStore<List<AppUser>> _store = new(filePath);

        /// <summary>
        /// The password hasher.
        /// </summary>
        private readonly PasswordHasher<AppUser> _hasher = new();

        /// <summary>
        /// The mutex that serializes file access.
        /// </summary>
        private readonly SemaphoreSlim _lock = new(1, 1);

        #endregion

        #region Methods

        /// <summary>
        /// Builds the cookie principal for a user.
        /// </summary>
        /// <param name="user">The user.</param>
        /// <returns>The principal.</returns>
        public static ClaimsPrincipal CreatePrincipal(AppUser user)
        {
            ArgumentNullException.ThrowIfNull(user);

            List<Claim> claims =
            [
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.UserName),
            ];

            if (user.IsAdmin)
            {
                claims.Add(new Claim(ClaimTypes.Role, _adminRole));
            }

            ClaimsIdentity identity = new(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }

        /// <summary>
        /// Signs in a user with the application cookie.
        /// </summary>
        /// <param name="httpContext">The HTTP context.</param>
        /// <param name="user">The user.</param>
        /// <returns>The sign-in task.</returns>
        public static Task SignInAsync(HttpContext httpContext, AppUser user)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            ArgumentNullException.ThrowIfNull(user);
            return httpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                CreatePrincipal(user));
        }

        /// <summary>
        /// Returns a copy without the password hash.
        /// </summary>
        /// <param name="user">The source user.</param>
        /// <returns>A copy without <see cref="AppUser.PasswordHash"/>.</returns>
        private static AppUser CloneWithoutSecrets(AppUser user) => new()
        {
            Id = user.Id,
            UserName = user.UserName,
            IsAdmin = user.IsAdmin,
            IsBuiltIn = user.IsBuiltIn,
        };

        /// <summary>
        /// Rejects a duplicate user name.
        /// </summary>
        /// <param name="users">The current users.</param>
        /// <param name="userName">The requested user name.</param>
        private static void EnsureUserNameIsUnique(List<AppUser> users, string userName)
        {
            if (users.Exists(candidate =>
                    string.Equals(candidate.UserName, userName.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"User name {userName} is already taken.");
            }
        }

        /// <summary>
        /// Finds a user or throws.
        /// </summary>
        /// <param name="users">The users to search.</param>
        /// <param name="id">The user identifier.</param>
        /// <returns>The matching user.</returns>
        private static AppUser FindUserOrThrow(List<AppUser> users, Guid id)
        {
            AppUser? user = users.Find(candidate => candidate.Id == id);

            return user is null ? throw new InvalidOperationException($"User {id} does not exist.") : user;
        }

        /// <summary>
        /// Returns all users without password hashes.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The users.</returns>
        public async Task<IReadOnlyList<AppUser>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);
            try
            {
                return [.. (await LoadAsync(cancellationToken)).Select(CloneWithoutSecrets)];
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Returns one user by identifier.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The user, or <see langword="null"/>.</returns>
        public async Task<AppUser?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);

            try
            {
                AppUser? user = (await LoadAsync(cancellationToken)).Find(candidate => candidate.Id == id);
                return user is null ? null : CloneWithoutSecrets(user);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Returns one user by name (case insensitive).
        /// </summary>
        /// <param name="userName">The user name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The user without secrets, or <see langword="null"/>.</returns>
        public async Task<AppUser?> FindByNameAsync(string userName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                return null;
            }

            await _lock.WaitAsync(cancellationToken);

            try
            {
                AppUser? user = (await LoadAsync(cancellationToken))
                    .Find(candidate => string.Equals(candidate.UserName, userName.Trim(), StringComparison.OrdinalIgnoreCase));
                return user is null ? null : CloneWithoutSecrets(user);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Verifies credentials and returns the matching user without secrets.
        /// </summary>
        /// <param name="userName">The user name.</param>
        /// <param name="password">The password.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The user, or <see langword="null"/> when verification fails.</returns>
        public async Task<AppUser?> VerifyPasswordAsync(
            string userName,
            string password,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            await _lock.WaitAsync(cancellationToken);

            try
            {
                AppUser? user = (await LoadAsync(cancellationToken))
                    .Find(candidate => string.Equals(candidate.UserName, userName.Trim(), StringComparison.OrdinalIgnoreCase));

                if (user is null)
                {
                    return null;
                }

                PasswordVerificationResult verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
                return verification == PasswordVerificationResult.Failed ? null : CloneWithoutSecrets(user);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Adds a user. The user name must be unique.
        /// </summary>
        /// <param name="userName">The user name.</param>
        /// <param name="password">The password.</param>
        /// <param name="isAdmin">Whether the user is an administrator.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task AddAsync(
            string userName,
            string password,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new ArgumentException("User name is required.", nameof(userName));
            }

            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("Password is required.", nameof(password));
            }

            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<AppUser> users = await LoadAsync(cancellationToken);
                EnsureUserNameIsUnique(users, userName);
                AppUser user = new()
                {
                    UserName = userName.Trim(),
                    IsAdmin = isAdmin,
                };

                user.PasswordHash = _hasher.HashPassword(user, password);
                users.Add(user);
                await _store.SaveAsync(users, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Removes a user.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<AppUser> users = await LoadAsync(cancellationToken);
                AppUser? user = users.Find(candidate => candidate.Id == id);

                if (user is null)
                {
                    return;
                }

                if (user.IsBuiltIn)
                {
                    throw new InvalidOperationException($"User {user.UserName} cannot be deleted.");
                }

                users.RemoveAll(candidate => candidate.Id == id);
                await _store.SaveAsync(users, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Sets a new password for a user.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="newPassword">The new password.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task SetPasswordAsync(Guid id, string newPassword, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(newPassword))
            {
                throw new ArgumentException("Password is required.", nameof(newPassword));
            }

            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<AppUser> users = await LoadAsync(cancellationToken);
                AppUser user = FindUserOrThrow(users, id);

                user.PasswordHash = _hasher.HashPassword(user, newPassword);
                await _store.SaveAsync(users, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Changes the password after verifying the current one.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="currentPassword">The current password.</param>
        /// <param name="newPassword">The new password.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task ChangePasswordAsync(
            Guid id,
            string currentPassword,
            string newPassword,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(currentPassword))
            {
                throw new ArgumentException("Current password is required.", nameof(currentPassword));
            }

            if (string.IsNullOrEmpty(newPassword))
            {
                throw new ArgumentException("New password is required.", nameof(newPassword));
            }

            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<AppUser> users = await LoadAsync(cancellationToken);
                AppUser user = FindUserOrThrow(users, id);
                PasswordVerificationResult verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);

                if (verification == PasswordVerificationResult.Failed)
                {
                    throw new InvalidOperationException("Current password is incorrect.");
                }

                user.PasswordHash = _hasher.HashPassword(user, newPassword);
                await _store.SaveAsync(users, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Updates whether a user is an administrator.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="isAdmin">The new admin flag.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task SetAdminAsync(Guid id, bool isAdmin, CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<AppUser> users = await LoadAsync(cancellationToken);
                AppUser user = FindUserOrThrow(users, id);

                if (user.IsBuiltIn && !isAdmin)
                {
                    throw new InvalidOperationException($"User {user.UserName} must remain an administrator.");
                }

                user.IsAdmin = isAdmin;
                await _store.SaveAsync(users, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Loads users and seeds the built-in administrator when the store is empty.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The users including password hashes.</returns>
        private async Task<List<AppUser>> LoadAsync(CancellationToken cancellationToken)
        {
            List<AppUser> users = await _store.LoadAsync([], cancellationToken);

            if (users.Count == 0)
            {
                users.Add(CreateBuiltInAdmin());
                await _store.SaveAsync(users, cancellationToken);
            }

            return users;
        }

        /// <summary>
        /// Creates the default built-in administrator.
        /// </summary>
        /// <returns>The built-in administrator account.</returns>
        private AppUser CreateBuiltInAdmin()
        {
            AppUser user = new()
            {
                UserName = _builtInUserName,
                IsAdmin = true,
                IsBuiltIn = true,
            };

            user.PasswordHash = _hasher.HashPassword(user, _defaultAdminPwd);
            return user;
        }

        #endregion
    }
}
