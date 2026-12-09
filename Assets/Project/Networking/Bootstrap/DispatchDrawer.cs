using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class DispatchDrawer : MonoBehaviour
    {
        [SerializeField] private Button[] tabs;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private CanvasGroup hud;
        [SerializeField] private SurveillanceMonitor surveillance;

        private UnityAction[] actions;
        private int openPage = -1;

        private void Awake()
        {
            actions = new UnityAction[tabs.Length];
            for (var index = 0; index < tabs.Length; index++)
            {
                var page = index;
                actions[index] = () => Show(openPage == page ? -1 : page);
                tabs[index].onClick.AddListener(actions[index]);
            }
            Show(-1);
        }

        private void OnDisable()
        {
            if (actions != null) Show(-1);
        }

        private void OnDestroy()
        {
            for (var index = 0; index < actions.Length; index++)
            {
                tabs[index].onClick.RemoveListener(actions[index]);
            }
        }

        internal void ClosePage() => Show(-1);

        internal bool HasOpenPage => openPage >= 0;
        internal void TogglePage(int page) => Show(openPage == page ? -1 : page);

        private void Show(int page)
        {
            openPage = page;
            for (var index = 0; index < pages.Length; index++)
            {
                var active = index == openPage;
                pages[index].SetActive(active);
                tabs[index].image.color = active
                    ? new Color32(52, 85, 88, 255)
                    : new Color32(33, 47, 55, 255);
            }
        }
    }
}
