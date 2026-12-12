using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Tabak tutma pozu: yürüme animasyonundan sonra kolları tabakların altına uzatır. Tek tabak önde iki elle
    /// kenarlarından, iki tabak her elde birer tane taşınır. Tabaklar gövdeye göre sabit durduğu için sallanmaz.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class CarryPose : MonoBehaviour
    {
        private const float BlendSpeed = 7f;

        // Model uzayında (x sağa, z öne). Sol taraf için x'in işareti döner.
        private static readonly Vector3 OnePlate = new Vector3(0f, 0.77f, 0.53f);
        private static readonly Vector3 OneHand = new Vector3(0.25f, 0.65f, 0.43f);
        private static readonly Vector3 TwoPlates = new Vector3(0.35f, 0.83f, 0.47f);
        private static readonly Vector3 TwoHands = new Vector3(0.33f, 0.67f, 0.38f);

        [SerializeField] private Transform model;
        [SerializeField] private Transform upperArmRight;
        [SerializeField] private Transform lowerArmRight;
        [SerializeField] private Transform handRight;
        [SerializeField] private Transform upperArmLeft;
        [SerializeField] private Transform lowerArmLeft;
        [SerializeField] private Transform handLeft;
        [Tooltip("İki tabak yeri: tek tabakta ilki ortaya gelir, iki tabakta biri sola biri sağa.")]
        [SerializeField] private Transform[] plates = new Transform[0];

        private int count;
        private float weight;
        private float spread;

        /// <summary>Eldeki tabak sayısı: 0, 1 veya 2.</summary>
        public void Hold(int plateCount)
        {
            // Boş elle alınan tabaklar yerinde belirir; elde tabak varken yenisi gelince kollar açılır.
            if (count == 0 && plateCount > 0) spread = plateCount > 1 ? 1f : 0f;
            count = plateCount;
            Place();
        }

        private void LateUpdate()
        {
            float step = Time.deltaTime * BlendSpeed;
            weight = Mathf.MoveTowards(weight, count > 0 ? 1f : 0f, step);
            if (count > 0) spread = Mathf.MoveTowards(spread, count > 1 ? 1f : 0f, step);
            if (weight <= 0f) return;

            Place();
            Vector3 hand = Vector3.Lerp(OneHand, TwoHands, spread);
            Reach(upperArmRight, lowerArmRight, handRight, hand, 1f);
            Reach(upperArmLeft, lowerArmLeft, handLeft, new Vector3(-hand.x, hand.y, hand.z), -1f);
        }

        private void Place()
        {
            plates[0].localPosition = Vector3.Lerp(OnePlate, new Vector3(-TwoPlates.x, TwoPlates.y, TwoPlates.z), spread);
            plates[1].localPosition = TwoPlates;
        }

        /// <summary>İki kemikli kol: dirsek dışa ve aşağı bükülür, el hedefe gider.</summary>
        private void Reach(Transform upper, Transform lower, Transform hand, Vector3 localTarget, float side)
        {
            Vector3 target = model.TransformPoint(localTarget);
            float first = Vector3.Distance(upper.position, lower.position);
            float second = Vector3.Distance(lower.position, hand.position);
            Vector3 toward = target - upper.position;
            float distance = Mathf.Clamp(toward.magnitude, Mathf.Abs(first - second) + 0.01f, first + second - 0.01f);
            toward.Normalize();
            float along = (first * first - second * second + distance * distance) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 pole = model.TransformDirection(new Vector3(side * 0.8f, -0.6f, -0.35f));
            Vector3 bend = Vector3.ProjectOnPlane(pole, toward).normalized;

            Aim(upper, lower, toward * along + bend * aside);
            Aim(lower, hand, target - lower.position);
        }

        private void Aim(Transform bone, Transform child, Vector3 direction)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f) return;
            Quaternion goal = Quaternion.FromToRotation(current.normalized, direction.normalized) * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation, goal, weight);
        }
    }
}
