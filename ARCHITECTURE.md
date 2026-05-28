# Architecture & Design Patterns Documentation

## System Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────┐
│                    ContentGenerationHITL System                      │
└─────────────────────────────────────────────────────────────────────┘

                            ┌──────────────┐
                            │   Kernel     │
                            │   (Groq)     │
                            └──────┬───────┘
                                   │
        ┌──────────────────────────┴──────────────────────────┐
        │                                                     │
        ▼                                                     ▼
┌──────────────────┐                            ┌──────────────────┐
│  WriterAgent     │                            │ CriticAgent      │
│  - GenerateDraft │──────────────────────────► │ - ReviewDraft    │
│  - AdjustDraft   │  Chat History              │ - Decision Logic │
└──────────────────┘                            └────────┬─────────┘
        ▲                                                │
        │                                    ┌───────────┼───────────┐
        │                                    │           │           │
        │                            "APPROVED"  "HUMAN_INPUT_REQUESTED"
        │                                    │           │           │
        │                                    ▼           ▼           │
        │                              [TERMINATE]   [HumanAgent]   │
        │                                           (Timeout/Input) │
        │                                                │           │
        └────────────────────────────────────────────────┴───────────┘
                            Feedback Loop
                            (Max 3 Iterations)
```

## Component Interactions

### 1. Initialization Phase

```
Program.Main()
    ↓
KernelFactory.CreateKernelWithGroq()
    ├─ Create Kernel Builder
    ├─ Configure OpenAI Connector for Groq
    ├─ Set Model: llama-3.1-8b-instant
    └─ Return Configured Kernel
    ↓
ContentGenerationOrchestrator(kernel)
    ├─ Initialize Kernel Reference
    ├─ Extract IChatCompletionService
    └─ Ready for Workflow
```

### 2. Workflow Execution Phase

```
ExecuteWorkflowAsync(criteria)
    ├─ Create Agents
    │   ├─ WriterAgent (uses ChatService)
    │   ├─ CriticAgent (uses ChatService)
    │   └─ OptionalHumanAgent (console I/O)
    │
    ├─ Phase 1: Writer generates draft
    │   └─ WriterAgent.GenerateDraftAsync(criteria)
    │       ├─ Construct prompt
    │       ├─ Call Groq API via Semantic Kernel
    │       └─ Return ChatMessageContent (Assistant role)
    │
    ├─ Iteration Loop (while iteration < maxIterations)
    │   │
    │   ├─ Phase 2: Critic reviews draft
    │   │   └─ CriticAgent.ReviewDraftAsync(draft)
    │   │       ├─ Construct review prompt
    │   │       ├─ Call Groq API via Semantic Kernel
    │   │       └─ Parse decision keywords
    │   │
    │   ├─ Decision Point (ParseCriticResponse)
    │   │   ├─ If "APPROVED" → Break loop
    │   │   ├─ If "HUMAN_INPUT_REQUESTED" → Phase 3
    │   │   └─ Else → Phase 4
    │   │
    │   ├─ Phase 3: Optional Human Input [CONDITIONAL]
    │   │   └─ OptionalHumanAgent.GetFeedbackWithTimeoutAsync(10s)
    │   │       ├─ Display countdown timer
    │   │       ├─ Create two concurrent tasks:
    │   │       │   ├─ GetUserInputAsync (reads console)
    │   │       │   └─ DisplayCountdownAsync (waits 10s)
    │   │       ├─ Task.WhenAny (whichever completes first)
    │   │       └─ Return feedback or "[OPT-OUT]"
    │   │
    │   └─ Phase 4: Writer adjusts draft [IF FEEDBACK]
    │       └─ WriterAgent.AdjustDraftAsync(draft, feedback)
    │           ├─ Construct adjustment prompt
    │           ├─ Call Groq API via Semantic Kernel
    │           └─ Return ChatMessageContent (Assistant role)
    │
    └─ Final: Summary & Exit
```

## Design Patterns Used

### 1. **Strategy Pattern** (Agent Selection & Termination)

```csharp
// ContentGenerationSelectionStrategy implements SelectionStrategy
// Determines which agent to invoke next based on state

