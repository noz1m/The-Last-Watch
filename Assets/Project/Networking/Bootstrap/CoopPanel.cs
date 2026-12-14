using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed class CoopPanel : MonoBehaviour
    {
        [SerializeField] private ReserveCoopSession session;
        [SerializeField] private GameObject menu;
        [SerializeField] private Button open;
        [SerializeField] private Button close;
        [SerializeField] private Button host;
        [SerializeField] private Button join;
        [SerializeField] private Button leave;
        [SerializeField] private InputField address;
        [SerializeField] private InputField invite;
        [SerializeField] private Text status;
        [SerializeField] private Text caption;

        private void Awake()
        {
            open.onClick.AddListener(Toggle);
            close.onClick.AddListener(Hide);
            host.onClick.AddListener(session.Host);
            join.onClick.AddListener(Join);
            leave.onClick.AddListener(session.Stop);
            Hide();
        }

        private void OnDisable()
        {
            if (menu != null) Hide();
        }

        private void Update()
        {
            var online = session.PlayingOnline;
            var waiting = session.HasConnectionAttempt;
            var buttonText = online ? session.Connected ? "⟦common.co_op_connected⟧" : "⟦common.co_op_waiting⟧" : "⟦common.co_op⟧";
            if (caption.text != buttonText) caption.SetLocalized(buttonText);
            if (!menu.activeSelf) return;
            if (status.text != session.Status) status.SetLocalized(session.Status);
            host.interactable = join.interactable = !online && !waiting;
            leave.interactable = online || waiting;
        }

        private void Join() => session.Join(address.text, invite.text);
        private void Hide() => menu.SetActive(false);
        private void Toggle() => menu.SetActive(!menu.activeSelf);
    }
}
