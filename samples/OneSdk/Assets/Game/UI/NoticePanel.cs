using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// The one notice modal, shared by everything that has to tell the player something and wait for a tap:
    /// a failed purchase, a sign-in needed, a purchase from last time being delivered - or ask a yes-or-no
    /// question, such as whether to use a character just subscribed to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Notices queue rather than replace each other, so two purchases restored at launch are announced one
    /// after the other and each one's follow-up (paying the coins) runs when its own OK is tapped. A button is
    /// the only way out - no X, no tap outside - so a notice that promises something is never half-dismissed.
    /// A question has two buttons in place of OK, and either one closes it.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class NoticePanel : MonoBehaviour
    {
        [SerializeField] TMP_Text messageText;
        [SerializeField] TMP_Text codeText;
        [SerializeField] Button okButton;

        // A question's two answers. Each button sits in a group with its shadow plate, so hiding the group
        // hides both.
        [SerializeField] GameObject okGroup;
        [SerializeField] GameObject answerGroup;
        [SerializeField] Button noButton;
        [SerializeField] TMP_Text noLabel;
        [SerializeField] Button yesButton;
        [SerializeField] TMP_Text yesLabel;

        struct Entry
        {
            public string Message;
            public string Code;
            public Action OnClosed;
            public bool IsQuestion;
            public string Yes;
            public string No;
            public Action OnYes;
        }

        readonly Queue<Entry> queue = new Queue<Entry>();
        Entry current;

        void Awake()
        {
            okButton.onClick.AddListener(() => Dismiss(false));
            noButton.onClick.AddListener(() => Dismiss(false));
            yesButton.onClick.AddListener(() => Dismiss(true));
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Shows the notice, or queues it behind the one already up.
        /// </summary>
        /// <param name="message">the line the player reads</param>
        /// <param name="code">small print under it, such as the store's error code; empty for none</param>
        /// <param name="onClosed">runs when the notice is dismissed, or <see langword="null"/></param>
        public void Show(string message, string code = "", Action onClosed = null)
        {
            Enqueue(new Entry { Message = message, Code = code ?? string.Empty, OnClosed = onClosed });
        }

        /// <summary>
        /// Asks a question with two answers, queued like any notice. <paramref name="onYes"/> runs only when
        /// <paramref name="yes"/> is tapped; the other answer just closes it.
        /// </summary>
        public void Ask(string message, string yes, string no, Action onYes)
        {
            Enqueue(new Entry { Message = message, Code = string.Empty, IsQuestion = true, Yes = yes, No = no, OnYes = onYes });
        }

        /// <summary>
        /// Whether a notice or question is on screen.
        /// </summary>
        public bool IsShowing => gameObject.activeSelf;

        void Enqueue(Entry entry)
        {
            queue.Enqueue(entry);
            if (!gameObject.activeSelf)
            {
                Next();
            }
        }

        void Dismiss(bool yes)
        {
            Entry done = current;
            current = default;
            if (yes)
            {
                done.OnYes?.Invoke();
            }

            done.OnClosed?.Invoke();
            Next();
        }

        void Next()
        {
            if (queue.Count == 0)
            {
                gameObject.SetActive(false);
                return;
            }

            current = queue.Dequeue();
            messageText.text = current.Message;
            codeText.text = current.Code;
            okGroup.SetActive(!current.IsQuestion);
            answerGroup.SetActive(current.IsQuestion);
            if (current.IsQuestion)
            {
                yesLabel.text = current.Yes;
                noLabel.text = current.No;
            }

            gameObject.SetActive(true);
        }
    }
}
