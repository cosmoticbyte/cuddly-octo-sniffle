using System;
using System.Collections.Generic;

namespace SheruBhai.UI
{
    public sealed class DialogueSession
    {
        private readonly List<string> lines;
        private readonly Action actionCallback;
        private readonly Action secondaryActionCallback;
        private readonly Action onClosed;
        private bool closed;

        public string SpeakerName { get; }
        public string SpeakerRole { get; }
        public string ActionLabel { get; }
        public string SecondaryActionLabel { get; }
        public IReadOnlyList<string> Lines => lines;
        public int CurrentIndex { get; private set; }
        public bool IsClosed => closed;
        public bool HasAction => !string.IsNullOrEmpty(ActionLabel) && actionCallback != null;
        public bool HasSecondaryAction => !string.IsNullOrEmpty(SecondaryActionLabel) && secondaryActionCallback != null;
        public bool HasNext => !closed && CurrentIndex + 1 < lines.Count;
        public string CurrentLine => !closed && lines.Count > 0 ? lines[CurrentIndex] : "";

        public DialogueSession(
            string speakerName,
            string speakerRole,
            IReadOnlyList<string> dialogueLines,
            string actionLabel = null,
            Action onAction = null,
            Action onClose = null,
            string secondaryActionLabel = null,
            Action onSecondaryAction = null)
        {
            if (string.IsNullOrWhiteSpace(speakerName)) throw new ArgumentException("Speaker name is required.");
            SpeakerName = speakerName;
            SpeakerRole = speakerRole ?? "";
            lines = new List<string>();
            if (dialogueLines != null)
            {
                foreach (var line in dialogueLines)
                    if (!string.IsNullOrWhiteSpace(line)) lines.Add(line);
            }
            if (lines.Count == 0) lines.Add("Namaste.");
            ActionLabel = actionLabel;
            actionCallback = onAction;
            SecondaryActionLabel = secondaryActionLabel;
            secondaryActionCallback = onSecondaryAction;
            onClosed = onClose;
        }

        public bool Advance()
        {
            if (closed) return false;
            if (CurrentIndex + 1 < lines.Count)
            {
                CurrentIndex++;
                return true;
            }
            Close();
            return false;
        }

        public bool TriggerAction()
        {
            if (closed || !HasAction) return false;
            actionCallback.Invoke();
            return true;
        }

        public bool TriggerSecondaryAction()
        {
            if (closed || !HasSecondaryAction) return false;
            secondaryActionCallback.Invoke();
            return true;
        }

        public void Close()
        {
            if (closed) return;
            closed = true;
            onClosed?.Invoke();
        }
    }
}
