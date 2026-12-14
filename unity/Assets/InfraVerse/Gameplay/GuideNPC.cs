using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Sara, responsable d'exploitation : personnage guide des missions.
    // Respire, suit le joueur du regard, et « parle » (bouche + hochements) pendant les dialogues.
    public class GuideNPC : MonoBehaviour
    {
        public Transform? head;
        public Transform? mouth;
        public Transform? body;
        public Transform? armL, armR;
        public Transform? lookTarget;      // en général la caméra du joueur
        public DialogueUI? dialogue;
        public Camera? portraitCamera;

        private Vector3 mouthScale = Vector3.one;
        private float bodyY;

        private void Awake()
        {
            if (mouth != null) mouthScale = mouth.localScale;
            if (body != null) bodyY = body.localPosition.y;
        }

        private void LateUpdate()
        {
            float t = Time.time;
            bool speaking = dialogue != null && dialogue.IsSpeaking;

            // Tout le corps se tourne doucement vers le joueur.
            if (lookTarget != null)
            {
                Vector3 to = lookTarget.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 3f * Time.deltaTime);
            }

            if (body != null)
            {
                Vector3 p = body.localPosition;
                p.y = bodyY + Mathf.Sin(t * 1.8f) * 0.008f;
                body.localPosition = p;
            }

            if (head != null)
            {
                float nod = speaking ? Mathf.Sin(t * 7f) * 4f : Mathf.Sin(t * 0.7f) * 1.5f;
                float tilt = Mathf.Sin(t * 0.45f) * 3f;
                head.localRotation = Quaternion.Euler(nod, tilt, 0f);
            }

            if (mouth != null)
            {
                float open = speaking ? 1f + Mathf.Abs(Mathf.Sin(t * 16f)) * 2.2f : 1f;
                mouth.localScale = new Vector3(mouthScale.x, mouthScale.y * open, mouthScale.z);
            }

            if (armR != null) armR.localRotation = Quaternion.Euler(speaking ? -25f + Mathf.Sin(t * 4f) * 10f : -8f, 0f, 0f);
            if (armL != null) armL.localRotation = Quaternion.Euler(-35f, 0f, 0f);   // tient la tablette
        }

        public void TeleportTo(Transform spot)
        {
            transform.position = spot.position;
            transform.rotation = spot.rotation;
        }
    }
}
