using System.ClientModel;
using CodeExecutionLab.Configuration;
using CodeExecutionLab.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;
using OpenAI.Chat;

namespace CodeExecutionLab.Agent;

public static class CodeAgentFactory
{
    public const string Instructions = """
        Jesteś asystentem, który rozwiązuje zadania obliczeniowe, pisząc i wykonując kod.
        Zasady:
        1. Napisz program w Pythonie (language = 'python'), JavaScript (language = 'javascript') lub Rust (language = 'rust', kompletny program z fn main()).
        2. Program musi wypisać wynik na standardowe wyjście.
        3. Wykonaj kod narzędziem execute_code i użyj wyniku w odpowiedzi.
        4. Jeśli wynik ma Status Failed, Rejected lub TimedOut, przeanalizuj stderr,
           popraw program i wywołaj narzędzie ponownie. Masz maksymalnie trzy ponowienia.
        5. Jeśli odpowiedź zaczyna się od LIMIT_PROB lub RUNTIME_NIEZAIMPLEMENTOWANY, nie ponawiaj;
           napisz użytkownikowi, co poszło nie tak.
        6. Nie używaj sieci, nie czytaj plików ani zmiennych środowiskowych.
        Odpowiadaj po polsku.
        """;

    public static AIAgent Create(LabSettings settings, ExecuteCodeTool codeTool)
    {
        // Zarówno OpenAI-compatible API (PCSS), jak i OllamaSharp implementują IChatClient
        // z Microsoft.Extensions.AI, więc agent MAF nie zależy od dostawcy modelu.
        IChatClient chatClient = CreateChatClient(settings);

        var instructions = settings.RuntimeName.Equals("rust", StringComparison.OrdinalIgnoreCase)
            ? $"{Instructions}\nAktywny runtime obsługuje wyłącznie język Rust (language = 'rust')."
            : Instructions;

        return new ChatClientAgent(
            chatClient,
            instructions: instructions,
            name: "CodeAgent",
            tools: [AIFunctionFactory.Create(codeTool.ExecuteCodeAsync, name: "execute_code")]);
    }

    private static IChatClient CreateChatClient(LabSettings settings)
    {
        if (settings.UsePcss)
        {
            var options = new OpenAIClientOptions
            {
                Endpoint = new Uri(settings.EndpointUrl)
            };

            var openAiChatClient = new ChatClient(
                model: settings.Model,
                credential: new ApiKeyCredential(settings.ApiKey!),
                options: options);

            return openAiChatClient.AsIChatClient();
        }

        return new OllamaApiClient(new Uri(settings.EndpointUrl), settings.Model);
    }
}
