using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Abstractions;

public sealed class SystemSettingVersionConflictException(SettingKey key, int expectedVersion, int currentVersion)
    : Exception($"Setting '{key}' has version {currentVersion}; expected {expectedVersion}.")
{
    public SettingKey Key { get; } = key;

    public int ExpectedVersion { get; } = expectedVersion;

    public int CurrentVersion { get; } = currentVersion;
}
