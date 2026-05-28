# Automated Content Generation & Fact-Checking System with Human-in-the-Loop (HITL)

## Overview

This is a production-ready, end-to-end C# (.NET 9) console application demonstrating autonomous multi-agent orchestration with an optional, non-blocking Human-in-the-Loop (HITL) pattern using Microsoft Semantic Kernel. The system automates marketing content generation while maintaining compliance and brand alignment through intelligent agent collaboration.

## System Architecture

### Workflow Flow

```
Start
  ↓
[WriterAgent] → Generates initial draft based on criteria
  ↓
[CriticAgent] → Reviews for brand risks, compliance issues
  ↓
  Decision Tree:
  ├─ "APPROVED" → Workflow Terminates ✓
  ├─ "HUMAN_INPUT_REQUESTED" → Route to OptionalHumanAgent
  │   ↓
  │   [OptionalHumanAgent] → Non-blocking async console input (10s timeout)
  │   ├─ User provides feedback → Pass to WriterAgent
  │   └─ Timeout → "[OPT-OUT]" → Pass to WriterAgent with auto-resolution
  │   ↓
  └─ "MINOR_ISSUES" → Route back to WriterAgent for adjustment
    ↓
[WriterAgent] → Adjusts draft based on feedback
  ↓
Loop back to CriticAgent (max 3 iterations)
```

### Core Components

#### 1. **WriterAgent**
- **Role**: Generates and refines marketing announcements
- **Methods**:
  - `GenerateDraftAsync(criteria)`: Creates initial draft from marketing criteria
  - `AdjustDraftAsync(currentDraft, feedback)`: Refines draft based on feedback
- **Integration**: Uses `IChatCompletionService` for LLM calls

#### 2. **CriticAgent**
- **Role**: Reviews drafts for compliance, brand alignment, and quality
- **Methods**:
  - `ReviewDraftAsync(draft)`: Provides structured review with decision flags
- **Decision Outputs**:
  - `APPROVED` - Draft is ready to publish
  - `HUMAN_INPUT_REQUESTED` - Requires human review
  - `MINOR_ISSUES` - Minor revisions needed

#### 3. **OptionalHumanAgent**
- **Role**: Implements non-blocking async console input with timeout
- **Key Features**:
  - Displays countdown timer (10 seconds default)
  - Uses `Task.WhenAny` for async timeout handling
  - Returns `[OPT-OUT]` on timeout for graceful workflow continuation
  - Captures user feedback if provided within timeout window
- **Methods**:
  - `GetFeedbackWithTimeoutAsync(timeoutSeconds)`: Waits for user input or timeout

#### 4. **ContentGenerationOrchestrator**
- **Role**: Manages workflow orchestration and agent coordination
- **Features**:
  - Maintains chat history across iterations
  - Parses agent responses for decision routing
  - Enforces maximum iteration limits (default: 3)
  - Logs workflow progression

#### 5. **ContentGenerationTerminationStrategy**
- **Role**: Custom termination condition for agent group chat
- **Logic**: Terminates workflow when Critic Agent outputs "APPROVED"

#### 6. **ContentGenerationSelectionStrategy**
- **Role**: Intelligent agent routing based on workflow state
- **Routing Logic**:
  - After WriterAgent → Send to CriticAgent
  - After CriticAgent with "HUMAN_INPUT_REQUESTED" → Send to OptionalHumanAgent
  - After CriticAgent with "APPROVED" → Terminate
  - After OptionalHumanAgent → Send to WriterAgent

## Technical Configuration

### LLM Configuration (Groq API)

```csharp
Endpoint: "https://api.groq.com/openai/v1"
ModelID: "llama-3.1-8b-instant"
APIKey: ""
```

**Note**: The application uses the `OpenAIChatCompletionService` connector configured to target Groq's OpenAI-compatible endpoint, providing cost-effective LLM inference.

### Semantic Kernel Version & Dependencies

- **Microsoft.SemanticKernel**: v1.32.0 (Core framework)
- **Microsoft.SemanticKernel.Agents.Core**: v1.32.0 (Agent orchestration)
- **Microsoft.SemanticKernel.Connectors.OpenAI**: v1.32.0 (OpenAI/Groq compatibility)
- **Target Framework**: .NET 9.0

## Project Structure

```
ContentGenerationHITL/
├── Program.cs                              # Main entry point & all classes
├── ContentGenerationHITL.csproj           # Project configuration
└── README.md                              # This file
```

## Key Implementation Details

### Non-Blocking Async Timeout Pattern

The `OptionalHumanAgent` implements a sophisticated async timeout pattern without blocking:

```csharp
// Create two concurrent tasks
var countdownTask = DisplayCountdownAsync(timeoutSeconds);
var inputTask = GetUserInputAsync();

// Wait for whichever completes first
var completedTask = await Task.WhenAny(inputTask, countdownTask);

if (completedTask == countdownTask)
{
    // Timeout occurred - gracefully continue with [OPT-OUT]
    return "[OPT-OUT] - Human intervention timeout...";
}
else
{
    // User provided input within timeout window
    return userFeedback;
}
```

This approach:
- ✓ Non-blocking to other agents
- ✓ Responsive to user input
- ✓ Gracefully handles timeout
- ✓ Maintains async/await best practices

