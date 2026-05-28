# API Reference Documentation

## Complete Class & Method Reference

---

## namespace ContentGenerationHITL

### class Program

Entry point for the console application.

#### Methods

##### `static async Task Main(string[] args)`

- **Description**: Main entry point for the application
- **Parameters**:
  - `args` (string[]): Command-line arguments
- **Returns**: Task
- **Exceptions**: 
  - Catches and logs any exceptions during execution
- **Example**:
  ```csharp
  dotnet run
  ```

---

### class KernelFactory

Factory class for creating and configuring Semantic Kernel with Groq API.

#### Static Methods

##### `public static Kernel CreateKernelWithGroq()`

Creates a configured Kernel instance for Groq API integration.

- **Description**: Initializes Semantic Kernel with OpenAI-compatible Groq connector
- **Parameters**: None
- **Returns**: `Kernel` - Fully configured and ready-to-use kernel
- **Exceptions**: 
  - `InvalidOperationException` - If configuration fails
- **Configuration**:
  - Endpoint: `https://api.groq.com/openai/v1`
  - Model: `llama-3.1-8b-instant`
  - API Key: ``
- **Example**:
  ```csharp
  var kernel = KernelFactory.CreateKernelWithGroq();
  var chatService = kernel.GetRequiredService<IChatCompletionService>();
  ```

---

### class ContentGenerationOrchestrator

Orchestrates the multi-agent workflow for content generation with HITL capabilities.

#### Constructor

##### `public ContentGenerationOrchestrator(Kernel kernel)`

- **Description**: Initializes orchestrator with configured kernel
- **Parameters**:
  - `kernel` (Kernel): Semantic Kernel instance
- **Exceptions**:
  - `ArgumentNullException` - If kernel is null
  - `InvalidOperationException` - If chat completion service not available

#### Methods

##### `public async Task ExecuteWorkflowAsync(string criteria)`

Executes the complete workflow: WriterAgent → CriticAgent → [OptionalHumanAgent] → loop

- **Description**: Main orchestration method that manages the entire workflow
- **Parameters**:
  - `criteria` (string): Marketing announcement criteria and requirements
- **Returns**: Task (async)
- **Exceptions**:
  - `ArgumentNullException` - If criteria is null or empty
  - `InvalidOperationException` - If workflow execution fails
  - `OperationCanceledException` - If cancellation requested
- **Behavior**:
  - Initializes three agents
  - Maintains chat history across iterations
  - Routes agents based on critic feedback
  - Enforces maximum 3 iterations
  - Logs workflow progression to console
- **Example**:
  ```csharp
  var orchestrator = new ContentGenerationOrchestrator(kernel);
  await orchestrator.ExecuteWorkflowAsync(
      "Generate announcement for AI tool targeting Fortune 500 companies");
  ```

##### `private (CriticDecision Decision, bool Flagged) ParseCriticResponse(string response)`

Parses critic agent response to determine routing decision.

- **Description**: Analyzes critic response text for decision keywords
- **Parameters**:
  - `response` (string): Critic agent response text
- **Returns**: Tuple of `(CriticDecision, bool)` - Decision type and flagged status
- **Logic**:
  - Returns `(Approved, false)` if response contains "APPROVED"
  - Returns `(HumanInputRequested, true)` if contains "HUMAN_INPUT_REQUESTED" or "FLAG"
  - Returns `(ReviewNeeded, false)` otherwise
- **Example**:
  ```csharp
  var (decision, flagged) = ParseCriticResponse("APPROVED - Content is ready");
  // decision == CriticDecision.Approved
  // flagged == false
  ```

---

### class WriterAgent

Generates and refines marketing content drafts using LLM.

#### Constructor

##### `public WriterAgent(IChatCompletionService chatService, string agentName)`

- **Description**: Initializes writer agent with chat service
- **Parameters**:
  - `chatService` (IChatCompletionService): Chat completion service instance
  - `agentName` (string): Name identifier for logging
- **Exceptions**:
  - `ArgumentNullException` - If chatService is null

#### Methods

