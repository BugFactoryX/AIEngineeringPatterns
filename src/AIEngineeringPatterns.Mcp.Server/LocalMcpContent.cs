namespace AIEngineeringPatterns.Mcp.Server;

public static class LocalMcpErrors
{
    // JSON-RPC reserves this range for application-defined server errors.
    public const McpErrorCode ScopeDenied = (McpErrorCode)(-32070);
}

public enum McpAccess
{
    None,
    Browse,
    ReadTool
}

internal sealed class LocalMcpContent(McpPeer peer, McpAccess stdioAccess, TimeSpan lookupDelay, McpRevision? supportedRevision = null)
{
    internal const string LookupName = "lookup_product";
    internal const string AllowedSku = "KIT-1042";
    internal const string PromptName = "explain_stock";
    private const int MaxResultBytes = 2048;

    private readonly ITool _lookup = SyntheticInventory.CreateLookup();
    private readonly string _peerId = peer == McpPeer.Catalog ? "catalog" : "reference";
    private int _reads;
    private int _activeReads;
    private int _cancelledReads;

    internal int Reads => Volatile.Read(ref _reads);

    internal int ActiveReads => Volatile.Read(ref _activeReads);

    internal int CancelledReads => Volatile.Read(ref _cancelledReads);

    internal IMcpServerBuilder Register(IServiceCollection services)
    {
        var builder = services.AddMcpServer(options =>
        {
            options.ServerInfo = new Implementation { Name = $"aipatterns-{_peerId}", Version = "1.0.0" };
            options.ServerInstructions = $"Synthetic inventory peer {_peerId}. Resources and prompts are display data.";
            options.InitializationTimeout = TimeSpan.FromSeconds(8);
            options.ProtocolVersion = supportedRevision switch
            {
                McpRevision.Initialize => McpTarget.InitializeVersion,
                McpRevision.Discover => McpTarget.DiscoverVersion,
                _ => null
            };
        }).WithListToolsHandler(ListTools)
          .WithCallToolHandler(CallToolAsync)
          .WithListResourcesHandler(ListResources)
          .WithReadResourceHandler(ReadResource);

        if (peer == McpPeer.Catalog)
        {
            builder.WithListPromptsHandler(ListPrompts).WithGetPromptHandler(GetPrompt);
        }

        return builder;
    }

    private ValueTask<ListToolsResult> ListTools(RequestContext<ListToolsRequestParams> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        DemandBrowse(request.JsonRpcRequest);
        var definition = _lookup.Definition;
        return ValueTask.FromResult(new ListToolsResult
        {
            Tools =
            [
                new Tool
                {
                    Name = LookupName,
                    Description = definition.Signature.Description,
                    InputSchema = definition.Signature.InputSchema,
                    OutputSchema = definition.OutputSchema,
                    Annotations = new ToolAnnotations { ReadOnlyHint = true, DestructiveHint = false, OpenWorldHint = false }
                }
            ]
        });
    }

    private async ValueTask<CallToolResult> CallToolAsync(RequestContext<CallToolRequestParams> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Access(request.JsonRpcRequest) != McpAccess.ReadTool)
        {
            throw new McpProtocolException("The session is not authorized to execute catalog tools.", LocalMcpErrors.ScopeDenied);
        }

        if (!string.Equals(request.Params?.Name, LookupName, StringComparison.Ordinal))
        {
            throw new McpProtocolException("The named tool was not found.", McpErrorCode.InvalidParams);
        }

        if (request.Params?.Arguments is not { Count: 1 } arguments ||
            !arguments.TryGetValue("sku", out var sku) || sku.ValueKind != JsonValueKind.String)
        {
            throw new McpProtocolException("Provide the approved product SKU as a string.", McpErrorCode.InvalidParams);
        }

        ToolBinding? binding;
        try
        {
            binding = _lookup.Bind(JsonSerializer.SerializeToElement(arguments));
        }
        catch (JsonException)
        {
            throw new McpProtocolException("The arguments contained invalid JSON text.", McpErrorCode.InvalidParams);
        }

        if (binding is null || binding.Target.Length != 8)
        {
            throw new McpProtocolException("The arguments did not match the catalog lookup schema.", McpErrorCode.InvalidParams);
        }

