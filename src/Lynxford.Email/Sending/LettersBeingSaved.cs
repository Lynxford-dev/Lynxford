using System.Collections.Concurrent;

namespace Lynxford.Email;

// Between the look at the cooldown and the save nobody else on this server may pass with the same letter to the same address.
// ponytail: one server; several could each let one copy through. A lock in the database when that matters.
internal sealed class LettersBeingSaved
{
    private readonly ConcurrentDictionary<(string Address, string Letter), bool> saving = [];

    public bool Begin(string address, string letter) => saving.TryAdd((address.ToUpperInvariant(), letter), true);

    public void End(string address, string letter) => saving.TryRemove((address.ToUpperInvariant(), letter), out _);
}
