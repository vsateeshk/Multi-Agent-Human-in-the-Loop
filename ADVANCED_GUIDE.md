# Advanced Usage & Developer Guide

## Advanced Configuration Examples

### 1. Custom LLM Parameters

To modify LLM behavior (temperature, top_p, max_tokens), extend the connector:

```csharp
public static Kernel CreateKernelWithGroqAdvanced()
{
    const string endpoint = "https://api.groq.com/openai/v1";
    const string modelId = "llama-3.1-8b-instant";
    const string apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY") ?? throw new InvalidOperationException("API key required");

    var builder = Kernel.CreateBuilder();
    
    // Configure with advanced settings
    builder.AddOpenAIChatCompletion(
        modelId: modelId,
        apiKey: apiKey,
        httpClient: new HttpClient(new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All }),
        organizationId: null,
        endpoint: new Uri(endpoint)
    );

    // Optional: Add logging
    builder.Services.AddLogging(c => c.AddConsole());

    return builder.Build();
}
```

### 2. Multiple Concurrent Workflows

Process multiple marketing announcements in parallel:

```csharp
public async Task ExecuteMultipleWorkflowsAsync(List<string> criteriaList)
{
    var kernel = KernelFactory.CreateKernelWithGroq();
    var orchestrator = new ContentGenerationOrchestrator(kernel);

    // Create workflow tasks
    var workflowTasks = criteriaList
        .Select(criteria => ExecuteWorkflowWithLoggingAsync(orchestrator, criteria))
        .ToList();

    // Execute all in parallel
    var results = await Task.WhenAll(workflowTasks);

    // Aggregate results
    Console.WriteLine($"\n✓ Processed {results.Length} workflows");
    foreach (var (index, result) in results.Select((r, i) => (i, r)))
    {
        Console.WriteLine($"  Workflow {index + 1}: {result}");
    }
}

private async Task<string> ExecuteWorkflowWithLoggingAsync(
    ContentGenerationOrchestrator orchestrator, 
    string criteria)
{
    try
    {
        Console.WriteLine($"\n[Thread {Thread.CurrentThread.ManagedThreadId}] Starting workflow...");
        await orchestrator.ExecuteWorkflowAsync(criteria);
        return "COMPLETED";
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Thread {Thread.CurrentThread.ManagedThreadId}] Error: {ex.Message}");
        return $"FAILED: {ex.Message}";
    }
}
```

### 3. Custom Agent with Specialized Behavior

Create a compliance-focused agent that runs before WriterAgent:

```csharp
public class ComplianceAgent
{
    private readonly IChatCompletionService _chatService;
    private readonly string _agentName;

    public ComplianceAgent(IChatCompletionService chatService, string agentName)
    {
        _chatService = chatService;
        _agentName = agentName;
    }

    public async Task<ChatMessageContent> ValidateRequirementsAsync(string criteria)
    {
        var prompt = $@"As a regulatory compliance expert, analyze the following marketing announcement criteria:

{criteria}

Check for:
1. GDPR compliance requirements
2. HIPAA compliance requirements (if applicable)
3. SOC 2 compliance implications
4. Industry-specific regulations
5. Legal disclaimers needed

Respond with a JSON object:
{{
    ""compliant"": true/false,
    ""requirements"": [""list of requirements""],
    ""warnings"": [""any warnings""],
    ""recommendations"": [""compliance recommendations""]
}}";

        var chatHistory = new List<ChatMessageContent>
        {
            new ChatMessageContent(AuthorRole.User, prompt)
        };

        var response = await _chatService.GetChatMessageContentAsync(chatHistory);
        return new ChatMessageContent(AuthorRole.Assistant, response.Content ?? "No response");
    }
}
```

### 4. Persistence Layer Integration

Save workflow history to database:

