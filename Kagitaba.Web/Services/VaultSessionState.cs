using Kagitaba.Domain.Entities;

namespace Kagitaba.Web.Services;

// Hält den entschlüsselten Master-Key ausschließlich im RAM und sperrt nach Inaktivität automatisch
public class VaultSessionState : IDisposable
{
    private byte[]? _masterKey;
    private PeriodicTimer? _inactivityTimer;
    private CancellationTokenSource? _timerCts;
    private DateTime _lastActivityUtc;
    private readonly TimeSpan _timeout = TimeSpan.FromMinutes(5);

    public UserProfile? CurrentUser { get; private set; }
    public bool IsUnlocked => CurrentUser is not null && _masterKey is not null;

    public event Action? OnStateChanged;

    public byte[] GetMasterKeyOrThrow()
    {
        Touch();
        return _masterKey ?? throw new UnauthorizedAccessException("Der Tresor ist gesperrt.");
    }

    public void Unlock(UserProfile profile, byte[] masterKey)
    {
        CurrentUser = profile;
        _masterKey = masterKey;
        Touch();
        StartInactivityWatcher();
        OnStateChanged?.Invoke();
    }

    public void Touch() => _lastActivityUtc = DateTime.UtcNow;

    public void Lock()
    {
        StopInactivityWatcher();

        if (_masterKey is not null)
        {
            Array.Clear(_masterKey, 0, _masterKey.Length);
            _masterKey = null;
        }

        CurrentUser = null;
        OnStateChanged?.Invoke();
    }

    private void StartInactivityWatcher()
    {
        StopInactivityWatcher();
        _timerCts = new CancellationTokenSource();
        _inactivityTimer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        var ct = _timerCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                while (await _inactivityTimer.WaitForNextTickAsync(ct))
                {
                    if (IsUnlocked && DateTime.UtcNow - _lastActivityUtc >= _timeout)
                    {
                        Lock();
                        break;
                    }
                }
            }
            catch (OperationCanceledException) { }
        }, ct);
    }

    private void StopInactivityWatcher()
    {
        _timerCts?.Cancel();
        _timerCts?.Dispose();
        _timerCts = null;
        _inactivityTimer?.Dispose();
        _inactivityTimer = null;
    }

    public void Dispose() => Lock();
}