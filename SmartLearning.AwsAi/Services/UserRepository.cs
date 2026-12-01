using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using SmartLearning.AwsAi.Models;

namespace SmartLearning.AwsAi.Services;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string userId);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByUsernameAsync(string username);
    Task UpsertAsync(User user);
}

public class UserRepository : IUserRepository
{
    private readonly IDynamoDBContext _db;

    public UserRepository(IAmazonDynamoDB client)
    {
        _db = new DynamoDBContext(client);
    }

    public async Task<User?> GetByIdAsync(string userId)
    {
        return await _db.LoadAsync<User>(userId);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var results = await _db.ScanAsync<User>(new List<ScanCondition>
        {
            new(nameof(User.Email), ScanOperator.Equal, email)
        }).GetRemainingAsync();

        return results.FirstOrDefault();
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        var results = await _db.ScanAsync<User>(new List<ScanCondition>
        {
            new(nameof(User.Username), ScanOperator.Equal, username)
        }).GetRemainingAsync();

        return results.FirstOrDefault();
    }

    public async Task UpsertAsync(User user)
    {
        await _db.SaveAsync(user);
    }
}