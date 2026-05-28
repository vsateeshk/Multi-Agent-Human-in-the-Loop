# Quick Start Guide & Examples

## 5-Minute Quick Start

### Step 1: Clone/Open Project

```bash
cd C:\sateesh\AI_Human_In_The_Loop1
```

### Step 2: Restore & Build

```bash
dotnet restore
dotnet build
```

### Step 3: Run

```bash
dotnet run
```

### Step 4: Test Human-in-Loop

When prompted:
- **Option A**: Type feedback → System processes it
- **Option B**: Wait 10 seconds → System auto-resolves with [OPT-OUT]

---

## Common Usage Examples

### Example 1: Basic Workflow

```csharp
using ContentGenerationHITL;

// Step 1: Create kernel
var kernel = KernelFactory.CreateKernelWithGroq();

// Step 2: Create orchestrator
var orchestrator = new ContentGenerationOrchestrator(kernel);

// Step 3: Execute workflow
await orchestrator.ExecuteWorkflowAsync(
    "Generate a marketing announcement for a cloud database service " +
    "targeting tech startups. Emphasize scalability and ease of use."
);
```

### Example 2: Process Multiple Announcements

```csharp
var kernel = KernelFactory.CreateKernelWithGroq();
var orchestrator = new ContentGenerationOrchestrator(kernel);

var announcements = new[]
{
    "AI productivity tool for enterprise",
    "Security compliance platform",
    "Analytics dashboard for SaaS"
};

foreach (var announcement in announcements)
{
    Console.WriteLine($"\n[Processing] {announcement}");
    await orchestrator.ExecuteWorkflowAsync(announcement);
    Console.WriteLine("---\n");
}
```

### Example 3: Custom Timeout Duration

```csharp
public async Task CustomTimeoutWorkflow()
{
    var kernel = KernelFactory.CreateKernelWithGroq();
    var orchestrator = new ContentGenerationOrchestrator(kernel);

    // Get human agent reference
    var humanAgent = new OptionalHumanAgent("HumanAgent");

    // Use 30-second timeout instead of default 10 seconds
    var feedback = await humanAgent.GetFeedbackWithTimeoutAsync(
        timeoutSeconds: 30
    );

    Console.WriteLine($"Feedback received: {feedback}");
}
```

### Example 4: Enhanced Error Handling

```csharp
using System;
using System.Threading.Tasks;

public class RobustWorkflowExecutor
{
    public async Task<bool> ExecuteWithRetryAsync(
        string criteria, 
        int maxAttempts = 3)
    {
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                Console.WriteLine($"[Attempt {attempt}/{maxAttempts}] Starting workflow...");

                var kernel = KernelFactory.CreateKernelWithGroq();
                var orchestrator = new ContentGenerationOrchestrator(kernel);

                await orchestrator.ExecuteWorkflowAsync(criteria);

                Console.WriteLine("✓ Workflow succeeded");
                return true;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"✗ Network error: {ex.Message}");
                
                if (attempt < maxAttempts)
                {
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
                    Console.WriteLine($"  Retrying after {delay.TotalSeconds}s...");
                    await Task.Delay(delay);
                }
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"✗ Configuration error: {ex.Message}");
                return false; // Don't retry configuration errors
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Unexpected error: {ex.Message}");
                return false;
            }
        }

        return false;
    }
}

// Usage
var executor = new RobustWorkflowExecutor();
bool success = await executor.ExecuteWithRetryAsync(
    "Your marketing criteria here",
    maxAttempts: 3
);
```

### Example 5: Batch Processing with Logging

```csharp
using System.IO;
using System.Collections.Generic;

public class BatchProcessorWithLogging
{
    private readonly string _logFile;

    public BatchProcessorWithLogging(string logFile = "batch_log.txt")
    {
        _logFile = logFile;
        File.WriteAllText(_logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Batch Processing Started\n");
    }

    public async Task ProcessBatchAsync(List<string> criteriaList)
    {
        var kernel = KernelFactory.CreateKernelWithGroq();
        var orchestrator = new ContentGenerationOrchestrator(kernel);

        int successCount = 0;
        int failureCount = 0;

        foreach (var (index, criteria) in criteriaList.Select((c, i) => (i, c)))
        {
            try
            {
                Log($"[{index + 1}/{criteriaList.Count}] Processing: {criteria.Substring(0, 50)}...");

                var timer = System.Diagnostics.Stopwatch.StartNew();
                await orchestrator.ExecuteWorkflowAsync(criteria);
                timer.Stop();

                Log($"  ✓ Completed in {timer.ElapsedMilliseconds}ms");
                successCount++;
            }
            catch (Exception ex)
            {
                Log($"  ✗ Failed: {ex.Message}");
                failureCount++;
            }
        }

        Log($"\nBatch Summary: {successCount} succeeded, {failureCount} failed");
    }

    private void Log(string message)
    {
        Console.WriteLine(message);
        File.AppendAllText(_logFile, $"{message}\n");
    }
}

// Usage
var processor = new BatchProcessorWithLogging("output.log");
await processor.ProcessBatchAsync(new List<string>
{
    "Announcement 1",
    "Announcement 2",
    "Announcement 3"
});
```

