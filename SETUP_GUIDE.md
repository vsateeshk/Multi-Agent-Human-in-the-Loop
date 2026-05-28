# Setup & Configuration Guide

## Project Setup Instructions

### Step 1: Prerequisites

Ensure you have the following installed:

- **Operating System**: Windows 10+, macOS 10.15+, or Linux (Ubuntu 20.04+)
- **.NET SDK**: Version 9.0 or later
  - Download from: https://dotnet.microsoft.com/download
  - Verify installation: `dotnet --version`
- **Git**: For version control (optional)
- **IDE/Editor**: Visual Studio Code, Visual Studio 2022, or JetBrains Rider

### Step 2: Groq API Setup

1. **Create Groq Account**:
   - Visit: https://console.groq.com
   - Sign up for a free account
   - Verify email address

2. **Generate API Key**:
   - Navigate to API Keys section
   - Create new API key
   - Copy the key (format: `gsk_*`)

3. **Add to Project** (Current Configuration):
   - The API key is currently stored in `KernelFactory.CreateKernelWithGroq()`
   - For production, use environment variables:

   ```csharp
   const string apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY") 
       ?? "";
   ```

### Step 3: Project Initialization

```bash
# Navigate to project directory
cd C:\sateesh\AI_Human_In_The_Loop1

# Restore NuGet packages
dotnet restore

# Build the project
dotnet build --configuration Release

# Verify successful build
echo "Build successful" || echo "Build failed"
```

### Step 4: Running the Application

**Development Mode**:
```bash
dotnet run
```

**Production Build**:
```bash
dotnet publish -c Release -o ./publish
./publish/ContentGenerationHITL.exe
```

### Step 5: Testing the HITL Feature

When you run the application:

1. **Scenario A - Provide User Feedback**:
   - Wait for "Type your feedback..." prompt
   - Type: "Please add a section on pricing and ROI"
   - Press Enter
   - System processes your feedback

2. **Scenario B - Allow Timeout**:
   - Wait for "Type your feedback..." prompt
   - Don't type anything
   - Wait 10 seconds
   - System auto-resolves with "[OPT-OUT]" status

## Configuration Details

### Semantic Kernel Configuration

**File**: `Program.cs` → `KernelFactory.CreateKernelWithGroq()`

```csharp
public static Kernel CreateKernelWithGroq()
{
    const string endpoint = "https://api.groq.com/openai/v1";
    const string modelId = "llama-3.1-8b-instant";
    const string apiKey = "";

    var builder = Kernel.CreateBuilder();
    builder.AddOpenAIChatCompletion(
        modelId: modelId,
        apiKey: apiKey,
        organizationId: null,
        endpoint: new Uri(endpoint)
    );
    return builder.Build();
}
```

### Available Groq Models

- `llama-3.1-8b-instant` - Fast, cost-effective (current)
- `llama-3.1-70b-versatile` - More capable, slightly slower
- `mixtral-8x7b-32768` - High-performance alternative
- `gemma-7b-it` - Lightweight option

### Timeout Configuration

**File**: `Program.cs` → `ContentGenerationOrchestrator.ExecuteWorkflowAsync()`

```csharp
// Current: 10 seconds
var humanFeedback = await humanAgent.GetFeedbackWithTimeoutAsync(timeoutSeconds: 10);

// Modify for different timeout:
var humanFeedback = await humanAgent.GetFeedbackWithTimeoutAsync(timeoutSeconds: 30);
```

### Iteration Configuration

**File**: `Program.cs` → `ContentGenerationOrchestrator.ExecuteWorkflowAsync()`

```csharp
// Current: 3 maximum iterations
const int maxIterations = 3;

// Modify for different limit:
const int maxIterations = 5;
```

## NuGet Package Dependencies

The project uses the following NuGet packages (defined in `.csproj`):

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.SemanticKernel | 1.32.0 | Core Semantic Kernel framework |
| Microsoft.SemanticKernel.Agents.Core | 1.32.0 | Agent orchestration & group chat |
| Microsoft.SemanticKernel.Connectors.OpenAI | 1.32.0 | OpenAI/Groq compatibility |
| Microsoft.Extensions.Logging.Console | 9.0.0 | Console logging |
| Microsoft.Extensions.DependencyInjection | 9.0.0 | Dependency injection |

## Environment Variables (Optional)

For production deployment, set these environment variables instead of hardcoding secrets:

```bash
# Windows PowerShell
$env:GROQ_API_KEY="gsk_your_api_key_here"
$env:GROQ_ENDPOINT="https://api.groq.com/openai/v1"
$env:GROQ_MODEL="llama-3.1-8b-instant"

# Linux/macOS
export GROQ_API_KEY="gsk_your_api_key_here"
export GROQ_ENDPOINT="https://api.groq.com/openai/v1"
export GROQ_MODEL="llama-3.1-8b-instant"
```