```csharp
public class WorkflowHistoryRepository
{
    private readonly string _connectionString;

    public WorkflowHistoryRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task SaveWorkflowAsync(WorkflowExecution workflow)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        const string sql = @"
            INSERT INTO WorkflowExecutions 
            (Id, Criteria, InitialDraft, ReviewDecision, FinalContent, 
             HumanInterventionUsed, IterationCount, ExecutionTime, CreatedAt)
            VALUES (@Id, @Criteria, @InitialDraft, @ReviewDecision, @FinalContent, 
                    @HumanInterventionUsed, @IterationCount, @ExecutionTime, @CreatedAt)";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(new[]
        {
            new SqlParameter("@Id", workflow.Id),
            new SqlParameter("@Criteria", workflow.Criteria),
            new SqlParameter("@InitialDraft", workflow.InitialDraft ?? string.Empty),
            new SqlParameter("@ReviewDecision", workflow.ReviewDecision ?? string.Empty),
            new SqlParameter("@FinalContent", workflow.FinalContent ?? string.Empty),
            new SqlParameter("@HumanInterventionUsed", workflow.HumanInterventionUsed),
            new SqlParameter("@IterationCount", workflow.IterationCount),
            new SqlParameter("@ExecutionTime", workflow.ExecutionTime.TotalSeconds),
            new SqlParameter("@CreatedAt", DateTime.UtcNow)
        });

        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<WorkflowExecution>> GetRecentWorkflowsAsync(int count = 10)
    {
        var workflows = new List<WorkflowExecution>();

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        const string sql = @"
            SELECT TOP (@Count) * FROM WorkflowExecutions 
            ORDER BY CreatedAt DESC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Count", count);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            workflows.Add(new WorkflowExecution
            {
                Id = reader.GetGuid(reader.GetOrdinal("Id")),
                Criteria = reader.GetString(reader.GetOrdinal("Criteria")),
                InitialDraft = reader.GetString(reader.GetOrdinal("InitialDraft")),
                FinalContent = reader.GetString(reader.GetOrdinal("FinalContent")),
                HumanInterventionUsed = reader.GetBoolean(reader.GetOrdinal("HumanInterventionUsed")),
                IterationCount = reader.GetInt32(reader.GetOrdinal("IterationCount"))
            });
        }

        return workflows;
    }
}

public class WorkflowExecution
{
    public Guid Id { get; set; }
    public string Criteria { get; set; }
    public string InitialDraft { get; set; }
    public string ReviewDecision { get; set; }
    public string FinalContent { get; set; }
    public bool HumanInterventionUsed { get; set; }
    public int IterationCount { get; set; }
    public TimeSpan ExecutionTime { get; set; }
}
```

### 5. Custom Timeout Behavior with Retries

Implement exponential backoff for API failures:

```csharp
public class ResilientContentGenerationOrchestrator : ContentGenerationOrchestrator
{
    private const int MaxRetries = 3;
    private const int InitialDelayMs = 1000;

    public override async Task ExecuteWorkflowAsync(string criteria)
    {
        int attempt = 0;
        while (attempt < MaxRetries)
        {
            try
            {
                await base.ExecuteWorkflowAsync(criteria);
                return; // Success
            }
            catch (HttpRequestException ex) when (attempt < MaxRetries - 1)
            {
                // Exponential backoff: 1s, 2s, 4s
                var delay = InitialDelayMs * (int)Math.Pow(2, attempt);
                Console.WriteLine($"Attempt {attempt + 1} failed. Retrying in {delay}ms...");
                await Task.Delay(delay);
                attempt++;
            }
        }

        throw new InvalidOperationException($"Failed after {MaxRetries} attempts");
    }
}
```

## Custom Decision Making Strategies

### 1. Weighted Scoring System

Score different review aspects:

```csharp
public class ScoredReviewAgent : CriticAgent
{
    public class ReviewScore
    {
        public float BrandAlignment { get; set; }       // 0-1
        public float ComplianceRisk { get; set; }       // 0-1 (lower is better)
        public float AccuracyScore { get; set; }        // 0-1
        public float ProfessionalQuality { get; set; }  // 0-1

        public float OverallScore =>
            (BrandAlignment * 0.3f) +
            ((1 - ComplianceRisk) * 0.3f) +
            (AccuracyScore * 0.2f) +
            (ProfessionalQuality * 0.2f);

        public (CriticDecision Decision, string Reason) GetDecision()
        {
            if (OverallScore >= 0.85f)
                return (CriticDecision.Approved, "Score >= 0.85");
            else if (ComplianceRisk > 0.5f)
                return (CriticDecision.HumanInputRequested, $"High compliance risk: {ComplianceRisk}");
            else
                return (CriticDecision.ReviewNeeded, $"Overall score: {OverallScore}");
        }
    }

    public async Task<ReviewScore> ScoreDraftAsync(string draft)
    {
        var prompt = $@"Review this draft and provide scores (0-1) for each aspect:

Draft:
{draft}

Respond with JSON:
{{
    ""brandAlignment"": 0.9,
    ""complianceRisk"": 0.1,
    ""accuracyScore"": 0.95,
    ""professionalQuality"": 0.88
}}";

        var chatHistory = new List<ChatMessageContent>
        {
            new ChatMessageContent(AuthorRole.User, prompt)
        };

        var response = await _chatService.GetChatMessageContentAsync(chatHistory);
        
        // Parse JSON response
        return JsonSerializer.Deserialize<ReviewScore>(response.Content ?? "{}") 
            ?? new ReviewScore();
    }
}
```