### Example 6: Direct Agent Usage

```csharp
public async Task DirectAgentUsageAsync()
{
    var kernel = KernelFactory.CreateKernelWithGroq();
    var chatService = kernel.GetRequiredService<IChatCompletionService>();

    // Use WriterAgent directly
    var writer = new WriterAgent(chatService, "WriterAgent");
    var draft = await writer.GenerateDraftAsync(
        "Create announcement for productivity software for remote teams"
    );
    Console.WriteLine("Initial Draft:");
    Console.WriteLine(draft.Content);

    // Use CriticAgent directly
    var critic = new CriticAgent(chatService, "CriticAgent");
    var review = await critic.ReviewDraftAsync(draft.Content);
    Console.WriteLine("\nCritic Review:");
    Console.WriteLine(review.Content);

    // If issues, use WriterAgent adjustment
    if (review.Content.Contains("HUMAN_INPUT_REQUESTED"))
    {
        var feedback = "Please add information about pricing tiers";
        var revised = await writer.AdjustDraftAsync(draft.Content, feedback);
        Console.WriteLine("\nRevised Draft:");
        Console.WriteLine(revised.Content);
    }
}
```

### Example 7: Human Feedback Simulation

```csharp
public async Task SimulateFeedbackAsync()
{
    var humanAgent = new OptionalHumanAgent("HumanAgent");

    Console.WriteLine("Simulating human feedback scenarios...\n");

    // Scenario 1: User provides feedback within timeout
    Console.WriteLine("Scenario 1: User provides feedback");
    Console.WriteLine("(You have 5 seconds to type something)");
    var feedback1 = await humanAgent.GetFeedbackWithTimeoutAsync(5);
    Console.WriteLine($"Result: {feedback1}\n");

    // Scenario 2: User lets timeout expire
    Console.WriteLine("Scenario 2: Timeout scenario");
    Console.WriteLine("(Waiting 5 seconds with no input)");
    Console.WriteLine("(Don't type anything)");
    var feedback2 = await humanAgent.GetFeedbackWithTimeoutAsync(5);
    Console.WriteLine($"Result: {feedback2}");
}
```

### Example 8: Performance Measurement

```csharp
using System.Diagnostics;

public class PerformanceAnalysis
{
    public async Task MeasureWorkflowPerformanceAsync(string criteria)
    {
        var metrics = new Dictionary<string, long>();
        var overallTimer = Stopwatch.StartNew();

        try
        {
            // Kernel initialization
            var kernelTimer = Stopwatch.StartNew();
            var kernel = KernelFactory.CreateKernelWithGroq();
            kernelTimer.Stop();
            metrics["Kernel Init"] = kernelTimer.ElapsedMilliseconds;

            // Orchestrator setup
            var setupTimer = Stopwatch.StartNew();
            var orchestrator = new ContentGenerationOrchestrator(kernel);
            setupTimer.Stop();
            metrics["Orchestrator Setup"] = setupTimer.ElapsedMilliseconds;

            // Workflow execution
            var workflowTimer = Stopwatch.StartNew();
            await orchestrator.ExecuteWorkflowAsync(criteria);
            workflowTimer.Stop();
            metrics["Workflow Execution"] = workflowTimer.ElapsedMilliseconds;

            overallTimer.Stop();
            metrics["Total Time"] = overallTimer.ElapsedMilliseconds;

            // Print report
            Console.WriteLine("\n=== PERFORMANCE REPORT ===");
            foreach (var (metric, ms) in metrics)
            {
                var seconds = ms / 1000.0;
                Console.WriteLine($"{metric,-25} {ms,8} ms ({seconds:F2}s)");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during measurement: {ex.Message}");
        }
    }
}

// Usage
var analysis = new PerformanceAnalysis();
await analysis.MeasureWorkflowPerformanceAsync("Your criteria here");
```

### Example 9: Custom Decision Logic