### Chat History Management

The orchestrator maintains a complete `List<ChatMessageContent>` that tracks:
- WriterAgent outputs
- CriticAgent reviews
- Human feedback (if provided)
- Final decisions

This enables:
- Full audit trail
- Context preservation across iterations
- Intelligent routing decisions

### Iteration Control & Graceful Degradation

- Maximum iterations: 3 (configurable)
- If max iterations reached: System finalizes with current draft
- Each iteration produces a complete feedback loop
- Prevents infinite loops while allowing refinement

## Running the Application

### Prerequisites

- .NET 9.0 SDK or later
- Valid Groq API key
- Internet connection (for API calls)

### Build & Run

```bash
# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Run the application
dotnet run
```

### Sample Output

```
=== Automated Content Generation & Fact-Checking System (HITL) ===

Input Criteria:
Generate a marketing announcement for a new AI-powered productivity tool...

Starting autonomous orchestration workflow...

================================================================================

[PHASE 1] Writer Agent - Generating Draft...
[Writer generates marketing announcement...]

[ITERATION 1]
--------------------------------------------------------------------------------

[PHASE 2] Critic Agent - Reviewing Draft...
[Critic reviews and may request human input...]

[PHASE 3] Optional Human Agent - Awaiting Input (Non-blocking with Timeout)...
→ Waiting for human input (timeout in 10 seconds)...
   Type your feedback or press ENTER to continue, or wait for auto-timeout:

[10 second countdown...]

✓ [OPT-OUT] - Human intervention timeout...
→ Timeout triggered. System auto-resolved as [OPT-OUT]. Routing to Writer Agent...

[PHASE 4] Writer Agent - Adjusting Draft...
[Writer refines based on feedback...]

[WORKFLOW SUMMARY]
Total Iterations: 1
Final Message: [Final approved content]

✓ Workflow completed successfully.
```

## Customization & Extension

### Modify Iteration Count
```csharp
const int maxIterations = 5; // In ContentGenerationOrchestrator.ExecuteWorkflowAsync()
```

### Adjust Timeout Duration
```csharp
await humanAgent.GetFeedbackWithTimeoutAsync(timeoutSeconds: 20); // In ExecuteWorkflowAsync()
```

### Customize Agent Prompts
Edit the prompt strings in:
- `WriterAgent.GenerateDraftAsync()`
- `WriterAgent.AdjustDraftAsync()`
- `CriticAgent.ReviewDraftAsync()`

### Add New Agents
1. Create a new agent class (e.g., `ComplianceAgent`)
2. Implement `GetReviewAsync()` method
3. Add routing logic to `ContentGenerationSelectionStrategy.NextAgentAsync()`
4. Update `ContentGenerationOrchestrator.ExecuteWorkflowAsync()`

## Production Considerations

### Error Handling
- ✓ Try-catch wrapper in Program.Main()
- ✓ Graceful fallback on timeout
- ✓ Exception logging with stack traces
- ✓ Input validation in console reads

### Performance
- ✓ Async/await throughout (no blocking)
- ✓ Efficient LLM calls via Semantic Kernel
- ✓ Minimal memory footprint
- ✓ Scalable to multiple workflows

### Security
- ✓ API key stored as constant (use environment variables in production)
- ✓ HTTPS endpoint for all LLM calls
- ✓ No sensitive data logged to console
- ✓ Input sanitization for user feedback

### Monitoring & Logging
- Console output shows each phase and iteration
- Chat history preserved for audit purposes
- Workflow summary logged at completion
- All agent decisions captured

## API Response Schema

### Critic Agent Expected Response Format

```
"APPROVED - The announcement is ready to publish."

OR

"HUMAN_INPUT_REQUESTED - [Specific concerns/issues]"

OR

"MINOR_ISSUES - [What needs fixing]"
```

The orchestrator parses these responses to determine routing.

## Troubleshooting

### "No chat completion service registered"
**Cause**: Kernel not properly initialized
**Solution**: Ensure `KernelFactory.CreateKernelWithGroq()` is called before agent creation

### API Timeout Errors
**Cause**: Groq endpoint unreachable or slow
**Solution**: Check internet connection, verify endpoint URL, check API key validity

### User Input Not Captured
**Cause**: Console input race condition
**Solution**: Ensure terminal is focused; input task may timeout faster than expected

### Agent Loops Infinitely
**Cause**: Critic response not matching expected format
**Solution**: Check Critic Agent prompt; verify response contains "APPROVED" or "HUMAN_INPUT_REQUESTED"

## License & Credits

This implementation demonstrates best practices from:
- Microsoft Semantic Kernel documentation
- Async/await patterns in C#
- Multi-agent orchestration design patterns
- Human-in-the-Loop machine learning workflows

## Future Enhancements

- [ ] Persistence layer (store chat history to database)
- [ ] Multiple LLM provider support (Azure OpenAI, Anthropic)
- [ ] Advanced routing with ML-based decision making
- [ ] Web UI for human feedback interface
- [ ] Batch processing for multiple content items
- [ ] Configurable agent personalities and behaviors
- [ ] Performance metrics and cost tracking

---

**Last Updated**: May 2026
**Version**: 1.0.0
**Status**: Production-Ready