// ContentGenerationTerminationStrategy implements TerminationStrategy
// Determines when workflow should end
```

**Benefits**:
- Decouples routing logic from agent implementation
- Easy to modify workflow without changing agents
- Testable in isolation

### 2. **Factory Pattern** (Kernel Creation)

```csharp
public static class KernelFactory
{
    public static Kernel CreateKernelWithGroq()
    {
        // Encapsulates complex Kernel setup logic
        // Single place to manage Groq configuration
        // Easy to swap providers
    }
}
```

**Benefits**:
- Centralized configuration management
- Consistency across all kernel instances
- Simple to modify endpoint/model

### 3. **Agent Pattern** (Multi-Agent Orchestration)

```csharp
// WriterAgent, CriticAgent, OptionalHumanAgent
// Each agent has specific responsibilities
// Communicate via ChatMessageContent
// Orchestrated via ContentGenerationOrchestrator
```

**Benefits**:
- Single Responsibility Principle
- Reusable agents
- Clear message flow
- Extensible architecture

### 4. **Async/Await Pattern** (Non-Blocking Operations)

```csharp
public async Task<string> GetFeedbackWithTimeoutAsync(int timeoutSeconds)
{
    var inputTask = GetUserInputAsync();
    var countdownTask = DisplayCountdownAsync(timeoutSeconds);
    
    var completedTask = await Task.WhenAny(inputTask, countdownTask);
    // Race condition: first to complete wins
}
```

**Benefits**:
- Non-blocking I/O
- Responsive user interface
- Efficient resource usage
- Natural timeout handling

### 5. **Chain of Responsibility Pattern** (Agent Routing)

```
WriterAgent → CriticAgent → (HumanAgent || WriterAgent || END)
```

**Benefits**:
- Sequential agent execution
- Flexible routing based on state
- Easy to insert/remove agents

### 6. **Observer Pattern** (Chat History)

```csharp
// ChatHistory as shared state
// Each agent reads previous messages
// Each agent appends new messages
// Orchestrator monitors for termination conditions
```

**Benefits**:
- Centralized context management
- Full audit trail
- Easy to replay/debug

## Asynchronous Execution Flow

### Non-Blocking Timeout Mechanism

```csharp
// Problem: How to wait for user input without blocking workflow?

// Solution: Use Task.WhenAny with concurrent tasks

// Create Task 1: Wait for user input
Task<string> userInputTask = GetUserInputAsync();

// Create Task 2: Wait for timeout
Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(10));

// Wait for whichever completes first
Task completedTask = await Task.WhenAny(userInputTask, timeoutTask);

// Determine which completed
if (completedTask == timeoutTask)
{
    // Timeout occurred - proceed with [OPT-OUT]
}
else
{
    // User provided input - proceed with user feedback
}
```

### Console Input Handling

```csharp
private async Task<string> GetUserInputAsync()
{
    // Run Console.ReadLine() on thread pool to avoid blocking
    return await Task.Run(() =>
    {
        try
        {
            var input = Console.ReadLine();
            return input ?? string.Empty;
        }
        catch (Exception ex)
        {
            return string.Empty;
        }
    });
}
```

## LLM Integration Architecture

### Semantic Kernel Integration Flow

```
Application Layer
    ↓
Semantic Kernel
├─ Agent Framework (AgentGroupChat)
├─ Chat Completion Service
└─ Connector Infrastructure
    ↓
OpenAI Connector (configured for Groq)
    ├─ Endpoint: https://api.groq.com/openai/v1
    ├─ Model: llama-3.1-8b-instant
    ├─ Authentication: API Key
    └─ Request/Response Handling
    ↓
Groq API
    ├─ LLM Processing
    ├─ Response Generation
    └─ Token Counting
    ↓
Response Back to Application
```

### Prompt Engineering Strategy

Each agent uses specialized prompts:

**WriterAgent Prompts**:
- Generation: Market-specific instructions, audience targeting, tone guidelines
- Adjustment: Current content + feedback context + refinement instructions

**CriticAgent Prompts**:
- Review criteria: Brand alignment, compliance, accuracy, quality, tone
- Decision framework: APPROVED / HUMAN_INPUT_REQUESTED / MINOR_ISSUES

**HumanAgent Prompts**: N/A (pure console interaction)

## State Management

### Chat History

```csharp
List<ChatMessageContent> chatHistory = new()
{
    // Message 1: WriterAgent output
    new ChatMessageContent(AuthorRole.Assistant, "Draft content..."),
    
    // Message 2: CriticAgent output
    new ChatMessageContent(AuthorRole.Assistant, "Review: APPROVED..."),
    
    // Message 3: Human feedback
    new ChatMessageContent(AuthorRole.User, "Add pricing section..."),
    
    // Message 4: WriterAgent adjustment
    new ChatMessageContent(AuthorRole.Assistant, "Revised content..."),
    
    // ... continues for each iteration
};
```

**Maintained By**: ContentGenerationOrchestrator
**Accessible To**: All agents (read-only for most)
**Used For**: Context preservation, decision making, audit trail

## Error Handling Strategy

```
Try
│
├─ Kernel Initialization Error
│  └─ Log & Exit
│
├─ LLM API Error
│  ├─ Connection timeout
│  ├─ Invalid API key
│  ├─ Rate limiting
│  └─ Log & Fallback
│
├─ Agent Processing Error
│  ├─ Invalid response format
│  ├─ Missing decision keyword
│  └─ Log & Default routing
│
├─ Console I/O Error
│  ├─ Input reading timeout
│  ├─ Terminal unavailable
│  └─ Graceful degradation
│
└─ Catch
   └─ Log to Console
