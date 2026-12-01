using System.Text.Json;
using SmartLearning.AwsAi.Models;

namespace SmartLearning.AwsAi.Services;

/// <summary>
/// Mock AI provider for local development when no API key is configured.
/// Returns predefined AWS AI Practitioner exam-style questions so the full UI flow can be tested offline.
/// Each domain has multiple questions (one per difficulty 1-5) so mastered users get fresh questions.
/// </summary>
public class MockAiProvider : IAiProvider
{
    private readonly string _name;

    // Domain + difficulty -> question. Multiple entries let mastered users get fresh questions.
    private record MockQuestion(string Domain, int Difficulty, string Text, List<string> Options, string Correct, string Explanation, string SourceReference);

    private static List<MockQuestion> BuildBank() => new()
    {
        // Fundamentals of AI and ML
        new("fundamentals", 1, "Which of the following is a supervised machine learning task?",
            ["Clustering customers by purchasing behavior", "Predicting house prices based on features", "Dimensionality reduction of gene data", "Anomaly detection in server logs"],
            "Predicting house prices based on features",
            "Supervised learning uses labeled data to predict outcomes. Regression (predicting house prices) is a classic supervised task.", ""),
        new("fundamentals", 2, "Which AWS service is primarily used to build, train, and deploy machine learning models?",
            ["Amazon S3", "Amazon SageMaker", "Amazon EC2", "Amazon Rekognition"],
            "Amazon SageMaker",
            "SageMaker is a fully managed service that provides tools to build, train, and deploy ML models at scale.",
            "https://docs.aws.amazon.com/sagemaker/latest/dg/what-is.html"),
        new("fundamentals", 3, "What is the main difference between supervised and unsupervised learning?",
            ["Supervised uses labeled data; unsupervised finds patterns in unlabeled data", "Supervised is faster", "Unsupervised requires more data", "There is no difference"],
            "Supervised uses labeled data; unsupervised finds patterns in unlabeled data",
            "Supervised learning trains on input-output pairs (labels), while unsupervised learning discovers hidden structure without labels.", ""),
        new("fundamentals", 4, "Which metric is most appropriate for evaluating a binary classification model with imbalanced classes?",
            ["Accuracy", "F1-score", "Training time", "Model size"],
            "F1-score",
            "Accuracy can be misleading on imbalanced data; F1-score balances precision and recall.", ""),
        new("fundamentals", 5, "Which of the following is an example of reinforcement learning?",
            ["Labeling images by hand", "An agent learning to navigate a gridworld by trial and error with rewards", "Clustering customers by demographics", "Linear regression on house prices"],
            "An agent learning to navigate a gridworld by trial and error with rewards",
            "Reinforcement learning learns optimal behavior through trial-and-error interaction with an environment using reward signals.", ""),

        // Fundamentals of Generative AI
        new("generative-ai", 1, "What is the primary purpose of prompt engineering in generative AI?",
            ["To increase model size", "To guide the model toward desired outputs", "To reduce training data", "To delete model parameters"],
            "To guide the model toward desired outputs",
            "Prompt engineering shapes inputs so the model produces more accurate, relevant outputs.", ""),
        new("generative-ai", 2, "Which of the following is a common use case for generative AI?",
            ["Writing and summarizing text", "Storing files in an object store", "Routing network packets", "Cryptographic key generation"],
            "Writing and summarizing text",
            "Generative AI creates new content such as text, images, code, or summaries from learned patterns.", ""),
        new("generative-ai", 3, "What is a large language model (LLM)?",
            ["A model trained on vast text corpora that generates human-like text", "A large database of laws", "A physical AI robot", "A type of storage array"],
            "A model trained on vast text corpora that generates human-like text",
            "LLMs are deep-learning models trained on massive text data to understand and generate natural language.", ""),
        new("generative-ai", 4, "What is hallucination in the context of generative AI?",
            ["The model generating false or unsupported information presented as fact", "The model running out of memory", "The model becoming too large", "The model refusing to answer"],
            "The model generating false or unsupported information presented as fact",
            "Hallucination is when an LLM confidently states incorrect or fabricated information.", ""),
        new("generative-ai", 5, "Which technique helps reduce hallucinations in an LLM?",
            ["Grounding with retrieved context (RAG)", "Increasing font size", "Deleting model layers", "Using more exclamation points"],
            "Grounding with retrieved context (RAG)",
            "Retrieval-Augmented Generation (RAG) grounds model answers in verified source documents, reducing unsupported claims.", ""),

        // Applications of Foundation Models
        new("foundation-models", 1, "Which AWS service provides access to foundation models via API?",
            ["Amazon Bedrock", "Amazon EC2", "AWS Lambda", "Amazon S3"],
            "Amazon Bedrock",
            "Amazon Bedrock offers foundation models from leading AI startups and Amazon through a unified API.",
            "https://docs.aws.amazon.com/bedrock/latest/userguide/what-is-bedrock.html"),
        new("foundation-models", 2, "What is the main benefit of Amazon Bedrock?",
            ["It hosts foundation models behind a unified API without managing infrastructure", "It replaces all databases", "It is a GPU marketplace", "It writes code automatically"],
            "It hosts foundation models behind a unified API without managing infrastructure",
            "Bedrock provides access to multiple foundation models via API with no infrastructure to manage.", ""),
        new("foundation-models", 3, "Which task is Amazon Titan well suited for?",
            ["Text generation, summarization, and embeddings", "Video transcoding", "Blockchain ledger", "DNS routing"],
            "Text generation, summarization, and embeddings",
            "Amazon Titan foundation models handle text generation, summarization, search, and embeddings.", ""),
        new("foundation-models", 4, "Which Amazon Bedrock capability lets you use your own data to customize model responses?",
            ["Knowledge Bases", "Spot Instances", "Lambda Layers", "S3 Intelligent-Tiering"],
            "Knowledge Bases",
            "Bedrock Knowledge Bases implement Retrieval-Augmented Generation (RAG) over your own data.", ""),
        new("foundation-models", 5, "Which model family on Amazon Bedrock is developed by Anthropic?",
            ["Claude", "Titan", "Llama", "Jurassic"],
            "Claude",
            "Claude is Anthropic's family of foundation models available on Amazon Bedrock.", ""),

        // Guidelines for Responsible AI
        new("responsible-ai", 1, "Which principle addresses fairness in AI models?",
            ["Transparency", "Fairness", "Reliability", "Privacy"],
            "Fairness",
            "Fairness ensures AI systems treat individuals and groups equitably without bias.", ""),
        new("responsible-ai", 2, "Which AWS service helps detect potentially biased predictions in ML models?",
            ["Amazon SageMaker Clarify", "Amazon S3", "Amazon Route 53", "AWS Glue"],
            "Amazon SageMaker Clarify",
            "SageMaker Clarify detects bias and explains model predictions.",
            "https://docs.aws.amazon.com/sagemaker/latest/dg/clarify.html"),
        new("responsible-ai", 3, "What does transparency mean in responsible AI?",
            ["Clearly disclosing how the AI system works and its limitations", "Making the model open source", "Showing all training data", "Never using AI"],
            "Clearly disclosing how the AI system works and its limitations",
            "Transparency means stakeholders understand how decisions are made and the system's limits.", ""),
        new("responsible-ai", 4, "Which principle focuses on protecting personal data in AI systems?",
            ["Privacy", "Accuracy", "Latency", "Throughput"],
            "Privacy",
            "Privacy ensures personal data is handled lawfully and protected from unauthorized access.", ""),
        new("responsible-ai", 5, "What is the goal of model explainability (XAI)?",
            ["To make model decisions understandable and interpretable to humans", "To make models faster", "To increase model size", "To reduce data needs"],
            "To make model decisions understandable and interpretable to humans",
            "Explainable AI helps humans understand and trust model behavior and outcomes.", ""),

        // Security, Compliance, and Governance for AI Solutions
        new("security", 1, "Which AWS service helps detect and respond to security threats in AI workloads?",
            ["Amazon GuardDuty", "Amazon S3", "Amazon Route 53", "AWS Glue"],
            "Amazon GuardDuty",
            "GuardDuty provides intelligent threat detection across AWS accounts and workloads.",
            "https://docs.aws.amazon.com/guardduty/latest/ug/what-is-guardduty.html"),
        new("security", 2, "Which AWS service centrally manages user identities and access permissions?",
            ["AWS IAM", "Amazon S3", "Amazon CloudFront", "AWS Glue"],
            "AWS IAM",
            "IAM controls who is authenticated and authorized to use AWS resources.", ""),
        new("security", 3, "Which principle ensures only authorized users can access AI models and data?",
            ["Access control", "Data ingestion", "Model size", "Batch processing"],
            "Access control",
            "Access control restricts system access to authorized users and roles.", ""),
        new("security", 4, "Which AWS service encrypts data at rest and in transit across AI workloads?",
            ["AWS KMS", "Amazon S3 (storage only)", "AWS Glue", "Amazon Route 53"],
            "AWS KMS",
            "AWS Key Management Service (KMS) creates and controls encryption keys for data protection.", ""),
        new("security", 5, "Which AWS service audits and logs API calls made to AI services?",
            ["AWS CloudTrail", "Amazon CloudWatch (metrics only)", "AWS Glue", "Amazon S3 (storage only)"],
            "AWS CloudTrail",
            "CloudTrail logs governance, compliance, and operational auditing for AWS account activity.", ""),
    };

