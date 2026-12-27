using System;
using UnityEngine;

namespace Naraya.Missions
{
    /// <summary>
    /// Simple event-driven dialogue controller connected to the mobile UI dialogue panel.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public string SpeakerName { get; private set; }
        public string SpeakerRole { get; private set; }
        public string CurrentLine { get; private set; }

        private string[] _lines;
        private int _index;
        private Action _onClosed;

        public event Action OnDialogueUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void ShowDialogue(string speaker, string role, string[] lines, Action onClosed = null)
        {
            if (lines == null || lines.Length == 0)
            {
                onClosed?.Invoke();
                return;
            }

            SpeakerName = speaker;
            SpeakerRole = role;
            _lines = lines;
            _index = 0;
            _onClosed = onClosed;
            CurrentLine = _lines[0];
            IsOpen = true;
            OnDialogueUpdated?.Invoke();
        }

        public void Advance()
        {
            if (!IsOpen) return;
            _index++;
            if (_lines == null || _index >= _lines.Length)
            {
                Close();
                return;
            }
            CurrentLine = _lines[_index];
            OnDialogueUpdated?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Action callback = _onClosed;
            _onClosed = null;
            OnDialogueUpdated?.Invoke();
            callback?.Invoke();
        }
    }
}
