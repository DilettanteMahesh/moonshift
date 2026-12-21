using System;
using System.Collections;
using Dialogue = MoonDirector.Dialogue;

// Providers propose turns. They never receive the match or the role deck.
public interface IDialogueProvider
{
    IEnumerator Converse(string view, Action<Dialogue> receive);
}

public sealed class RulesProvider : IDialogueProvider
{
    public IEnumerator Converse(string view, Action<Dialogue> receive)
    {
        // This internal marker instructs the referee to run its seeded NPC policy.
        receive(new Dialogue { scripted = true });
        yield break;
    }
}

public sealed class DialogueRouter
{
    readonly IDialogueProvider model;
    readonly IDialogueProvider rules = new RulesProvider();

    public DialogueRouter(IDialogueProvider modelProvider) => model = modelProvider;

    public enum Outcome { Generated, Scripted, Unavailable, Stale }

    public IEnumerator Respond(MoonMatch match, int seat, string message, bool whisper,
        bool useModel, Func<bool> current, Action<Outcome> finish)
    {
        bool Fresh() => current() && match.Stage == MoonMatch.Phase.Day && match.Living(seat) && seat > 0;
        if (!Fresh()) { finish(Outcome.Stale); yield break; }

        // Rules mode has no private dialogue. A missing model must not turn a
        // direct question into an unrelated public action.
        bool canScript = !whisper && (!useModel || string.IsNullOrEmpty(message));
        IDialogueProvider selected = useModel && model != null ? model : rules;
        while (selected != null && (selected != rules || canScript))
        {
            string view = selected == rules ? string.Empty :
                whisper ? match.WhisperView(seat, message) : match.DialogueView(seat, message);
            Dialogue reply = null;
            yield return selected.Converse(view, value => reply = value);
            if (!Fresh()) { finish(Outcome.Stale); yield break; }
            if (reply != null && reply.scripted)
            {
                if (!canScript) break;
                match.Script(seat);
                finish(Outcome.Scripted);
                yield break;
            }
            if (reply != null && (whisper
                ? match.ApplyWhisper(seat, reply.move, reply.line, reply.basis)
                : match.ApplySpoken(seat, reply.move, reply.line, reply.basis)))
            {
                finish(Outcome.Generated);
                yield break;
            }
            selected = selected == rules ? null : rules;
        }
        finish(Outcome.Unavailable);
    }
}
