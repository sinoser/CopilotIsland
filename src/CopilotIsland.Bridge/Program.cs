using System.IO.Pipes;
using CopilotIsland.Core;

if (args is ["sample", ..])
{
    await SendEventAsync(CreateSampleEvent());
    return 0;
}

if (args is ["approval-sample", ..])
{
    var response = await SendRequestAsync(
        new ApprovalRequestBridgeMessage(CreateSampleApprovalRequest()));
    if (response is ApprovalBridgeResponse approval)
    {
        Console.WriteLine(approval.Approval.ProviderResponseJson);
        return 0;
    }

    Console.Error.WriteLine(DescribeUnexpectedResponse(response));
    return 1;
}

if (args is ["question-sample", ..])
{
    var response = await SendRequestAsync(
        new QuestionRequestBridgeMessage(CreateSampleQuestionRequest()));
    if (response is QuestionBridgeResponse question)
    {
        Console.WriteLine(question.Question.ProviderResponseJson);
        return 0;
    }

    Console.Error.WriteLine(DescribeUnexpectedResponse(response));
    return 1;
}

if (args is ["respond-approval", var approvalSessionId, var decisionName, ..])
{
    var decision = Enum.TryParse<ApprovalDecision>(decisionName, ignoreCase: true, out var parsed)
        ? parsed
        : ApprovalDecision.Allow;
    var response = await SendRequestAsync(new ApprovalResponseBridgeMessage(approvalSessionId, decision));
    return response is AcknowledgedBridgeResponse ? 0 : WriteResponseError(response);
}

if (args is ["respond-question", var questionSessionId, ..])
{
    var selectedOptions = ParseSelectedOptions(args);
    var freeText = ParseNamedArgument(args, "--text");
    var skipped = args.Any(arg => string.Equals(arg, "--skip", StringComparison.OrdinalIgnoreCase));
    var response = await SendRequestAsync(new QuestionResponseBridgeMessage(
        questionSessionId,
        selectedOptions,
        FreeText: freeText,
        Skipped: skipped));
    return response is AcknowledgedBridgeResponse ? 0 : WriteResponseError(response);
}

if (Console.IsInputRedirected)
{
    var count = 0;
    while (await Console.In.ReadLineAsync() is { } line)
    {
        line = line.TrimStart('\uFEFF');
        if (string.IsNullOrWhiteSpace(line))
        {
            continue;
        }

        if (!await HandleInputLineAsync(line, args))
        {
            Console.Error.WriteLine("Skipped unrecognized hook payload.");
            continue;
        }

        count++;
    }

    Console.Error.WriteLine($"Sent {count} island event(s).");
    return 0;
}

Console.Error.WriteLine("Usage:");
Console.Error.WriteLine("  CopilotIsland.Bridge sample");
Console.Error.WriteLine("  CopilotIsland.Bridge approval-sample");
Console.Error.WriteLine("  CopilotIsland.Bridge question-sample");
Console.Error.WriteLine("  CopilotIsland.Bridge respond-approval <sessionId> <allow|alwaysAllow|deny>");
Console.Error.WriteLine("  CopilotIsland.Bridge respond-question <sessionId> [--select option] [--text text] [--skip]");
Console.Error.WriteLine("  type events.jsonl | CopilotIsland.Bridge [--source source] [--event eventName] [--session sessionId]");
return 2;

static async Task<bool> HandleInputLineAsync(string line, string[] arguments)
{
    IslandEvent? serializedEvent = null;
    try
    {
        serializedEvent = IslandEventSerializer.Deserialize(line);
    }
    catch
    {
    }

    if (serializedEvent is not null)
    {
        await SendLineAsync(line, waitForResponse: false);
        return true;
    }

    var context = new HookPayloadParseContext(
        ParseNamedArgument(arguments, "--source") ?? "custom",
        EventName: ParseNamedArgument(arguments, "--event"),
        Cwd: Environment.CurrentDirectory,
        SessionId: ParseNamedArgument(arguments, "--session"));
    var islandEvent = HookPayloadParser.Parse(line, context);
    if (islandEvent is null)
    {
        return false;
    }

    switch (islandEvent)
    {
        case ApprovalRequestedEvent approval:
        {
            var response = await SendRequestAsync(new ApprovalRequestBridgeMessage(approval));
            if (response is ApprovalBridgeResponse approvalResponse)
            {
                Console.WriteLine(approvalResponse.Approval.ProviderResponseJson);
                return true;
            }

            return false;
        }
        case QuestionRequestedEvent question:
        {
            var response = await SendRequestAsync(new QuestionRequestBridgeMessage(question));
            if (response is QuestionBridgeResponse questionResponse)
            {
                Console.WriteLine(questionResponse.Question.ProviderResponseJson);
                return true;
            }

            return false;
        }
        default:
            await SendEventAsync(islandEvent);
            return true;
    }
}

