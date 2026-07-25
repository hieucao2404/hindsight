using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using HindsightBalanceAgent.Agents;
using HindsightBalanceAgent.Configuration;
using HindsightBalanceAgent.Llm;
using HindsightBalanceAgent.Memory;

var configuration = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .Build();

var options = new AgentOptions
{
 HindsightBaseUrl = Required(configuration, "HINDSIGHT_BASE_URL"),
    HindsightBankId = Required(configuration, "HINDSIGHT_BANK_ID"),
    LlmBaseUrl = Required(configuration, "LLM_BASE_URL"),
    LlmApiKey = Required(configuration, "LLM_API_KEY"),
    LlmModel = Required(configuration, "LLM_MODEL"),
    ShowRecalledMemories = bool.TryParse(configuration["SHOW_RECALLED_MEMORIES"], out var show) ? show : true
};

var services = new ServiceCollection();

services.AddSingleton(options);
services.AddSingleton<BalanceAgent>();

services.AddHttpClient<IHindsightClient, HindsightClient>(client =>
{
    client.BaseAddress = new Uri(options.HindsightBaseUrl);
});

services.AddHttpClient<ILlmClient, OpenAiCompatibleLlmClient>(client =>
{
    client.BaseAddress = new Uri(options.LlmBaseUrl);
});

await using var provider = services.BuildServiceProvider();

var agent = provider.GetRequiredService<BalanceAgent>();
var hindsight = provider.GetRequiredService<IHindsightClient>();

while (true)
{
    Console.WriteLine();
    Console.WriteLine("Choose an action:");
    Console.WriteLine("1. Chat with agent");
    Console.WriteLine("2. Seed demo memories");
    Console.WriteLine("3. Run final memory scenario");
    Console.WriteLine("4. Clear console");
    Console.WriteLine("0. Exit");
    Console.Write("> ");

    var choice = Console.ReadLine();

    if (choice == "0")
    {
        return;
    }
    else if (choice == "1")
    {
        Console.Write("You: ");
        var message = Console.ReadLine();

        if (!string.IsNullOrWhiteSpace(message))
        {
            await RunAndDisplayAsync(agent, message, options.ShowRecalledMemories);
        }
    }
    else if (choice == "2")
    {
        await SeedDemoMemoriesAsync(hindsight, options.HindsightBankId);
        Console.WriteLine("Seeded demo memories.");
    }
    else if (choice == "3")
    {
        const string scenario = "I finished the required part of my report, but I still want to keep polishing it. I have not exercised today. What should I do?";
        await RunAndDisplayAsync(agent, scenario, options.ShowRecalledMemories);
    }
    else if (choice == "4")
    {
        Console.Clear();
    }
}

static async Task RunAndDisplayAsync(
    BalanceAgent agent,
    string message,
    bool showMemories
){
    Console.WriteLine();
    Console.WriteLine("=== CURRENT MESSAGE ===");
    Console.WriteLine(message);

    var result = await agent.RunTurnAsync(message);

    if(showMemories)
    {
        Console.WriteLine();
        Console.WriteLine("=== RECALLED MEMORIES ===");

        if(result.Memories.Count == 0)
        {
            Console.WriteLine("No relevant memories recalled");
        }
        else
        {
            for (var i = 0; i < result.Memories.Count; i++){
                 Console.WriteLine($"{i + 1}. {result.Memories[i].Text}");
            }
        }
    }

       Console.WriteLine();
    Console.WriteLine("=== AGENT RESPONSE ===");
    Console.WriteLine(result.Answer);

    Console.WriteLine();
    Console.WriteLine("=== RETAINED CONTENT ===");
    Console.WriteLine(result.RetainedContent);
}

static async Task SeedDemoMemoriesAsync(IHindsightClient hindsight, string bankId)
{
    var experiences = new[]
    {
        """
        Experience 1
        Date: 2026-07-18
        Situation: The user completed the required university work but continued polishing because it felt imperfect.
        Action: Continued for 70 additional minutes.
        Outcome: Only minor formatting changed, the workout was skipped, and the user later felt the extra work was not valuable.
        """,
        """
        Experience 2
        Date: 2026-07-19
        Situation: The user felt anxious about stopping after completing the required work.
        Action: Wrote down the exact first action for the next day, closed the laptop, and completed a 20-minute workout.
        Outcome: The user felt calmer and resumed the task successfully the following day.
        """,
        """
        Experience 3
        Date: 2026-07-20
        Situation: A required Verilog test was still failing before a deadline.
        Action: Continued with one narrowly defined debugging session.
        Outcome: Continuing was worthwhile because a required result was still missing.
        """
    };

    foreach (var experience in experiences)
    {
        await hindsight.RetainAsync(bankId, experience);
    }
}

static string Required(IConfiguration configuration, string key)
{
    var value = configuration[key];

    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Missing required environment variable: {key}");
    }

    return value;
}