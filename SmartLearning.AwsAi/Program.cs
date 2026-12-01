using Amazon;
using Amazon.DynamoDBv2;
using OpenAI;
using Microsoft.Extensions.Http;
using SmartLearning.AwsAi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();

// Configure AWS DynamoDB
var awsRegion = builder.Configuration["AWS:Region"] ?? "us-east-1";
var awsAccessKey = builder.Configuration["AWS:AccessKey"];
var awsSecretKey = builder.Configuration["AWS:SecretKey"];
var useDynamoDb = !string.IsNullOrEmpty(awsAccessKey) && !string.IsNullOrEmpty(awsSecretKey);

AmazonDynamoDBClient dynamoDbClient;
if (useDynamoDb)
{
    dynamoDbClient = new AmazonDynamoDBClient(awsAccessKey, awsSecretKey, RegionEndpoint.USEast1);
}
else
{
    // LocalStack or dummy for dev
    dynamoDbClient = new AmazonDynamoDBClient(new Amazon.Runtime.BasicAWSCredentials("dummy", "dummy"), new AmazonDynamoDBConfig
    {
        ServiceURL = "http://localhost:8000", // LocalStack default
        RegionEndpoint = RegionEndpoint.USEast1
    });
}
builder.Services.AddSingleton<IAmazonDynamoDB>(_ => dynamoDbClient);

// Configure AI providers per-user via factory (OpenAI / Anthropic / Google).
builder.Services.AddSingleton<IAiProviderFactory, AiProviderFactory>();

// Add authentication
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// Register repositories - DynamoDB when AWS credentials are present, otherwise in-memory.
if (useDynamoDb)
{
    builder.Services.AddSingleton<SmartLearning.AwsAi.Services.IUserRepository, SmartLearning.AwsAi.Services.UserRepository>();
    builder.Services.AddSingleton<SmartLearning.AwsAi.Services.IQuestionRepository, SmartLearning.AwsAi.Services.DynamoDBQuestionRepository>();
}
else
{
    builder.Services.AddSingleton<SmartLearning.AwsAi.Services.IUserRepository, SmartLearning.AwsAi.Services.InMemoryUserRepository>();
    builder.Services.AddSingleton<SmartLearning.AwsAi.Services.IQuestionRepository, SmartLearning.AwsAi.Services.InMemoryQuestionRepository>();
}

// Register question service (uses IAiProvider internally)
builder.Services.AddSingleton<SmartLearning.AwsAi.Services.IQuestionService, SmartLearning.AwsAi.Services.QuestionService>();

// Register in-memory application log (displayed on /Logs)
builder.Services.AddSingleton<SmartLearning.AwsAi.Services.IAppLog, SmartLearning.AwsAi.Services.AppLogService>();

var app = builder.Build();

// Seed the test account into DynamoDB when using AWS (user tester / password).
if (useDynamoDb)
{
    using var scope = app.Services.CreateScope();
    var userRepo = scope.ServiceProvider.GetRequiredService<SmartLearning.AwsAi.Services.IUserRepository>();
    try
    {
        var existing = await userRepo.GetByEmailAsync("tester@smartlearning.local");
        if (existing == null)
        {
            await userRepo.UpsertAsync(new SmartLearning.AwsAi.Models.User
            {
                Id = "test-user-001",
                Username = "tester",
                Email = "tester@smartlearning.local",
                Name = "tester",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
                HasCompletedOnboarding = false,
            });
        }
        else if (string.IsNullOrWhiteSpace(existing.Username))
        {
            // Backfill Username on pre-existing tester records created before the Username field existed.
            existing.Username = "tester";
            await userRepo.UpsertAsync(existing);
        }
    }
    catch
    {
        // Table not created yet; seeding will happen once tables exist.
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();