static async Task SendEventAsync(IslandEvent islandEvent)
{
    await SendLineAsync(IslandEventSerializer.Serialize(islandEvent), waitForResponse: false);
}

static async Task<BridgeResponse?> SendRequestAsync(BridgeMessage message)
{
    var responseLine = await SendLineAsync(
        BridgeMessageSerializer.SerializeMessage(message),
        waitForResponse: true);
    return responseLine is null
        ? null
        : BridgeMessageSerializer.DeserializeResponse(responseLine);
}

static async Task<string?> SendLineAsync(string line, bool waitForResponse)
{
    await using var pipe = new NamedPipeClientStream(
        ".",
        IslandBridgeDefaults.PipeName,
        PipeDirection.InOut,
        PipeOptions.Asynchronous);
    await pipe.ConnectAsync(5000);

    await using var writer = new StreamWriter(pipe, leaveOpen: true)
    {
        AutoFlush = true,
    };
    await writer.WriteLineAsync(line);

    if (!waitForResponse)
    {
        return null;
    }

    using var reader = new StreamReader(pipe, leaveOpen: true);
    return await reader.ReadLineAsync();
}

static IslandEvent CreateSampleEvent()
{
    return new SessionUpdatedEvent(
        "bridge-sample",
        new SessionSnapshot
        {
            Source = "codex",
            Status = AgentStatus.Running,
            CurrentTool = "Bridge",
            ToolDescription = "Named Pipe event",
            Cwd = Environment.CurrentDirectory,
            Model = "gpt-5",
            ProviderSessionId = "bridge-sample",
            LastUserPrompt = "Bridge sample event",
            LastAssistantMessage = "Streaming from CopilotIsland.Bridge.",
            RecentMessages =
            [
                new ChatMessage(true, "Bridge sample event"),
                new ChatMessage(false, "Streaming from CopilotIsland.Bridge."),
            ],
        });
}

static ApprovalRequestedEvent CreateSampleApprovalRequest()
{
    return new ApprovalRequestedEvent(
        new ApprovalRequestSnapshot(
            "bridge-approval",
            "Bash",
            "dotnet test",
            "dotnet test CopilotIsland.slnx",
            ["Allow", "Always", "Deny"],
            QueuePosition: 1,
            QueueTotal: 1));
}

static QuestionRequestedEvent CreateSampleQuestionRequest()
{
    return new QuestionRequestedEvent(
        new QuestionRequestSnapshot(
            "bridge-question",
            "Which bridge response path should be verified?",
            [
                new QuestionOptionSnapshot("Blocking pipe", "Wait for WPF command resolution."),
                new QuestionOptionSnapshot("Fire and forget", "Only apply state and exit."),
            ],
            AllowsMultiple: false,
            AllowsFreeText: true,
            QueuePosition: 1,
            QueueTotal: 1));
}

static string DescribeUnexpectedResponse(BridgeResponse? response)
{
    return response switch
    {
        ErrorBridgeResponse error => error.Message,
        null => "Bridge returned no response.",
        _ => $"Unexpected bridge response: {response.GetType().Name}",
    };
}

static int WriteResponseError(BridgeResponse? response)
{
    Console.Error.WriteLine(DescribeUnexpectedResponse(response));
    return 1;
}

static IReadOnlyList<string> ParseSelectedOptions(string[] arguments)
{
    var values = new List<string>();
    for (var index = 0; index < arguments.Length; index++)
    {
        if (string.Equals(arguments[index], "--select", StringComparison.OrdinalIgnoreCase)
            && index + 1 < arguments.Length)
        {
            values.Add(arguments[index + 1]);
            index++;
        }
    }

    return values.Count == 0 ? ["Blocking pipe"] : values;
}

static string? ParseNamedArgument(string[] arguments, string name)
{
    for (var index = 0; index < arguments.Length; index++)
    {
        if (string.Equals(arguments[index], name, StringComparison.OrdinalIgnoreCase)
            && index + 1 < arguments.Length)
        {
            return arguments[index + 1];
        }
    }

    return null;
}