    private static readonly List<MockQuestion> _bank = BuildBank();

    public string Name => _name;

    public MockAiProvider(string name)
    {
        _name = name;
    }

    public Task<string> CompleteAsync(string systemPrompt, string userPrompt)
    {
        // Extract domain from the user prompt
        var domainLine = userPrompt.Split('\n').FirstOrDefault(l => l.StartsWith("Domain:"));
        var domain = domainLine?.Split(':')[1].Trim() ?? "fundamentals";

        // Extract difficulty from the user prompt
        var difficultyLine = userPrompt.Split('\n').FirstOrDefault(l => l.StartsWith("Difficulty:"));
        var difficultyText = difficultyLine?.Split(':')[1].Trim();
        int difficulty;
        if (!int.TryParse(difficultyText, out difficulty) || difficulty < 1 || difficulty > 5)
            difficulty = 1;

        var match = _bank.FirstOrDefault(q => q.Domain == domain && q.Difficulty == difficulty);
        if (match == null)
        {
            // Fall back to difficulty 1 for the domain
            match = _bank.FirstOrDefault(q => q.Domain == domain && q.Difficulty == 1);
        }
        if (match == null)
        {
            // Last resort: any question
            match = _bank.First();
        }

        var response = new
        {
            question = match.Text,
            options = match.Options,
            correctAnswer = match.Correct,
            explanation = match.Explanation,
            source = "Mock",
            sourceReference = match.SourceReference,
            references = match.SourceReference != "" ? new List<object>
            {
                new { Title = "AWS Documentation", Url = match.SourceReference }
            } : new List<object>()
        };

        return Task.FromResult(JsonSerializer.Serialize(response));
    }
}