```

## Performance Considerations

### Latency Sources

1. **Kernel Initialization**: ~500ms (one-time)
2. **API Round-Trip**: 
   - WriterAgent: 2-5s
   - CriticAgent: 2-5s
   - Per iteration: 4-10s
3. **Human Timeout**: 10s (fixed)
4. **Network Jitter**: ±500ms

### Optimization Opportunities

```csharp
// 1. Connection Pooling
var kernel = KernelFactory.CreateKernelWithGroq();
// Reuse same kernel for all agents

// 2. Parallel API Calls (future)
var criticTask = criticAgent.ReviewDraftAsync(draft);
var humanTask = humanAgent.GetFeedbackWithTimeoutAsync(10);
await Task.WhenAll(criticTask, humanTask);

// 3. Response Caching (for identical prompts)
Dictionary<string, string> promptCache = new();

// 4. Streaming (for large responses)
// Use IAsyncEnumerable<StreamingChatMessageContent>
```

## Extensibility Points

### Adding New Agents

1. Create agent class inheriting from base pattern
2. Implement async method returning ChatMessageContent
3. Update SelectionStrategy.NextAgentAsync()
4. Add new decision keywords to ParseCriticResponse()

### Adding New LLM Providers

1. Update KernelFactory to support new provider
2. Add new connector via Kernel.CreateBuilder()
3. Modify endpoint/model configuration
4. Update API key handling

### Modifying Workflow Logic

1. Update SelectionStrategy for routing changes
2. Update TerminationStrategy for end conditions
3. Modify ExecuteWorkflowAsync for new phases
4. Add new agent types as needed

### Implementing Persistence

1. Add database layer (Entity Framework Core)
2. Serialize ChatHistory to database
3. Load history on workflow restart
4. Track metrics (time, iterations, costs)

## Security Considerations

### API Key Management

```csharp
// ❌ DON'T: Hardcode in source
const string apiKey = "gsk_...";

// ✓ DO: Use environment variable
var apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY")
    ?? throw new InvalidOperationException("Missing API key");

// ✓ BETTER: Use secure configuration
using var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .Build();
var apiKey = config["Groq:ApiKey"];
```

### Input Validation

```csharp
// Validate human feedback
if (string.IsNullOrWhiteSpace(userFeedback))
{
    return "[OPT-OUT] - No input provided";
}

// Sanitize output
feedback = Regex.Replace(feedback, @"[^\w\s\-.,]", "");
```

### Response Validation

```csharp
// Verify agent responses contain expected keywords
var decision = ParseCriticResponse(criticResponse);
if (decision == CriticDecision.Unknown)
{
    // Log warning, apply default routing
}
```

## Testing Strategy

### Unit Tests (Mock-based)

```csharp
[TestClass]
public class WriterAgentTests
{
    [TestMethod]
    public async Task GenerateDraftAsync_WithValidCriteria_ReturnsContent()
    {
        // Arrange
        var mockService = new Mock<IChatCompletionService>();
        var agent = new WriterAgent(mockService.Object, "Test");
        
        // Act
        var result = await agent.GenerateDraftAsync("test criteria");
        
        // Assert
        Assert.IsNotNull(result);
    }
}
```

### Integration Tests (Live API)

```csharp
[TestClass]
public class EndToEndTests
{
    [TestMethod]
    [Timeout(60000)] // 60 second timeout
    public async Task ExecuteWorkflowAsync_CompletesSuccessfully()
    {
        // Full workflow execution test
        var kernel = KernelFactory.CreateKernelWithGroq();
        var orchestrator = new ContentGenerationOrchestrator(kernel);
        
        // Act & Assert
        await orchestrator.ExecuteWorkflowAsync("test criteria");
    }
}
```

### Performance Tests

```csharp
var stopwatch = Stopwatch.StartNew();
await orchestrator.ExecuteWorkflowAsync(criteria);
stopwatch.Stop();

Assert.IsTrue(stopwatch.ElapsedMilliseconds < 60000, 
    "Workflow exceeded 60 second timeout");
```

## Deployment Architecture

### Development

```
Local Machine
├─ dotnet run
└─ Debug console output
```

### Production

```
Azure App Service / Container
├─ .NET Runtime 9.0
├─ Environment Variables (Groq API Key)
├─ Logging to Application Insights
└─ Health checks enabled
```

### Scalability

```
For batch processing:
├─ Message Queue (Service Bus)
├─ Distributed Task Processing
├─ Concurrent workflow instances
└─ Result aggregation & reporting
```

---

**Last Updated**: May 2026