### 2. Context-Aware Routing

Route based on criteria analysis:

```csharp
public class ContextAwareSelectionStrategy : SelectionStrategy
{
    private readonly Dictionary<string, string> _contextCache = new();

    public override async Task<Agent> NextAgentAsync(
        Agent agent, 
        IReadOnlyList<ChatMessageContent> history, 
        CancellationToken cancellationToken = default)
    {
        // Analyze context from chat history
        var context = AnalyzeContext(history);

        // Route based on context
        return context.RiskLevel switch
        {
            RiskLevel.High => agent.Name == "WriterAgent" 
                ? new Agent { Name = "ComplianceAgent" }
                : agent,
            
            RiskLevel.Medium => agent.Name == "CriticAgent"
                ? new Agent { Name = "HumanAgent" }
                : agent,
            
            RiskLevel.Low => agent.Name == "CriticAgent"
                ? new Agent { Name = "WriterAgent" }
                : agent,
            
            _ => agent
        };
    }

    private WorkflowContext AnalyzeContext(IReadOnlyList<ChatMessageContent> history)
    {
        var context = new WorkflowContext();

        foreach (var message in history)
        {
            var content = message.Content?.ToLowerInvariant() ?? "";

            // Detect risk indicators
            if (content.Contains("gdpr") || content.Contains("compliance"))
                context.RiskLevel = RiskLevel.High;

            if (content.Contains("warning") || content.Contains("caution"))
                context.RiskLevel = RiskLevel.Medium;

            // Count iterations
            context.IterationCount++;
        }

        return context;
    }
}

public class WorkflowContext
{
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;
    public int IterationCount { get; set; }
    public List<string> FlaggedItems { get; set; } = new();
}

public enum RiskLevel { Low, Medium, High }
```

## Monitoring & Observability

### 1. Structured Logging

```csharp
public class WorkflowLogger
{
    private readonly string _logPath;
    private readonly object _lockObject = new();

    public WorkflowLogger(string logPath = "workflows.log")
    {
        _logPath = logPath;
    }

    public void LogWorkflowStart(string criteria)
    {
        LogEvent(new WorkflowEvent
        {
            Type = "WorkflowStart",
            Timestamp = DateTime.UtcNow,
            Criteria = criteria,
            Details = "Workflow initiated"
        });
    }

    public void LogAgentResponse(string agentName, string response)
    {
        LogEvent(new WorkflowEvent
        {
            Type = "AgentResponse",
            Timestamp = DateTime.UtcNow,
            AgentName = agentName,
            Details = response.Substring(0, Math.Min(200, response.Length))
        });
    }

    public void LogHumanInteraction(string feedback, bool timedOut)
    {
        LogEvent(new WorkflowEvent
        {
            Type = "HumanInteraction",
            Timestamp = DateTime.UtcNow,
            Details = timedOut ? "[OPT-OUT] Timeout" : feedback,
            Success = !timedOut
        });
    }

    private void LogEvent(WorkflowEvent evt)
    {
        lock (_lockObject)
        {
            var json = JsonSerializer.Serialize(evt, new JsonSerializerOptions { WriteIndented = true });
            File.AppendAllText(_logPath, $"{json}\n---\n");
        }
    }
}

public class WorkflowEvent
{
    public string Type { get; set; }
    public DateTime Timestamp { get; set; }
    public string AgentName { get; set; }
    public string Criteria { get; set; }
    public string Details { get; set; }
    public bool? Success { get; set; }
}
```

### 2. Performance Metrics

```csharp
public class PerformanceMetrics
{
    private readonly Stopwatch _overallTimer = new();
    private readonly Dictionary<string, Stopwatch> _agentTimers = new();

    public void StartWorkflow()
    {
        _overallTimer.Start();
    }

    public void StartAgentTimer(string agentName)
    {
        if (!_agentTimers.ContainsKey(agentName))
            _agentTimers[agentName] = new Stopwatch();
        _agentTimers[agentName].Start();
    }

    public void StopAgentTimer(string agentName)
    {
        if (_agentTimers.TryGetValue(agentName, out var timer))
            timer.Stop();
    }

    public void StopWorkflow()
    {
        _overallTimer.Stop();
    }

    public void PrintReport()
    {
        Console.WriteLine("\n=== PERFORMANCE REPORT ===");
        Console.WriteLine($"Total Time: {_overallTimer.ElapsedMilliseconds}ms");
        
        foreach (var (agentName, timer) in _agentTimers)
        {
            var percentage = (_overallTimer.ElapsedMilliseconds > 0)
                ? (timer.ElapsedMilliseconds * 100.0 / _overallTimer.ElapsedMilliseconds)
                : 0;
            Console.WriteLine($"{agentName}: {timer.ElapsedMilliseconds}ms ({percentage:F1}%)");
        }
    }
}
```

