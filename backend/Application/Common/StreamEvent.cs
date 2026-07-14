namespace Application.Common;

/// <summary>
/// Representa um único acontecimento de uma operação em streaming.
/// Ao contrário de Result<T>, que representa um resultado atómico único,
/// StreamEvent representa um item de uma sequência que pode ter vários
/// "chunks" de sucesso antes de terminar (com sucesso ou com erro).
/// </summary>
public sealed class StreamEvent<TDone>
{
    /// <summary>O tipo deste evento: Chunk, Done ou Error.</summary>
    public StreamEventKind Kind { get; init; }

    /// <summary>Texto do chunk, preenchido só quando Kind é Chunk.</summary>
    public string? ChunkText { get; init; }

    /// <summary>Payload final, preenchido só quando Kind é Done.</summary>
    public TDone? DonePayload { get; init; }

    /// <summary>
    /// Mensagem de erro legível, preenchida só quando Kind é Error.
    /// Nunca deve conter detalhes internos do SDK/exceção original.
    /// </summary>
    public string? ErrorMessage { get; init; }

    // Construtor privado -> força o uso dos factory methods abaixo,
    // mesma razão que no Result<T>: nunca um estado inconsistente
    // (ex: Kind=Chunk mas DonePayload preenchido).
    private StreamEvent(StreamEventKind kind, string? chunkText, TDone? donePayload, string? errorMessage)
    {
        Kind = kind;
        ChunkText = chunkText;
        DonePayload = donePayload;
        ErrorMessage = errorMessage;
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
    public static StreamEvent<TDone> Error(string message) => new(
        StreamEventKind.Error,
        null,
        default,
        message
    );
}

/// <summary>Os três tipos possíveis de evento numa sequência de streaming.</summary>
public enum StreamEventKind
{
    /// <summary>Mais um pedaço de texto chegou.</summary>
    Chunk,
    /// <summary>O streaming terminou com sucesso, ver payload DonePayload.</summary>
    Done,
    /// <summary>O streaming falhou a meio, ver ErrorMessage.</summary>
    Error,
}