```csharp
public class SmartRoutingOrchestrator : ContentGenerationOrchestrator
{
    private int _humanInterventionCount = 0;
    private const int MaxHumanInterventions = 2;

    public async Task ExecuteSmartWorkflowAsync(string criteria)
    {
        Console.WriteLine("Starting smart orchestration with decision tracking...\n");

        var writerAgent = new WriterAgent(
            GetChatService(),
            "WriterAgent"
        );
        var criticAgent = new CriticAgent(
            GetChatService(),
            "CriticAgent"
        );
        var humanAgent = new OptionalHumanAgent("HumanAgent");

        var draft = await writerAgent.GenerateDraftAsync(criteria);
        Console.WriteLine($"Draft generated: {draft.Content.Substring(0, 100)}...\n");

        // Review loop with smart decisions
        for (int i = 0; i < 3; i++)
        {
            var review = await criticAgent.ReviewDraftAsync(draft.Content);
            Console.WriteLine($"Review: {review.Content}\n");

            if (review.Content.Contains("APPROVED"))
            {
                Console.WriteLine("✓ Draft approved!");
                break;
            }

            if (review.Content.Contains("HUMAN_INPUT_REQUESTED"))
            {
                if (_humanInterventionCount < MaxHumanInterventions)
                {
                    _humanInterventionCount++;
                    Console.WriteLine($"Human intervention {_humanInterventionCount}/{MaxHumanInterventions}");
                    var feedback = await humanAgent.GetFeedbackWithTimeoutAsync(10);
                    draft = await writerAgent.AdjustDraftAsync(draft.Content, feedback);
                }
                else
                {
                    Console.WriteLine("Max human interventions reached. Auto-finalizing...");
                    break;
                }
            }
            else
            {
                var feedback = "Please address the concerns raised in the review";
                draft = await writerAgent.AdjustDraftAsync(draft.Content, feedback);
            }
        }

        Console.WriteLine($"\n✓ Workflow completed after {_humanInterventionCount} human interventions");
    }

    private IChatCompletionService GetChatService()
    {
        var kernel = KernelFactory.CreateKernelWithGroq();
        return kernel.GetRequiredService<IChatCompletionService>();
    }
}

// Usage
var smartOrchestrator = new SmartRoutingOrchestrator(kernel);
await smartOrchestrator.ExecuteSmartWorkflowAsync("Your criteria");
```

### Example 10: Integration with External Systems

```csharp
public class ExternalSystemIntegration
{
    private readonly string _webhookUrl;

    public ExternalSystemIntegration(string webhookUrl)
    {
        _webhookUrl = webhookUrl;
    }

    public async Task ProcessAndNotifyAsync(string criteria)
    {
        Console.WriteLine("Processing announcement with external notifications...\n");

        var kernel = KernelFactory.CreateKernelWithGroq();
        var orchestrator = new ContentGenerationOrchestrator(kernel);

        try
        {
            // Notify start
            await NotifyExternalSystemAsync("workflow_started", 
                new { criteria = criteria, timestamp = DateTime.UtcNow });

            // Execute workflow
            await orchestrator.ExecuteWorkflowAsync(criteria);

            // Notify completion
            await NotifyExternalSystemAsync("workflow_completed",
                new { criteria = criteria, status = "success", timestamp = DateTime.UtcNow });

            Console.WriteLine("✓ External system notified");
        }
        catch (Exception ex)
        {
            // Notify failure
            await NotifyExternalSystemAsync("workflow_failed",
                new { criteria = criteria, error = ex.Message, timestamp = DateTime.UtcNow });

            throw;
        }
    }

    private async Task NotifyExternalSystemAsync(string eventType, object data)
    {
        try
        {
            using var client = new HttpClient();
            var json = System.Text.Json.JsonSerializer.Serialize(new
            {
                eventType = eventType,
                data = data
            });

            var content = new StringContent(
                json,
                System.Text.Encoding.UTF8,
                "application/json"
            );

            var response = await client.PostAsync(_webhookUrl, content);
            response.EnsureSuccessStatusCode();

            Console.WriteLine($"  → {eventType}: Notified");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ⚠ Notification failed: {ex.Message}");
        }
    }
}

// Usage
var integration = new ExternalSystemIntegration(
    "https://your-webhook-endpoint.com/notifications"
);
await integration.ProcessAndNotifyAsync("Your criteria here");
```

---

## Troubleshooting Examples

### Issue: "API Key Invalid"

**Problem**: 401 Unauthorized from Groq API

