using UnityEngine;

namespace Tidebound
{
    /// <summary>Restoran açılınca turist teknesi uzaktan gelip terasın yanına bağlanır ve orada kalır.</summary>
    public sealed class TourBoat : MonoBehaviour
    {
        [SerializeField] private BoatMotion boat;
        [SerializeField] private Vector3[] arrivalPath = new Vector3[0];
        [SerializeField] private Vector3 dockHeading = Vector3.forward;
        [SerializeField] private HarborAudio sounds;
        [SerializeField, Min(1f)] private float seconds = 6f;

        private bool sailed;

        private void Start()
        {
            if (sailed) return;
            sailed = true;
            boat.Sail(arrivalPath, seconds, SailEase.Arrive, dockHeading, appear: true);
            sounds.PlayToot(arrivalPath[arrivalPath.Length - 1]);
        }
    }
}