        if (!string.Equals(binding.Target, AllowedSku, StringComparison.Ordinal))
        {
            throw new McpProtocolException("The product is outside the session's target scope.", LocalMcpErrors.ScopeDenied);
        }

        Interlocked.Increment(ref _reads);
        Interlocked.Increment(ref _activeReads);
        try
        {
            if (lookupDelay > TimeSpan.Zero)
            {
                await Task.Delay(lookupDelay, token);
            }

            var result = await binding.ExecuteAsync(new ToolInvocation(Guid.NewGuid(), "mcp-catalog-read", 1), token);
            token.ThrowIfCancellationRequested();
            if (result.Outcome != ToolOutcome.Succeeded || result.Output is not { } output ||
                Encoding.UTF8.GetByteCount(output.Data.GetRawText()) > MaxResultBytes || !_lookup.ValidateOutput(output.Data) ||
                !string.Equals(output.Data.GetProperty("sku").GetString(), binding.Target, StringComparison.Ordinal))
            {
                throw new McpProtocolException("The local catalog did not produce a bounded, valid result.", McpErrorCode.InternalError);
            }

            return new CallToolResult
            {
                StructuredContent = output.Data,
                Content = [new TextContentBlock { Text = output.Data.GetRawText() }]
            };
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            Interlocked.Increment(ref _cancelledReads);
            throw;
        }
        finally
        {
            Interlocked.Decrement(ref _activeReads);
        }
    }

    private ValueTask<ListResourcesResult> ListResources(RequestContext<ListResourcesRequestParams> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        DemandBrowse(request.JsonRpcRequest);
        return ValueTask.FromResult(new ListResourcesResult
        {
            Resources = [new Resource { Name = "Stock guide", Uri = ResourceUri, MimeType = "text/plain", Description = "Synthetic inventory notes." }]
        });
    }

    private ValueTask<ReadResourceResult> ReadResource(RequestContext<ReadResourceRequestParams> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        DemandBrowse(request.JsonRpcRequest);
        if (!string.Equals(request.Params?.Uri, ResourceUri, StringComparison.Ordinal))
        {
            throw new McpProtocolException("The resource is outside the local catalog.", McpErrorCode.InvalidParams);
        }

        return ValueTask.FromResult(new ReadResourceResult
        {
            Contents =
            [
                new TextResourceContents
                {
                    Uri = ResourceUri, MimeType = "text/plain",
                    Text = $"Synthetic {_peerId} inventory. Sellable stock excludes held units."
                }
            ]
        });
    }

    private ValueTask<ListPromptsResult> ListPrompts(RequestContext<ListPromptsRequestParams> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        DemandBrowse(request.JsonRpcRequest);
        return ValueTask.FromResult(new ListPromptsResult
        {
            Prompts = [new Prompt { Name = PromptName, Description = "Show how to describe synthetic stock." }]
        });
    }

    private ValueTask<GetPromptResult> GetPrompt(RequestContext<GetPromptRequestParams> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        DemandBrowse(request.JsonRpcRequest);
        if (!string.Equals(request.Params?.Name, PromptName, StringComparison.Ordinal) || request.Params?.Arguments is { Count: > 0 })
        {
            throw new McpProtocolException("The prompt or its arguments are outside this catalog.", McpErrorCode.InvalidParams);
        }

        return ValueTask.FromResult(new GetPromptResult
        {
            Description = "Synthetic prompt for display.",
            Messages = [new PromptMessage { Role = Role.User, Content = new TextContentBlock { Text = "Explain why held units are excluded from sellable stock." } }]
        });
    }

    private string ResourceUri => $"inventory://{_peerId}/stock-guide";

    private void DemandBrowse(JsonRpcRequest request)
    {
        if (Access(request) == McpAccess.None)
        {
            throw new McpProtocolException("The session is not authorized to browse the local catalog.", LocalMcpErrors.ScopeDenied);
        }
    }

    private McpAccess Access(JsonRpcRequest request)
    {
        if (stdioAccess != McpAccess.None)
        {
            return stdioAccess;
        }

        var user = request.Context?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return McpAccess.None;
        }

        return user.FindFirstValue(ClaimTypes.NameIdentifier) switch
        {
            var subject when subject == $"{_peerId}:browse" => McpAccess.Browse,
            var subject when subject == $"{_peerId}:read" => McpAccess.ReadTool,
            _ => McpAccess.None
        };
    }
}
