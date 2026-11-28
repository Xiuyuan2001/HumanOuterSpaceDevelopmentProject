using System;
using System.Collections.Generic;

internal sealed class AlchemyKnowledge
{
    private readonly Dictionary<string, string> guesses = new(StringComparer.Ordinal);
    private readonly HashSet<string> identifiedSpells = new(StringComparer.Ordinal);

    public event Action Changed;
    public bool DeveloperMode { get; private set; }

    public string GetGuess(string fieldId) => guesses.GetValueOrDefault(fieldId, string.Empty);

    public void SaveGuess(string fieldId, string text)
    {
        var guess = text.Trim();
        if (GetGuess(fieldId) == guess)
            return;

        if (guess.Length == 0)
            guesses.Remove(fieldId);
        else
            guesses[fieldId] = guess;

        Changed?.Invoke();
    }

    public bool IsIdentified(string spellId) => identifiedSpells.Contains(spellId);

    public void IdentifySpell(string spellId)
    {
        if (identifiedSpells.Add(spellId))
            Changed?.Invoke();
    }

    public void ToggleDeveloperMode()
    {
        DeveloperMode = !DeveloperMode;
        Changed?.Invoke();
    }
}