Then modify `KernelFactory.CreateKernelWithGroq()`:

```csharp
public static Kernel CreateKernelWithGroq()
{
    var endpoint = Environment.GetEnvironmentVariable("GROQ_ENDPOINT") 
        ?? "https://api.groq.com/openai/v1";
    var modelId = Environment.GetEnvironmentVariable("GROQ_MODEL") 
        ?? "llama-3.1-8b-instant";
    var apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY") 
        ?? throw new InvalidOperationException("GROQ_API_KEY not configured");

    var builder = Kernel.CreateBuilder();
    builder.AddOpenAIChatCompletion(modelId, apiKey, null, new Uri(endpoint));
    return builder.Build();
}
```

## Troubleshooting Setup

### Issue: "dotnet: command not found"

**Solution**: Install .NET SDK from https://dotnet.microsoft.com/download

### Issue: "No packages available to download"

**Solution**: Check internet connection and NuGet package sources

```bash
# Clear NuGet cache
dotnet nuget locals all --clear

# Restore again
dotnet restore
```

### Issue: "API Key Invalid" or "401 Unauthorized"

**Solution**:
1. Verify API key in https://console.groq.com
2. Ensure key hasn't been regenerated/revoked
3. Copy the full key (including `gsk_` prefix)
4. Check endpoint URL: `https://api.groq.com/openai/v1`

### Issue: "Timeout connecting to API"

**Solution**:
1. Verify internet connection
2. Check if Groq API is operational: https://status.groq.com
3. Verify firewall/proxy settings
4. Increase timeout if needed in `Task.Delay()` calls

### Issue: "Build fails with compilation errors"

**Solution**: Ensure .NET 9.0 SDK is installed

```bash
dotnet --version
# Should show: 9.0.x

# If not, upgrade:
# Download from https://dotnet.microsoft.com/download
```

## Running Tests (Conceptual)

While no unit tests are included by default, here's how to add a test project:

```bash
# Create test project
dotnet new xunit -n ContentGenerationHITL.Tests

# Add reference to main project
dotnet add ContentGenerationHITL.Tests reference ContentGenerationHITL.csproj

# Run tests
dotnet test
```

## Performance Metrics

Typical execution time breakdown:

| Phase | Duration | Notes |
|-------|----------|-------|
| Kernel Initialization | ~500ms | One-time |
| WriterAgent Draft | 2-5s | LLM API call |
| CriticAgent Review | 2-5s | LLM API call |
| Human Timeout | 10s | Configurable |
| Iteration Complete | 5-15s | Total loop |

**Total Workflow Time**: ~15-45 seconds depending on:
- LLM response times
- Number of iterations
- Whether human input is provided
- Network latency

## Production Deployment

### Windows Server / Azure

```powershell
# Publish as self-contained executable
dotnet publish -c Release -r win-x64 --self-contained

# Create Windows Service (optional)
sc create ContentGenService binPath= "C:\path\to\publish\ContentGenerationHITL.exe"
```

### Docker Deployment

Create `Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/runtime:9.0
WORKDIR /app
COPY ./publish .
ENV GROQ_API_KEY="your_key_here"
ENTRYPOINT ["./ContentGenerationHITL"]
```

Build and run:

```bash
docker build -t contentgen:latest .
docker run -e GROQ_API_KEY="gsk_..." contentgen:latest
```

### Linux/macOS Deployment

```bash
# Publish for Linux
dotnet publish -c Release -r linux-x64

# Make executable
chmod +x ./publish/ContentGenerationHITL

# Run
./publish/ContentGenerationHITL
```

## Logging & Monitoring

Console output automatically captures:
- Workflow phases and iterations
- Agent decisions and reasoning
- Human intervention events
- Timeout events
- Final workflow summary

For persistent logging, modify Program.cs to write to file:

```csharp
using System.IO;

// Add at start of Main()
var logFile = $"workflow_{DateTime.Now:yyyyMMdd_HHmmss}.log";
var logWriter = new StreamWriter(logFile, true);
logWriter.AutoFlush = true;

// Redirect console output
var originalOut = Console.Out;
Console.SetOut(new MultiWriter(originalOut, logWriter));
```

## Support & Resources

- **Semantic Kernel Documentation**: https://learn.microsoft.com/en-us/semantic-kernel/
- **Groq Console**: https://console.groq.com
- **Groq Docs**: https://console.groq.com/docs
- **GitHub Repository**: Create one for version control
- **Issue Tracking**: Use GitHub Issues for bug reports

---

**Last Updated**: May 2026
