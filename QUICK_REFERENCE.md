# 🚀 Quick Reference Card

## Getting Started (5 Minutes)

```bash
# 1. Navigate to project
cd C:\sateesh\AI_Human_In_The_Loop1

# 2. Restore packages
dotnet restore

# 3. Build project
dotnet build

# 4. Run application
dotnet run

# 5. Test Human-in-Loop
# When prompted: Type feedback OR wait 10 seconds
```

---

## Configuration at a Glance

### Groq API Settings
```
Endpoint:    https://api.groq.com/openai/v1
Model:       llama-3.1-8b-instant
API Key:     
Framework:   .NET 9.0
```

### Workflow Settings
```
Timeout:           10 seconds
Max Iterations:    3
Retry Backoff:     Exponential (1s, 2s, 4s)
```

---

## Core Classes

### KernelFactory
**Purpose**: Create configured Kernel for Groq
```csharp
var kernel = KernelFactory.CreateKernelWithGroq();
```

### ContentGenerationOrchestrator
**Purpose**: Manage workflow orchestration
```csharp
var orchestrator = new ContentGenerationOrchestrator(kernel);
await orchestrator.ExecuteWorkflowAsync(criteria);
```

### WriterAgent
**Purpose**: Generate/revise announcements
```csharp
var agent = new WriterAgent(chatService, "WriterAgent");
var draft = await agent.GenerateDraftAsync(criteria);
var revised = await agent.AdjustDraftAsync(draft, feedback);
```

### CriticAgent
**Purpose**: Review for compliance/quality
```csharp
var agent = new CriticAgent(chatService, "CriticAgent");
var review = await agent.ReviewDraftAsync(draft);
```

### OptionalHumanAgent
**Purpose**: Non-blocking console input with timeout
```csharp
var agent = new OptionalHumanAgent("HumanAgent");
var feedback = await agent.GetFeedbackWithTimeoutAsync(10);
```

---

## Workflow Flow

```
START
  ↓
WriterAgent.GenerateDraftAsync(criteria)
  ↓
Loop (max 3 times):
  ├─ CriticAgent.ReviewDraftAsync(draft)
  ├─ Decision:
  │  ├─ "APPROVED" → END
  │  ├─ "HUMAN_INPUT_REQUESTED" → OptionalHumanAgent
  │  └─ "MINOR_ISSUES" → WriterAgent.AdjustDraftAsync()
  └─ Loop back
  ↓
END
```

---

## Key Methods

### Execute Main Workflow
```csharp
await orchestrator.ExecuteWorkflowAsync(criteria);
```

### Generate Draft
```csharp
var draft = await writer.GenerateDraftAsync(criteria);
```

### Review Draft
```csharp
var review = await critic.ReviewDraftAsync(draft.Content);
```

### Get Human Feedback
```csharp
var feedback = await human.GetFeedbackWithTimeoutAsync(10);
```

### Adjust Draft
```csharp
var revised = await writer.AdjustDraftAsync(draft, feedback);
```

---

## Expected Responses

### Critic Agent Responses
- **APPROVED** - Ready to publish
- **HUMAN_INPUT_REQUESTED** - Needs human review
- **MINOR_ISSUES** - Minor revisions needed

### Human Agent Responses
- User feedback (if typed within timeout)
- **[OPT-OUT]** (if timeout expires)

---

## Common Tasks

### Run with Custom Timeout
```csharp
await human.GetFeedbackWithTimeoutAsync(20); // 20 seconds
```

### Process Multiple Announcements
```csharp
foreach (var criteria in criteriaList)
{
    await orchestrator.ExecuteWorkflowAsync(criteria);
}
```

### Direct Agent Usage
```csharp
var writer = new WriterAgent(chatService, "Writer");
var critic = new CriticAgent(chatService, "Critic");
var draft = await writer.GenerateDraftAsync(criteria);
var review = await critic.ReviewDraftAsync(draft.Content);
```

### Error Handling
```csharp
try
{
    await orchestrator.ExecuteWorkflowAsync(criteria);
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"API Error: {ex.Message}");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}
```

---

## Performance Targets

```
Kernel Init:        ~500ms
Writer Draft:       2-5s
Critic Review:      2-5s
Human Timeout:      ~10s (configurable)
Full Iteration:     5-15s
Total Workflow:     15-45s
```

---

## Troubleshooting Quick Fixes

| Issue | Solution |
|-------|----------|
| API Key Invalid | Check Groq console for valid key |
| API Timeout | Verify internet connection |
| No Response | Check endpoint URL |
| Timeout Not Working | Check Task.WhenAny logic |
| Agent Loops | Verify response format |

---

## File Structure

```
ContentGenerationHITL/
├─ Program.cs (450 lines)
├─ ContentGenerationHITL.csproj
├─ README.md
├─ SETUP_GUIDE.md
├─ ARCHITECTURE.md
├─ ADVANCED_GUIDE.md
├─ API_REFERENCE.md
├─ EXAMPLES.md
├─ INDEX.md
├─ PROJECT_SUMMARY.md
└─ .gitignore
```

---

## Documentation Map

| Need | File |
|------|------|
| Overview | README.md |
| Setup | SETUP_GUIDE.md |
| API Docs | API_REFERENCE.md |
| Architecture | ARCHITECTURE.md |
| Examples | EXAMPLES.md |
| Advanced | ADVANCED_GUIDE.md |
| Everything | INDEX.md |

---

## Example: Complete Workflow

```csharp
// 1. Create kernel
var kernel = KernelFactory.CreateKernelWithGroq();

// 2. Create orchestrator
var orchestrator = new ContentGenerationOrchestrator(kernel);

// 3. Execute workflow
var criteria = "Create announcement for new AI tool " +
               "targeting Fortune 500 companies";

await orchestrator.ExecuteWorkflowAsync(criteria);

// 4. System handles:
//    - WriterAgent generates draft
//    - CriticAgent reviews
//    - OptionalHumanAgent waits for feedback (10s timeout)
//    - WriterAgent adjusts if needed
//    - Loop max 3 times
//    - Output final announcement
```

---

## Key Features

✅ Multi-agent orchestration
✅ Non-blocking Human-in-Loop
✅ Groq API integration
✅ Custom routing strategies
✅ Async/await throughout
✅ Production-ready error handling
✅ Zero placeholders

---

## Resources

- **Semantic Kernel Docs**: https://learn.microsoft.com/semantic-kernel
- **Groq Console**: https://console.groq.com
- **GitHub Repo**: [Create your own]
- **Local Docs**: See INDEX.md

---

## Support

**Questions?**
→ Check INDEX.md for navigation
→ See EXAMPLES.md for code patterns
→ Review API_REFERENCE.md for methods
→ Check SETUP_GUIDE.md for troubleshooting

**Issues?**
→ See SETUP_GUIDE.md#Troubleshooting
→ Review EXAMPLES.md#Troubleshooting Examples
→ Check ARCHITECTURE.md for system design

---

**Print this card for quick reference!**

Last Updated: May 27, 2026
