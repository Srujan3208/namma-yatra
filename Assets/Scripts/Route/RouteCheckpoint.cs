using UnityEngine;
using UnityEngine.Events;

namespace NammaYatra.Route
{
    [RequireComponent(typeof(Collider))]
    public sealed class RouteCheckpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointName = "Checkpoint";
        [SerializeField] private UnityEvent onReached;

        private bool reached;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (reached || !other.CompareTag("Player")) return;
            reached = true;
            Debug.Log($"Namma Yatra: reached {checkpointName}", this);
            onReached?.Invoke();
        }
    }
}
