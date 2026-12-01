using System.Collections.Concurrent;
using BCrypt.Net;
using SmartLearning.AwsAi.Models;

namespace SmartLearning.AwsAi.Services;

/// <summary>
/// In-memory user repository for local development/testing when DynamoDB is not configured.
/// Pre-seeds a test account: username "tester", password "password".
/// </summary>
public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<string, User> _users = new();
    private readonly ConcurrentDictionary<string, string> _emailIndex = new();
    private readonly ConcurrentDictionary<string, string> _usernameIndex = new();

    public InMemoryUserRepository()
    {
        SeedTestAccount();
    }

    private void SeedTestAccount()
    {
        var user = new User
        {
            Id = "test-user-001",
            Username = "tester",
            Email = "tester@smartlearning.local",
            Name = "tester",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
            HasCompletedOnboarding = false,
        };
        _users[user.Id] = user;
        _emailIndex[user.Email.ToLowerInvariant()] = user.Id;
        _usernameIndex[user.Username.ToLowerInvariant()] = user.Id;
    }

    public Task<User?> GetByIdAsync(string userId)
    {
        _users.TryGetValue(userId, out var user);
        return Task.FromResult<User?>(user);
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        if (_emailIndex.TryGetValue(email.ToLowerInvariant(), out var id))
        {
            _users.TryGetValue(id, out var user);
            return Task.FromResult<User?>(user);
        }
        return Task.FromResult<User?>(null);
    }

    public Task<User?> GetByUsernameAsync(string username)
    {
        if (_usernameIndex.TryGetValue(username.ToLowerInvariant(), out var id))
        {
            _users.TryGetValue(id, out var user);
            return Task.FromResult<User?>(user);
        }
        return Task.FromResult<User?>(null);
    }

    public Task UpsertAsync(User user)
    {
        _users[user.Id] = user;
        if (!string.IsNullOrWhiteSpace(user.Email))
            _emailIndex[user.Email.ToLowerInvariant()] = user.Id;
        if (!string.IsNullOrWhiteSpace(user.Username))
            _usernameIndex[user.Username.ToLowerInvariant()] = user.Id;
        return Task.CompletedTask;
    }
}