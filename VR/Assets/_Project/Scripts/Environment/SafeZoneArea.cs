using UnityEngine;

namespace FirefighterVR.Environment
{
    public sealed class SafeZoneArea : MonoBehaviour
    {
        public bool Contains(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) < .90f && Mathf.Abs(local.z) < .75f && Mathf.Abs(local.y) < .45f;
        }
    }
}
