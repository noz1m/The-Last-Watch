using System;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    internal sealed class KeyHintLayout : MonoBehaviour
    {
        private Action layout;
        internal void Initialize(Action refresh)
        {
            layout = refresh;
            layout();
        }
        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += Refresh;
            Refresh();
        }
        private void OnDisable() => LocalizationManager.LanguageChanged -= Refresh;
        private void Refresh() => layout?.Invoke();
    }
}