##### `public async Task<ChatMessageContent> GenerateDraftAsync(string criteria)`

Generates initial marketing announcement draft.

- **Description**: Creates draft announcement based on marketing criteria
- **Parameters**:
  - `criteria` (string): Marketing requirements and targeting info
- **Returns**: `Task<ChatMessageContent>` - Assistant message with draft content
- **Response Content**: 
  - 150-250 word marketing announcement
  - Professional, innovative tone
  - Clear differentiators and CTA
- **Example**:
  ```csharp
  var agent = new WriterAgent(chatService, "WriterAgent");
  var draft = await agent.GenerateDraftAsync("AI tool for enterprise");
  Console.WriteLine(draft.Content);
  ```

##### `public async Task<ChatMessageContent> AdjustDraftAsync(string currentDraft, string feedback)`

Refines draft based on feedback.

- **Description**: Revises announcement addressing feedback concerns
- **Parameters**:
  - `currentDraft` (string): Current draft content
  - `feedback` (string): Feedback/review from critic or human
- **Returns**: `Task<ChatMessageContent>` - Assistant message with revised draft
- **Behavior**:
  - Preserves professional tone and brand alignment
  - Addresses all concerns in feedback
  - Maintains original structure if possible
- **Example**:
  ```csharp
  var feedback = "Add information about pricing and ROI";
  var revised = await agent.AdjustDraftAsync(draft.Content, feedback);
  ```

---

### class CriticAgent

Reviews drafts for brand alignment, compliance, and quality.

#### Constructor

##### `public CriticAgent(IChatCompletionService chatService, string agentName)`

- **Description**: Initializes critic agent with chat service
- **Parameters**:
  - `chatService` (IChatCompletionService): Chat completion service instance
  - `agentName` (string): Name identifier for logging

#### Methods

##### `public async Task<ChatMessageContent> ReviewDraftAsync(string draft)`

Reviews draft for compliance and brand fit.

- **Description**: Analyzes announcement for brand risks, compliance, and quality
- **Parameters**:
  - `draft` (string): Draft content to review
- **Returns**: `Task<ChatMessageContent>` - Assistant message with review and decision
- **Review Criteria**:
  1. Brand alignment and tone
  2. Compliance and legal concerns
  3. Accuracy of claims
  4. Professional quality
  5. Audience appropriateness
- **Response Format**: One of:
  - `"APPROVED - The announcement is ready to publish."`
  - `"HUMAN_INPUT_REQUESTED - [Specific concerns]"`
  - `"MINOR_ISSUES - [What needs fixing]"`
- **Example**:
  ```csharp
  var agent = new CriticAgent(chatService, "CriticAgent");
  var review = await agent.ReviewDraftAsync(draftContent);
  Console.WriteLine(review.Content);
  ```

---

### class OptionalHumanAgent

Implements non-blocking async console input with timeout for human intervention.

#### Constructor

##### `public OptionalHumanAgent(string agentName)`

- **Description**: Initializes human agent
- **Parameters**:
  - `agentName` (string): Name identifier for logging

#### Methods

##### `public async Task<string> GetFeedbackWithTimeoutAsync(int timeoutSeconds)`

Waits for user input with timeout, using Task.WhenAny pattern.

- **Description**: Non-blocking async console input with configurable timeout
- **Parameters**:
  - `timeoutSeconds` (int): Timeout duration in seconds (default: 10)
- **Returns**: `Task<string>` - User feedback or "[OPT-OUT]" message
- **Behavior**:
  - Displays countdown timer
  - Creates concurrent input and timeout tasks
  - Returns on first-completed task via `Task.WhenAny`
  - Returns "[OPT-OUT]" if timeout occurs
  - Returns empty string if user presses Enter without typing
- **Exceptions**:
  - Catches and logs console I/O exceptions
- **Example**:
  ```csharp
  var agent = new OptionalHumanAgent("HumanAgent");
  
  // Wait with 10-second timeout (default)
  var feedback = await agent.GetFeedbackWithTimeoutAsync(10);
  
  if (feedback.Contains("[OPT-OUT]"))
  {
      Console.WriteLine("Timeout - auto-resolved");
  }
  else
  {
      Console.WriteLine($"User feedback: {feedback}");
  }
  ```

