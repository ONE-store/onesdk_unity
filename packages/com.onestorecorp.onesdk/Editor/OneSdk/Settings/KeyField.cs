using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// A store key on a settings page: the key field, a status line and the button that writes it as an obfuscated
    /// Tangle class, like Unity IAP's Receipt Obfuscator.
    /// </summary>
    /// <remarks>
    /// The key is never kept in the settings asset; it is written as the generated class (<see cref="TangleGenerator"/>)
    /// and read back from the compiled class. Not thread-safe; UI Toolkit runs only on the main thread.
    /// </remarks>
    sealed class KeyField : VisualElement
    {
        readonly string _className;
        readonly string _buttonText;
        readonly Func<string> _compiledKey;
        readonly Action<string> _generate;
        readonly Func<(OneSdkUI.State state, string text)> _missing;
        readonly TextField _field;
        readonly OneSdkUI.StateLine _state;
        readonly Button _button;
        string _generatedKey;

        /// <param name="label">setting label, e.g. License Key</param>
        /// <param name="className">the generated class, e.g. OneStoreTangle</param>
        /// <param name="describe">description under the field: where the key comes from and what uses it</param>
        /// <param name="hint">dim text in the empty field, e.g. Paste the license key from ONE Console</param>
        /// <param name="buttonText">text of the button that writes the class</param>
        /// <param name="compiledKey">reads the key of the compiled class, or null when there is none</param>
        /// <param name="generate">writes the class for a key</param>
        /// <param name="missing">the status line while there is no key yet; its state depends on what needs the key</param>
        internal KeyField(string label, string className, string describe, string hint, string buttonText,
            Func<string> compiledKey, Action<string> generate, Func<(OneSdkUI.State, string)> missing)
        {
            AddToClassList("os-key");
            _className = className;
            _buttonText = buttonText;
            _compiledKey = compiledKey;
            _generate = generate;
            _missing = missing;

            _field = new TextField { value = compiledKey() ?? string.Empty };
            _field.RegisterValueChangedCallback(_ => Refresh());
            OneSdkUI.AddPlaceholder(_field, hint);
            Add(OneSdkUI.CreateSetting(label, _field, () => describe));
            _state = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Checking...");
            Add(_state);
            _button = new Button(Save) { text = buttonText };
            Add(OneSdkUI.CreateWideAction(_button, $"Writes {className}.cs. The key is used after scripts recompile."));
            Refresh();
        }

        /// <summary>
        /// The status line now shown.
        /// </summary>
        internal OneSdkUI.StateLine State => _state;

        /// <summary>
        /// The key field, for tests.
        /// </summary>
        internal TextField Field => _field;

        void Save()
        {
            var key = _field.value?.Trim() ?? string.Empty;
            if (key.Length == 0)
            {
                return;
            }

            _generate(key);
            _generatedKey = key;
            Debug.Log($"[ONE SDK] Generated {TangleGenerator.OutputPath(_className)}. The key is available after scripts recompile.");
            Refresh();
        }

        /// <summary>
        /// Updates the status line and the button from the field and the compiled class.
        /// </summary>
        internal void Refresh()
        {
            var compiled = _compiledKey();
            var entered = _field.value?.Trim() ?? string.Empty;
            // Until scripts recompile, the compiled key is still the old one; the key just written is not a difference.
            var awaitingCompile = entered.Length > 0 && entered == _generatedKey && entered != compiled;
            _button.SetEnabled(entered.Length > 0 && entered != compiled && !awaitingCompile);

            if (awaitingCompile || (compiled == null && entered.Length > 0 && TangleGenerator.Exists(_className)))
            {
                _state.Set(OneSdkUI.State.None, $"{_className}.cs is written. Waiting for scripts to compile.");
            }
            else if (compiled != null)
            {
                if (entered.Length > 0 && entered != compiled)
                {
                    _state.Set(OneSdkUI.State.Warning, $"The key above is not saved yet. Press {_buttonText}.");
                }
                else
                {
                    _state.Set(OneSdkUI.State.Ok, $"The key is saved in {_className}.cs.");
                }
            }
            else
            {
                var (state, text) = _missing();
                _state.Set(state, text);
            }
        }
    }
}