**Solution**:
```csharp
public static void ValidateApiKey()
{
    const string expectedPrefix = "gsk_";
    const string apiKey = "gsk_..."; // Your key

    if (!apiKey.StartsWith(expectedPrefix))
    {
        Console.WriteLine("❌ Invalid API key format. Must start with 'gsk_'");
        return;
    }

    if (apiKey.Length < 50)
    {
        Console.WriteLine("❌ API key too short. Check for truncation.");
        return;
    }

    Console.WriteLine("✓ API key format valid");
}
```

### Issue: Timeout Not Triggering

**Problem**: Human input wait doesn't timeout

**Debug Solution**:
```csharp
public async Task DebugTimeoutAsync()
{
    var agent = new OptionalHumanAgent("DebugAgent");

    Console.WriteLine($"[DEBUG] Starting timeout test: 5 seconds");
    var sw = Stopwatch.StartNew();

    var result = await agent.GetFeedbackWithTimeoutAsync(5);

    sw.Stop();
    Console.WriteLine($"[DEBUG] Timeout completed in {sw.ElapsedMilliseconds}ms");
    Console.WriteLine($"[DEBUG] Result: {result}");
    Console.WriteLine($"[DEBUG] Expected: ~5000ms");
}
```

### Issue: Agent Responses Malformed

**Problem**: Critic response doesn't match expected format

**Debug Solution**:
```csharp
public async Task DebugCriticResponseAsync()
{
    var kernel = KernelFactory.CreateKernelWithGroq();
    var chatService = kernel.GetRequiredService<IChatCompletionService>();

    var critic = new CriticAgent(chatService, "DebugCritic");
    var testDraft = "Test marketing announcement";

    var response = await critic.ReviewDraftAsync(testDraft);

    Console.WriteLine("[DEBUG] Raw Response:");
    Console.WriteLine(response.Content);
    Console.WriteLine("\n[DEBUG] Contains 'APPROVED':", response.Content?.Contains("APPROVED"));
    Console.WriteLine("[DEBUG] Contains 'HUMAN_INPUT_REQUESTED':", response.Content?.Contains("HUMAN_INPUT_REQUESTED"));
}
```

### Issue: Performance Degradation

**Problem**: Workflow takes too long

**Debug Solution**:
```csharp
public async Task DebugPerformanceAsync()
{
    var timings = new Dictionary<string, long>();

    // Kernel init
    var t1 = Stopwatch.StartNew();
    var kernel = KernelFactory.CreateKernelWithGroq();
    t1.Stop();
    timings["Kernel"] = t1.ElapsedMilliseconds;

    // Orchestrator
    var t2 = Stopwatch.StartNew();
    var orchestrator = new ContentGenerationOrchestrator(kernel);
    t2.Stop();
    timings["Orchestrator"] = t2.ElapsedMilliseconds;

    // Workflow
    var t3 = Stopwatch.StartNew();
    await orchestrator.ExecuteWorkflowAsync("test criteria");
    t3.Stop();
    timings["Workflow"] = t3.ElapsedMilliseconds;

    Console.WriteLine("\n[DEBUG] Performance Breakdown:");
    foreach (var (stage, ms) in timings)
    {
        Console.WriteLine($"  {stage}: {ms}ms");
    }

    // Identify bottleneck
    var max = timings.OrderByDescending(x => x.Value).First();
    Console.WriteLine($"\nBottleneck: {max.Key} ({max.Value}ms)");
}
```

---

## Complete Standalone Examples

### Self-Contained Example #1: Minimal Setup

```csharp
using ContentGenerationHITL;

class Program
{
    static async Task Main()
    {
        var kernel = KernelFactory.CreateKernelWithGroq();
        var orchestrator = new ContentGenerationOrchestrator(kernel);
        await orchestrator.ExecuteWorkflowAsync(
            "Generate announcement for new AI tool"
        );
    }
}
```

### Self-Contained Example #2: With User Interaction Simulation

```csharp
using ContentGenerationHITL;
using System.Diagnostics;

class Program
{
    static async Task Main()
    {
        var timer = Stopwatch.StartNew();

        try
        {
            var kernel = KernelFactory.CreateKernelWithGroq();
            Console.WriteLine("✓ Kernel initialized");

            var orchestrator = new ContentGenerationOrchestrator(kernel);
            Console.WriteLine("✓ Orchestrator created\n");

            await orchestrator.ExecuteWorkflowAsync(
                "Create a professional announcement for a new cloud analytics platform " +
                "targeting enterprise customers. Highlight real-time insights and " +
                "compliance features."
            );

            timer.Stop();
            Console.WriteLine($"\n✓ Completed in {timer.Elapsed.TotalSeconds:F2}s");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n✗ Error: {ex.Message}");
            timer.Stop();
        }
    }
}
```

---

**Last Updated**: May 2026