## Testing Utilities

### 1. Mock Chat Service for Testing

```csharp
public class MockChatCompletionService : IChatCompletionService
{
    private readonly Dictionary<string, string> _responses = new();

    public void SetResponse(string prompt, string response)
    {
        _responses[prompt] = response;
    }

    public async Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
        IReadOnlyList<ChatMessageContent> chatHistory,
        PromptExecutionSettings executionSettings = null,
        Kernel kernel = null,
        CancellationToken cancellationToken = default)
    {
        var lastUserMessage = chatHistory
            .LastOrDefault(m => m.Role == AuthorRole.User)
            ?.Content ?? "";

        var response = _responses.ContainsKey(lastUserMessage)
            ? _responses[lastUserMessage]
            : "Mock response";

        return await Task.FromResult(new List<ChatMessageContent>
        {
            new ChatMessageContent(AuthorRole.Assistant, response)
        });
    }

    // Implement other required methods...
}
```

### 2. Integration Test Helper

```csharp
public class IntegrationTestHelper
{
    public async Task<WorkflowResult> RunTestWorkflowAsync(string criteria, string simulatedUserInput = null)
    {
        var kernel = KernelFactory.CreateKernelWithGroq();
        var orchestrator = new ContentGenerationOrchestrator(kernel);

        var timer = Stopwatch.StartNew();
        
        try
        {
            await orchestrator.ExecuteWorkflowAsync(criteria);
            timer.Stop();

            return new WorkflowResult
            {
                Success = true,
                ExecutionTime = timer.Elapsed,
                Message = "Workflow completed"
            };
        }
        catch (Exception ex)
        {
            timer.Stop();

            return new WorkflowResult
            {
                Success = false,
                ExecutionTime = timer.Elapsed,
                Message = $"Error: {ex.Message}",
                Exception = ex
            };
        }
    }
}

public class WorkflowResult
{
    public bool Success { get; set; }
    public TimeSpan ExecutionTime { get; set; }
    public string Message { get; set; }
    public Exception Exception { get; set; }
}
```

## Troubleshooting Guide

### Issue: Agents Ignore Human Feedback

**Diagnosis**: Check if feedback is being properly parsed and routed

```csharp
// Add debug output in ParseCriticResponse
private (CriticDecision Decision, bool Flagged) ParseCriticResponse(string response)
{
    Console.WriteLine($"[DEBUG] Parsing response: {response}");
    
    var upperResponse = response.ToUpperInvariant();
    Console.WriteLine($"[DEBUG] Uppercase: {upperResponse}");

    if (upperResponse.Contains("APPROVED"))
    {
        Console.WriteLine("[DEBUG] Decision: APPROVED");
        return (CriticDecision.Approved, false);
    }

    // ... rest of parsing
}
```

### Issue: Timeout Not Working Correctly

**Diagnosis**: Verify Task.WhenAny logic

```csharp
// Add debug output
public async Task<string> GetFeedbackWithTimeoutAsync(int timeoutSeconds)
{
    Console.WriteLine($"[DEBUG] Starting timeout task for {timeoutSeconds}s");
    
    var inputTask = GetUserInputAsync();
    var countdownTask = DisplayCountdownAsync(timeoutSeconds);

    var completedTask = await Task.WhenAny(inputTask, countdownTask);
    
    if (completedTask == countdownTask)
    {
        Console.WriteLine("[DEBUG] Timeout task completed first");
        return "[OPT-OUT]...";
    }
    else
    {
        Console.WriteLine("[DEBUG] Input task completed first");
        var input = await inputTask;
        return input;
    }
}
```

### Issue: API Responses Are Inconsistent

**Diagnosis**: Add response validation

```csharp
private bool IsValidCriticResponse(string response)
{
    var upperResponse = response.ToUpperInvariant();
    
    var isValid = upperResponse.Contains("APPROVED") ||
                  upperResponse.Contains("HUMAN_INPUT_REQUESTED") ||
                  upperResponse.Contains("MINOR_ISSUES");

    if (!isValid)
    {
        Console.WriteLine($"[WARN] Invalid response format: {response}");
    }

    return isValid;
}
```

---

**Last Updated**: May 2026
