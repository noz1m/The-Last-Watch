using UnityEngine;

using TheLastWatch.Core.Application;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameCompositionRoot))]
    public sealed class SessionController : MonoBehaviour
    {
        public SessionApplicationService Service { get; private set; }

        private void Awake()
        {
            Service = GetComponent<GameCompositionRoot>().SessionService;
        }

        public void StartSession()
        {
            Service.Start();
        }

        public void FinishSession()
        {
            if (!GetComponent<GameCompositionRoot>().Flood.Active) Service.Finish();
        }
    }
}