##### `private async Task<string> GetUserInputAsync()`

Reads user input from console asynchronously.

- **Description**: Non-blocking console input using Task.Run
- **Parameters**: None
- **Returns**: `Task<string>` - User input text
- **Behavior**:
  - Runs `Console.ReadLine()` on thread pool to avoid blocking
  - Returns empty string on exception
- **Thread Safety**: Safe for concurrent execution

##### `private async Task DisplayCountdownAsync(int totalSeconds)`

Displays countdown timer during human input wait.

- **Description**: Shows remaining seconds before timeout
- **Parameters**:
  - `totalSeconds` (int): Total seconds to countdown
- **Returns**: Task (completes after timeout)
- **Behavior**:
  - Creates cancellable delay task
  - Completes when timeout expires
  - Can be cancelled if input received

---

### enum CriticDecision

Decision enumeration for critic agent responses.

#### Values

- `Approved` - Draft approved and ready to publish
- `HumanInputRequested` - Human review needed
- `ReviewNeeded` - Minor adjustments required

#### Usage

```csharp
var (decision, flagged) = ParseCriticResponse(response);
switch (decision)
{
    case CriticDecision.Approved:
        // End workflow
        break;
    case CriticDecision.HumanInputRequested:
        // Route to human agent
        break;
    case CriticDecision.ReviewNeeded:
        // Route to writer for adjustment
        break;
}
```

---

### class ContentGenerationTerminationStrategy

Custom termination strategy for agent group chat.

#### Inheritance

- Inherits from: `TerminationStrategy` (Semantic Kernel)

#### Methods

##### `public override async Task<bool> ShouldAgentLoopTerminateAsync(Agent agent, IReadOnlyList<ChatMessageContent> history, CancellationToken cancellationToken = default)`

Determines when workflow should terminate.

- **Description**: Checks if termination condition is met
- **Parameters**:
  - `agent` (Agent): Current agent
  - `history` (IReadOnlyList<ChatMessageContent>): Chat history
  - `cancellationToken` (CancellationToken): Cancellation token
- **Returns**: `Task<bool>` - True if workflow should terminate
- **Logic**:
  - Terminates if last assistant message contains "APPROVED"
  - Otherwise continues
- **Example**:
  ```csharp
  var strategy = new ContentGenerationTerminationStrategy();
  var shouldTerminate = await strategy.ShouldAgentLoopTerminateAsync(
      currentAgent, 
      chatHistory);
  ```

---

### class ContentGenerationSelectionStrategy

Custom selection strategy for intelligent agent routing.

#### Constructor

##### `public ContentGenerationSelectionStrategy(List<string> agentNames)`

- **Description**: Initializes selection strategy with available agents
- **Parameters**:
  - `agentNames` (List<string>): List of agent names for routing

#### Inheritance

- Inherits from: `SelectionStrategy` (Semantic Kernel)

#### Methods

##### `public override async Task<Agent> NextAgentAsync(Agent agent, IReadOnlyList<ChatMessageContent> history, CancellationToken cancellationToken = default)`

Determines next agent to speak.

- **Description**: Routes to next agent based on current state
- **Parameters**:
  - `agent` (Agent): Current agent
  - `history` (IReadOnlyList<ChatMessageContent>): Chat history
  - `cancellationToken` (CancellationToken): Cancellation token
- **Returns**: `Task<Agent>` - Next agent to execute
- **Routing Logic**:
  - After WriterAgent → CriticAgent
  - After CriticAgent with "HUMAN_INPUT_REQUESTED" → HumanAgent
  - After CriticAgent with "APPROVED" → Return current (end loop)
  - After CriticAgent with issues → WriterAgent (adjust)
  - After HumanAgent → WriterAgent (adjust)
