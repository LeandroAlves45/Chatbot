using Application.Common;
using Domain.Entities;

namespace Tests.Unit.UseCases;

/// <summary>
/// Impede que o histórico enviado ao fornecedor cresça sem limite.
/// </summary>
public sealed class ConversationContextPolicyTests
{
    [Fact]
    public void SelectRecent_WithMoreThanFortyMessages_ReturnsLatestForty()
    {
        // Arrange
        var messages = Enumerable.Range(1, 45)
            .Select(CreateMessage)
            .ToList();

        // Act
        var result = ConversationContextPolicy.SelectRecent(messages);

        // Assert
        Assert.Equal(
            Enumerable.Range(6, 40).Select(index => $"message {index}"),
            result.Select(message => message.Content));
    }

    [Fact]
    public void SelectRecent_WhenCharacterBudgetIsExceeded_DropsOldestMessage()
    {
        // Arrange
        var messages = new[]
        {
            CreateMessage(1, new string('a', 60_000)), // 60,000 characters
            CreateMessage(2, new string('b', 60_000)) // 60,000 characters
        };

        // Act
        var result = ConversationContextPolicy.SelectRecent(messages);

        // Assert
        Assert.Equal(new string('b', 60_000), Assert.Single(result).Content);
    }

    private static Message CreateMessage(int index) =>
        CreateMessage(index, $"message {index}");

    private static Message CreateMessage(int index, string content) => new()
    {
        Id = Guid.Parse($"00000000-0000-0000-0000-{index:D12}"),
        ConversationId = Guid.NewGuid(),
        Role = "user",
        Content = content,
        CreatedAt = new DateTime(2026, 7, 21, 10, 0, 0, DateTimeKind.Utc).AddMinutes(index),
    };
}
