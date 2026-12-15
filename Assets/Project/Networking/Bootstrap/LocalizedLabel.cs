using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    internal sealed class LocalizedLabel : MonoBehaviour
    {
        private Text label;
        public string Source { get; private set; }

        internal void Set(Text target, string source)
        {
            if (!label)
            {
                label = target;
                OperationsUi.ApplyDefaultFont(label);
                if (!label.resizeTextForBestFit)
                {
                    label.resizeTextMaxSize = label.fontSize;
                    label.resizeTextMinSize = Mathf.Min(TypeScale.Caption, label.fontSize);
                    label.resizeTextForBestFit = true;
                }
            }
            if (Source == source) return;
            Source = source;
            Refresh();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => LocalizationManager.LanguageChanged -= Refresh;
        private void Refresh()
        {
            if (label) label.text = LocalizationManager.Resolve(Source);
        }
    }
}