- **Example**:
  ```csharp
  var strategy = new ContentGenerationSelectionStrategy(
      new List<string> { "WriterAgent", "CriticAgent", "HumanAgent" });
  
  var nextAgent = await strategy.NextAgentAsync(currentAgent, chatHistory);
  ```

---

## Key Data Types

### ChatMessageContent

Represents a single message in conversation history.

- **Properties**:
  - `Content` (string?): Message text
  - `Role` (AuthorRole): Sender role (User, Assistant, System)
  - `Metadata` (Dictionary<string, object>?): Additional metadata

- **Constructor**:
  ```csharp
  new ChatMessageContent(AuthorRole.Assistant, "Response text")
  new ChatMessageContent(AuthorRole.User, "User input")
  ```

### AuthorRole

Enumeration for message source.

- `User` - User/Human input
- `Assistant` - AI Agent response
- `System` - System message

### IChatCompletionService

Interface for LLM chat completion calls.

- **Methods**:
  - `GetChatMessageContentAsync()` - Get completion for chat history

---

## Configuration Properties

### Groq API Configuration

```csharp
string Endpoint = "https://api.groq.com/openai/v1";
string ModelId = "llama-3.1-8b-instant";
string ApiKey = "";
```

### Workflow Configuration

```csharp
int TimeoutSeconds = 10;              // Human input timeout
int MaxIterations = 3;                // Maximum workflow iterations
int InitialDelayMs = 1000;            // Retry backoff delay
```

---

## Exception Handling

### Thrown Exceptions

| Exception | Scenario |
|-----------|----------|
| `ArgumentNullException` | Null kernel, chat service, or criteria |
| `InvalidOperationException` | Missing configuration, failed initialization |
| `OperationCanceledException` | Workflow cancelled |
| `HttpRequestException` | API connectivity issues |
| `TaskCanceledException` | Task timeout |

### Exception Handling Example

```csharp
try
{
    await orchestrator.ExecuteWorkflowAsync(criteria);
}
catch (ArgumentNullException ex)
{
    Console.WriteLine($"Configuration error: {ex.Message}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"API error: {ex.Message}");
}
catch (Exception ex)
{
    Console.WriteLine($"Unexpected error: {ex.Message}");
    Console.WriteLine($"Stack: {ex.StackTrace}");
}
```

---

## Usage Patterns

### Basic Workflow Execution

```csharp
var kernel = KernelFactory.CreateKernelWithGroq();
var orchestrator = new ContentGenerationOrchestrator(kernel);

await orchestrator.ExecuteWorkflowAsync("Your marketing criteria here");
```

### Custom Timeout

```csharp
var humanAgent = new OptionalHumanAgent("HumanAgent");
var feedback = await humanAgent.GetFeedbackWithTimeoutAsync(timeoutSeconds: 20);
```

### Multiple Workflows

```csharp
var kernel = KernelFactory.CreateKernelWithGroq();
var orchestrator = new ContentGenerationOrchestrator(kernel);

var criteriaList = new List<string>
{
    "Criteria 1",
    "Criteria 2",
    "Criteria 3"
};

foreach (var criteria in criteriaList)
{
    await orchestrator.ExecuteWorkflowAsync(criteria);
}
```

---

## Performance Characteristics

### Time Complexity

| Operation | Time |
|-----------|------|
| Kernel Initialization | O(1) - ~500ms |
| Agent LLM Call | O(n) - n = prompt length |
| WriterAgent Draft | 2-5s |
| CriticAgent Review | 2-5s |
| Human Timeout | O(t) - t = timeout seconds |
| Full Iteration | 5-15s |

### Space Complexity

| Data Structure | Space |
|----------------|-------|
| Chat History | O(n) - n = message count |
| Agent State | O(1) |
| Configuration | O(1) |

### Typical Execution Timeline

```
Total Time: ~15-45 seconds
├─ Kernel init: 500ms
├─ Writer draft: 2-5s
├─ Critic review: 2-5s
├─ Human timeout: 0-10s
└─ [Iteration loop if needed]
```

---

**Last Updated**: May 2026
**Version**: 1.0.0
**API Stability**: Stable
