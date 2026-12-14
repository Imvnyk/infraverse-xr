using System.Collections;
using InfraVerseXR.Cyber;
using InfraVerseXR.Unity;
using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Fil narratif : relie les deux missions existantes sans toucher à leur logique.
    //   Accueil (2 fenêtres) → Mission 1 « Panne informatique » → félicitations → porte déverrouillée
    //   → salle suivante → incident ransomware (2 fenêtres) → Mission 2 « Cybersécurité » → bilan.
    // Les missions elles-mêmes restent celles des Behaviours (Demarrer, Diagnostiquer, Isoler, ...).
    public class MissionFlow : MonoBehaviour
    {
        public InfrastructureScenarioBehaviour? infrastructure;
        public CyberScenarioBehaviour? cyber;
        public TechnicianAvatar? avatar;
        public ThirdPersonCamera? cameraRig;
        public DialogueUI? ui;
        public MissionDoor? door;
        public GuideNPC? guide;
        public Transform? guideSpotMission2;

        [Tooltip("Z à franchir (après la porte) pour entrer dans la salle de la mission 2.")]
        public float mission2EnterZ = 8.3f;

        [Tooltip("Démarrer en vue à la première personne (exploration façon Backrooms).")]
        public bool firstPerson = true;

        private const string Speaker = "Sara · Responsable d'exploitation";

        private enum Step { Intro, Mission1, Mission1Done, ToDoor, Mission2Intro, Mission2, Finished }
        private Step step = Step.Intro;

        private void Start()
        {
            if (ui == null) ui = gameObject.AddComponent<DialogueUI>();
            if (cameraRig != null && firstPerson) cameraRig.SetMode(CameraMode.FirstPerson);
            if (door != null) door.Opened += () => ui.SetObjective("Entre dans la salle de cybersécurité.");
            ui.SetFade(1f);
            StartCoroutine(Intro());
        }

        private void Update()
        {
            switch (step)
            {
                case Step.Mission1:
                    if (infrastructure != null && infrastructure.IsFinished)
                    {
                        step = Step.Mission1Done;
                        StartCoroutine(Mission1Complete());
                    }
                    break;

                case Step.ToDoor:
                    if (door != null && door.IsOpen && avatar != null && avatar.transform.position.z > mission2EnterZ)
                    {
                        step = Step.Mission2Intro;
                        StartCoroutine(Mission2Intro());
                    }
                    break;

                case Step.Mission2:
                    if (cyber != null && cyber.Result != null)
                    {
                        step = Step.Finished;
                        StartCoroutine(Mission2Complete());
                    }
                    break;
            }
        }

        // ---------------------------------------------------------------- Mission 1

        private IEnumerator Intro()
        {
            DialogueUI ui = this.ui!;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return ui.Fade(1f, 0f, 1.6f);
            yield return ui.Banner("MISSION 1", "PANNE INFORMATIQUE");

            yield return ui.Show(Speaker, "Bienvenue dans le data center",
                "Bonjour, et bienvenue dans l'équipe ! Je suis Sara, responsable de l'exploitation de ce data center.\n\n" +
                "Tu rejoins l'équipe en tant qu'ingénieur informatique : ton rôle est de surveiller l'infrastructure, " +
                "de diagnostiquer les pannes et de rétablir les services le plus vite possible. " +
                "Ici, chaque minute d'arrêt compte pour les utilisateurs.",
                "Suivant");

            yield return ui.Show(Speaker, "La situation",
                "Depuis quelques minutes, le site web de l'entreprise répond mal et les utilisateurs signalent des erreurs. " +
                "Plusieurs serveurs de cette salle affichent des alertes.\n\n" +
                "Indices : les barres lumineuses des baies et les gyrophares (vert : normal, jaune : dégradé, rouge : hors service), " +
                "les paquets de données sur les câbles, qui montrent quel serveur dépend de quel autre, et le poste de supervision. " +
                "Attention : un serveur en alerte n'est pas forcément la cause de la panne.\n\n" +
                "Approche-toi d'une baie : [F] diagnostiquer · [R] restaurer · [H] conseil (coûte des points).",
                "Commencer");

            step = Step.Mission1;
            infrastructure?.Demarrer();
            ui.SetObjective("Trouve la cause de la panne et rétablis les services.");
        }

        private IEnumerator Mission1Complete()
        {
            DialogueUI ui = this.ui!;
            yield return new WaitForSecondsRealtime(1.4f);
            int score = infrastructure != null ? infrastructure.Score : 0;

            yield return ui.Show(Speaker, "Mission accomplie",
                $"Bravo ! L'infrastructure est rétablie et tous les services répondent de nouveau. Note : {score}/100.\n\n" +
                "Mais pas le temps de souffler : une alerte de sécurité vient d'être levée dans la salle voisine. " +
                "J'ai déverrouillé la porte au fond de la salle : rejoins-moi de l'autre côté.",
                "Continuer");

            door?.Unlock();
            ui.SetObjective("Dirige-toi vers la porte au fond de la salle et appuie sur [E].");
            step = Step.ToDoor;
        }

        // ---------------------------------------------------------------- Mission 2

        private IEnumerator Mission2Intro()
        {
            DialogueUI ui = this.ui!;
            yield return ui.Fade(0f, 1f, 0.5f);
            if (guide != null && guideSpotMission2 != null) guide.TeleportTo(guideSpotMission2);
            ui.SetObjective("");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return ui.Fade(1f, 0f, 0.8f);
            yield return ui.Banner("MISSION 2", "CYBERSÉCURITÉ");

            yield return ui.Show(Speaker, "Alerte : incident de sécurité",
                "On a un problème sérieux. Le serveur WEB établit des connexions sortantes inhabituelles " +
                "et des fichiers « .locked » commencent à apparaître : c'est une attaque par rançongiciel (ransomware).\n\n" +
                "Ici tout est simulé, mais l'attaque se comporte comme une vraie : elle se propage d'un serveur à l'autre " +
                "par le réseau, puis chiffre les données. Si elle atteint la sauvegarde, nous ne pourrons plus rien restaurer.",
                "Suivant");

            yield return ui.Show(Speaker, "Situation et objectifs",
                "L'attaque progresse à chaque cycle (toutes les 5 secondes) : surveille les gyrophares, le mur de supervision " +
                "et les paquets sur les câbles (orange : l'infection peut passer).\n\n" +
                "Tes objectifs : [F] signaler les serveurs compromis · [I] les isoler du réseau pour stopper la propagation · " +
                "[P] protéger la sauvegarde (baie BACKUP) · [R] restaurer puis [C] reconnecter les serveurs, en respectant " +
                "leurs dépendances · [V] vérifier pour clôturer l'incident.  [H] conseil si tu es bloqué.",
                "Commencer");

            step = Step.Mission2;
            cyber?.Demarrer();
            ui.SetObjective("Contiens le ransomware, protège la sauvegarde et restaure les services.");
        }

        private IEnumerator Mission2Complete()
        {
            DialogueUI ui = this.ui!;
            yield return new WaitForSecondsRealtime(1.6f);
            CyberResult result = cyber!.Result!;
            int score = cyber.Score;
            string verdict = result.Outcome == CyberOutcome.Success
                ? "Excellent travail : l'attaque est contenue, la sauvegarde est intacte et tous les services sont rétablis."
                : result.Outcome == CyberOutcome.PartialSuccess
                    ? "L'incident est maîtrisé, mais pas sans dégâts. Relis le rapport pour voir ce qui aurait pu être fait plus tôt."
                    : "L'attaque a pris le dessus cette fois. Ce n'est qu'une simulation : analyse le rapport et réessaie.";

            yield return ui.Show(Speaker, "Bilan de l'incident",
                $"{verdict}\n\n{result.Message}\nNote : {score}/100 · erreurs : {cyber.ErrorCount} · conseils : {cyber.HintsUsed}.\n\n" +
                "Le rapport détaillé a été enregistré pour la séance de débriefing.",
                "Rejouer la mission 2", "Terminer");

            if (ui.LastChoice == 0)
            {
                step = Step.Mission2;
                cyber.Demarrer();
                ui.SetObjective("Contiens le ransomware, protège la sauvegarde et restaure les services.");
            }
            else
            {
                ui.SetObjective("Simulation terminée. Merci, ingénieur !");
            }
        }
    }
}
