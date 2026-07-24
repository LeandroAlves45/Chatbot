namespace Application.Common;

/// <summary>
/// Item válido de uma sequência SSE da Application.
/// </summary>
public sealed class StreamEvent<TDone>
{
    /// <summary>O tipo deste evento: Chunk, Done ou Error.</summary>
    public StreamEventKind Kind { get; }

    /// <summary>Texto do chunk, preenchido só quando Kind é Chunk.</summary>
    public string? ChunkText { get; }

    /// <summary>Payload final, preenchido só quando Kind é Done.</summary>
    public TDone? DonePayload { get; }

    /// <summary>
    /// Mensagem de erro legível, preenchida só quando Kind é Error.
    /// Nunca deve conter detalhes internos do SDK/exceção original.
    /// </summary>
    public Error? Error { get; }

    // Construtor privado -> força o uso dos factory methods abaixo,
    // mesma razão que no Result<T>: nunca um estado inconsistente
    // (ex: Kind=Chunk mas DonePayload preenchido).
    private StreamEvent(StreamEventKind kind, string? chunkText, TDone? donePayload, Error? error)
    {
        Kind = kind;
        ChunkText = chunkText;
        DonePayload = donePayload;
        Error = error;
    }

    /// <summary>Cria um evento de chunk de texto recebido pelo Claude.</summary>
    public static StreamEvent<TDone> Chunk(string text) => new(
        StreamEventKind.Chunk,
        text,
        default,
        null
    );

    /// <summary>Cria um evento final, emitido quando o streaming termina com sucesso.</summary>
    public static StreamEvent<TDone> Done(TDone payload) => new(
        StreamEventKind.Done,
        null,
        payload,
        null
    );

    /// <summary>Cria um evento de erro, emitido quando o streaming falha a meio.</summary>
    public static StreamEvent<TDone> Failure(Error error) => new(
        StreamEventKind.Error,
        null,
        default,
        error
    );
}

/// <summary>Os três tipos possíveis de evento numa sequência de streaming.</summary>
public enum StreamEventKind
{
    /// <summary>Mais um pedaço de texto chegou.</summary>
    Chunk,
    /// <summary>O streaming terminou com sucesso, ver payload DonePayload.</summary>
    Done,
    /// <summary>O streaming falhou a meio, ver Error.</summary>
    Error,
}