using Domain.Entities;

namespace Application.Common;

/// <summary>
/// Limita o contexto sem depender de uma contagem de tokens específica do provider.
/// </summary>
public static class ConversationContextPolicy
{
    public const int MaxMessages = 40;
    public const int MaxCharacters = 100_000;

    /// <summary>
    /// Mantém as mensagens mais recentes sem separar pares além do limite disponível.
    /// </summary>
    /// <param name="messages">Histórico completo disponível para seleção.</param>
    /// <returns>Subconjunto cronológico que respeita os limites configurados.</returns>
    public static IReadOnlyList<Message> SelectRecent(
        IEnumerable<Message> messages
    )
    {
        var ordered = messages
            .OrderBy(messages => messages.CreatedAt)
            .ThenBy(messages => messages.Id)
            .ToList();

        var selected = new LinkedList<Message>();
        var characters = 0;

        for (var index = ordered.Count - 1; index >= 0; index--)
        {
            var group = new List<Message> { ordered[index] };

            // Uma resposta do assistente só entra acompanhada pelo prompt que a originou.
            if (ordered[index].Role == "assistant")
            {
                if (index == 0 || ordered[index - 1].Role != "user")
                    continue;

                group.Insert(0, ordered[index - 1]);
                index--;
            }

            var groupCharacters = group.Sum(message => message.Content.Length);
            if (selected.Count + group.Count > MaxMessages
                || characters + groupCharacters > MaxCharacters)
                break;

            for (var groupIndex = group.Count - 1; groupIndex >= 0; groupIndex--)
                selected.AddFirst(group[groupIndex]);

            characters += groupCharacters;
        }

        return selected.ToList();
    }
}
