using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using SmartLearning.AwsAi.Models;

namespace SmartLearning.AwsAi.Services;

public interface IQuestionRepository
{
    Task SaveAsync(Question question);
    Task<Question?> GetByIdAsync(string questionId);
    Task<List<Question>> GetByUserAsync(string userId);
    Task MarkAnsweredAsync(string questionId, string userAnswer, bool isCorrect);
}

public class DynamoDBQuestionRepository : IQuestionRepository
{
    private readonly IDynamoDBContext _db;

    public DynamoDBQuestionRepository(IAmazonDynamoDB client)
    {
        _db = new DynamoDBContext(client);
    }

    public async Task SaveAsync(Question question)
    {
        await _db.SaveAsync(question);
    }

    public async Task<Question?> GetByIdAsync(string questionId)
    {
        return await _db.LoadAsync<Question>(questionId);
    }

    public async Task<List<Question>> GetByUserAsync(string userId)
    {
        return await _db.ScanAsync<Question>(new List<ScanCondition>
        {
            new(nameof(Question.UserId), ScanOperator.Equal, userId)
        }).GetRemainingAsync();
    }

    public async Task MarkAnsweredAsync(string questionId, string userAnswer, bool isCorrect)
    {
        var q = await _db.LoadAsync<Question>(questionId);
        if (q == null) return;
        q.IsAnswered = true;
        q.UserAnswer = userAnswer;
        q.IsCorrect = isCorrect;
        q.AnsweredAt = DateTime.UtcNow;
        await _db.SaveAsync(q);
    }
}

public class InMemoryQuestionRepository : IQuestionRepository
{
    private readonly Dictionary<string, Question> _byId = new();
    private readonly List<string> _byUser = new();

    public Task SaveAsync(Question question)
    {
        _byId[question.Id] = question;
        if (!_byUser.Contains(question.UserId)) _byUser.Add(question.UserId);
        return Task.CompletedTask;
    }

    public Task<Question?> GetByIdAsync(string questionId)
    {
        _byId.TryGetValue(questionId, out var q);
        return Task.FromResult<Question?>(q);
    }

    public Task<List<Question>> GetByUserAsync(string userId)
    {
        return Task.FromResult(_byId.Values.Where(q => q.UserId == userId).ToList());
    }

    public Task MarkAnsweredAsync(string questionId, string userAnswer, bool isCorrect)
    {
        if (_byId.TryGetValue(questionId, out var q))
        {
            q.IsAnswered = true;
            q.UserAnswer = userAnswer;
            q.IsCorrect = isCorrect;
            q.AnsweredAt = DateTime.UtcNow;
            _byId[questionId] = q;
        }
        return Task.CompletedTask;
    }
}
