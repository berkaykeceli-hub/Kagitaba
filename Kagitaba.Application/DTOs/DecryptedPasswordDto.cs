namespace Kagitaba.Application.DTOs;

// Entschlüsselte Ansicht eines Tresor-Eintrags für die UI (existiert nur im Arbeitsspeicher)
public record DecryptedPasswordDto(
    Guid Id,
    string Title,
    string UsernameOrEmail,
    string? Category,
    string PlainPassword,
    string? PlainNotes,
    int RotationIntervalDays,
    DateTime CreatedAtUtc,
    DateTime LastChangedUtc,
    int DaysSinceLastChange,
    bool IsOverdue,
    int OverdueByDays,
    List<DecryptedHistoryDto> History);

public record DecryptedHistoryDto(
    Guid Id,
    string PlainPassword,
    DateTime ReplacedAtUtc);