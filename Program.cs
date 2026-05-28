#pragma warning disable SKEXP0010
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ContentGenerationHITL
{
    /// <summary>
    /// Main entry point for the Automated Content Generation and Fact-Checking System
    /// with optional Human-in-the-Loop (HITL) pattern using Semantic Kernel.
    /// </summary>
    class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                Console.WriteLine("=== Automated Content Generation & Fact-Checking System (HITL) ===\n");

                // Initialize the Semantic Kernel with Groq API
                var kernel = KernelFactory.CreateKernelWithGroq();

                // Create the agent group orchestration
                var orchestrator = new ContentGenerationOrchestrator(kernel);

                // Define the marketing announcement criteria
                var criteria = "Generate a marketing announcement for a new AI-powered productivity tool. " +
                              "Highlight features: real-time collaboration, advanced analytics, and enterprise security. " +
                              "Target audience: Fortune 500 companies. Tone: professional, innovative.";

                Console.WriteLine($"Input Criteria:\n{criteria}\n");
                Console.WriteLine("Starting autonomous orchestration workflow...\n");
                Console.WriteLine(new string('=', 80));

                // Execute the workflow
                await orchestrator.ExecuteWorkflowAsync(criteria);

                Console.WriteLine(new string('=', 80));
                Console.WriteLine("\n✓ Workflow completed successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n✗ Error: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            }
        }
    }

    /// <summary>
    /// Factory class for Kernel initialization with Groq API configuration
    /// </summary>
    public static class KernelFactory
    {
        public static Kernel CreateKernelWithGroq()
        {
            const string endpoint = "https://api.groq.com/openai/v1";
            const string modelId = "llama-3.1-8b-instant";
            const string apiKey = "";

            var builder = Kernel.CreateBuilder();

            // Configure OpenAI-compatible chat completion service for Groq
            builder.AddOpenAIChatCompletion(
                modelId: modelId,
                apiKey: apiKey,
                endpoint: new Uri(endpoint)
            );

            return builder.Build();
        }
    }

    /// <summary>
    /// Orchestrator that manages the multi-agent workflow for content generation
    /// with optional human intervention capability
    /// </summary>
    public class ContentGenerationOrchestrator
    {
        private readonly Kernel _kernel;
        private readonly IChatCompletionService _chatService;

        public ContentGenerationOrchestrator(Kernel kernel)
        {
            _kernel = kernel;
            _chatService = _kernel.GetRequiredService<IChatCompletionService>();
        }

        public async Task ExecuteWorkflowAsync(string criteria)
        {
            // Create agents
            var writerAgent = new WriterAgent(_chatService, "WriterAgent");
            var criticAgent = new CriticAgent(_chatService, "CriticAgent");
            var humanAgent = new OptionalHumanAgent("HumanAgent");

            // Initialize chat history
            var chatHistory = new List<ChatMessageContent>();

            // Step 1: Writer generates initial draft
            Console.WriteLine("\n[PHASE 1] Writer Agent - Generating Draft...");
            var writerMessage = await writerAgent.GenerateDraftAsync(criteria);
            chatHistory.Add(writerMessage);
            Console.WriteLine($"\n{writerMessage.Content}");

            var iterationCount = 0;
            const int maxIterations = 3;

            while (iterationCount < maxIterations)
            {
                iterationCount++;
                Console.WriteLine($"\n[ITERATION {iterationCount}]");
                Console.WriteLine(new string('-', 80));

                // Step 2: Critic reviews the draft
                Console.WriteLine("\n[PHASE 2] Critic Agent - Reviewing Draft...");
                var criticMessage = await criticAgent.ReviewDraftAsync(writerMessage.Content);
                chatHistory.Add(criticMessage);
                Console.WriteLine($"\n{criticMessage.Content}");

                // Parse critic response
                var (decision, flagged) = ParseCriticResponse(criticMessage.Content);

                if (decision == CriticDecision.Approved)
                {
                    Console.WriteLine("\n✓ Draft APPROVED by Critic Agent. Workflow completed.");
                    break;
                }

                if (decision == CriticDecision.HumanInputRequested && flagged)
                {
                    // Step 3: Optional Human Intervention with Timeout
                    Console.WriteLine("\n[PHASE 3] Optional Human Agent - Awaiting Input (Non-blocking with Timeout)...");
                    var humanFeedback = await humanAgent.GetFeedbackWithTimeoutAsync(timeoutSeconds: 10);
                    chatHistory.Add(new ChatMessageContent(AuthorRole.User, humanFeedback));
                    Console.WriteLine($"\nHuman Feedback: {humanFeedback}");

                    // Check if opt-out occurred
                    if (humanFeedback.Contains("[OPT-OUT]"))
                    {
                        Console.WriteLine("→ Timeout triggered. System auto-resolved as [OPT-OUT]. Routing to Writer Agent...");
                    }
                }

                // Step 4: Writer adjusts based on feedback
                if (iterationCount < maxIterations)
                {
                    Console.WriteLine("\n[PHASE 4] Writer Agent - Adjusting Draft...");
                    var lastFeedback = chatHistory.LastOrDefault()?.Content ?? criticMessage.Content;
                    writerMessage = await writerAgent.AdjustDraftAsync(writerMessage.Content, lastFeedback);
                    chatHistory.Add(writerMessage);
                    Console.WriteLine($"\n{writerMessage.Content}");
                }
            }

            if (iterationCount >= maxIterations)
            {
                Console.WriteLine($"\n⚠ Maximum iterations ({maxIterations}) reached. Finalizing with current draft.");
            }

            Console.WriteLine("\n[WORKFLOW SUMMARY]");
            Console.WriteLine($"Total Iterations: {iterationCount}");
            Console.WriteLine($"Final Message: {(chatHistory.LastOrDefault()?.Content ?? "No content generated")}");
        }

        private (CriticDecision Decision, bool Flagged) ParseCriticResponse(string response)
        {
            var upperResponse = response.ToUpperInvariant();

            if (upperResponse.Contains("APPROVED"))
            {
                return (CriticDecision.Approved, false);
            }

            if (upperResponse.Contains("HUMAN_INPUT_REQUESTED") || upperResponse.Contains("FLAG"))
            {
                return (CriticDecision.HumanInputRequested, true);
            }

            return (CriticDecision.ReviewNeeded, false);
        }
    }

    /// <summary>
    /// Writer Agent: Generates and adjusts marketing content drafts
    /// </summary>
    public class WriterAgent
    {
        private readonly IChatCompletionService _chatService;
        private readonly string _agentName;

        public WriterAgent(IChatCompletionService chatService, string agentName)
        {
            _chatService = chatService;
            _agentName = agentName;
        }

        public async Task<ChatMessageContent> GenerateDraftAsync(string criteria)
        {
            var prompt = $@"You are a professional marketing copywriter for enterprise software.

Based on the following criteria, generate a compelling marketing announcement:
{criteria}

Create a draft announcement that is:
- Clear and professional in tone
- Between 150-250 words
- Highlights key differentiators
- Includes a call-to-action

Generate the announcement now:";

            var response = await _chatService.GetChatMessageContentAsync(prompt);
            return new ChatMessageContent(AuthorRole.Assistant, response?.Content ?? "No response generated");
        }

        public async Task<ChatMessageContent> AdjustDraftAsync(string currentDraft, string feedback)
        {
            var prompt = $@"You are a professional marketing copywriter for enterprise software.

Current draft:
{currentDraft}

Feedback/Review:
{feedback}

Based on the feedback provided, revise and improve the draft. Address all concerns while maintaining professionalism and brand alignment.

Provide the revised announcement:";

            var response = await _chatService.GetChatMessageContentAsync(prompt);
            return new ChatMessageContent(AuthorRole.Assistant, response?.Content ?? "No response generated");
        }
    }

    /// <summary>
    /// Critic Agent: Reviews drafts for brand risks, compliance issues, and quality
    /// </summary>
    public class CriticAgent
    {
        private readonly IChatCompletionService _chatService;
        private readonly string _agentName;

        public CriticAgent(IChatCompletionService chatService, string agentName)
        {
            _chatService = chatService;
            _agentName = agentName;
        }

        public async Task<ChatMessageContent> ReviewDraftAsync(string draft)
        {
            var prompt = $@"You are a compliance and brand risk reviewer for an enterprise software company.

Review the following marketing announcement draft:
{draft}

Evaluate for:
1. Brand alignment and tone
2. Compliance and legal concerns
3. Accuracy of claims
4. Professional quality
5. Audience appropriateness

Provide your verdict in one of these formats:
- If the draft is acceptable: respond with ""APPROVED - The announcement is ready to publish.""
- If there are concerns requiring human review: respond with ""HUMAN_INPUT_REQUESTED - [Specific concerns/issues]""
- If there are minor issues: respond with ""MINOR_ISSUES - [What needs fixing]""

Be concise and specific.";

            var response = await _chatService.GetChatMessageContentAsync(prompt);
            return new ChatMessageContent(AuthorRole.Assistant, response?.Content ?? "No response generated");
        }
    }

    /// <summary>
    /// Custom Optional Human Agent: Implements non-blocking async console input with timeout
    /// Uses Task.WhenAny to handle timeout gracefully without blocking the main workflow
    /// </summary>
    public class OptionalHumanAgent
    {
        private readonly string _agentName;

        public OptionalHumanAgent(string agentName)
        {
            _agentName = agentName;
        }

        public async Task<string> GetFeedbackWithTimeoutAsync(int timeoutSeconds)
        {
            Console.WriteLine($"\n→ Waiting for human input (timeout in {timeoutSeconds} seconds)...");
            Console.WriteLine("   Type your feedback or press ENTER to continue, or wait for auto-timeout:");
            Console.WriteLine();

            // Create a countdown display task
            var countdownTask = DisplayCountdownAsync(timeoutSeconds);

            // Create user input task
            var inputTask = GetUserInputAsync();

            // Wait for either user input or timeout
            var completedTask = await Task.WhenAny(inputTask, countdownTask);

            if (completedTask == countdownTask)
            {
                // Timeout occurred
                var optoutMessage = "[OPT-OUT] - Human intervention timeout. System auto-resolved and routing to Writer Agent for autonomous completion.";
                Console.WriteLine($"\n✓ {optoutMessage}");
                return optoutMessage;
            }
            else
            {
                // User provided input
                var userFeedback = await inputTask;
                return string.IsNullOrWhiteSpace(userFeedback)
                    ? "[OPT-OUT] - User skipped intervention. Routing to Writer Agent for autonomous completion."
                    : userFeedback;
            }
        }

        private async Task<string> GetUserInputAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    // Use a thread-safe approach to read input
                    var input = Console.ReadLine();
                    return input ?? string.Empty;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error reading input: {ex.Message}");
                    return string.Empty;
                }
            });
        }

        private async Task DisplayCountdownAsync(int totalSeconds)
        {
            var cts = new CancellationTokenSource();
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(totalSeconds), cts.Token);

            try
            {
                await timeoutTask;
            }
            catch (OperationCanceledException)
            {
                // Task was cancelled, input was provided in time
            }
        }
    }

    /// <summary>
    /// Enumeration for Critic Agent decisions
    /// </summary>
    public enum CriticDecision
    {
        Approved,
        HumanInputRequested,
        ReviewNeeded
    }

}
