using System.Collections;
using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>
    /// The project starts the headset simulator in every scene. The flat app doesn't use it,
    /// so this switches it off here. The VR room is not affected.
    /// </summary>
    public class HideVrSimulator : MonoBehaviour
    {
        IEnumerator Start()
        {
            for (int frame = 0; frame < 5; frame++)
            {
                foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                {
                    string type = b.GetType().Name;
                    if (type == "XRInteractionSimulator" || type == "XRDeviceSimulator")
                        b.transform.root.gameObject.SetActive(false);
                }
                yield return null;
            }
        }
    }
}
