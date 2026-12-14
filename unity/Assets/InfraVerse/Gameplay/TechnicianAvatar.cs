using System;
using UnityEngine;

namespace InfraVerseXR.Gameplay
{

/// <summary>
/// Technicien style Minecraft : se déplace librement (WASD/ZQSD/flèches, Espace = saut, Maj = courir)
/// ou marche automatiquement vers un serveur puis exécute une action.
/// Le déplacement utilise un CharacterController : sol, murs et serveurs sont solides.
/// </summary>
public class TechnicianAvatar : MonoBehaviour
{
    public CharacterController? controller;
    public ThirdPersonCamera? cameraRig;
    public Transform? body;           // torse + tête + bras
    public Transform? legL, legR;     // pivots aux hanches
    public Transform? kneeL, kneeR;   // genoux (modèle riggé), facultatifs
    public Transform? armL, armR;     // pivots aux épaules
    public float walkSpeed = 4f;
    public float sprintMultiplier = 1.7f;
    public float jumpHeight = 1.1f;
    public float workDuration = 0.8f;
    [Tooltip("Tablette de diagnostic, visible seulement pendant une intervention.")]
    public GameObject? tool;

    private enum Mode { Idle, Walking, Working }
    private Mode mode;
    private Vector3 target, lookPoint;
    private Action? onArrive;
    private float phase, workTimer, bodyBaseY, vy, stallTimer;

    /// <summary>Vrai tant que le joueur déplace le personnage au clavier.</summary>
    public bool IsMovingByInput { get; private set; }
    public bool IsBusy { get { return mode != Mode.Idle; } }

    /// <summary>Déclenché quand le joueur reprend la main et annule une action en attente.</summary>
    public event Action? Cancelled;

    private void Awake()
    {
        if (body != null) bodyBaseY = body.localPosition.y;
        if (controller == null) controller = GetComponent<CharacterController>();
    }

    /// <summary>Marche vers 'position', se tourne vers 'look', joue l'animation de travail, puis appelle 'arrived'.</summary>
    public void GoTo(Vector3 position, Vector3 look, Action? arrived)
    {
        target = new Vector3(position.x, transform.position.y, position.z);
        lookPoint = look;
        onArrive = arrived;
        workTimer = 0f;
        stallTimer = 0f;
        mode = Mode.Walking;
    }

    /// <summary>Déjà à portée : se tourne vers 'look' et travaille directement.</summary>
    public void Work(Vector3 look, Action? arrived)
    {
        lookPoint = look;
        onArrive = arrived;
        workTimer = 0f;
        mode = Mode.Working;
    }

    /// <summary>Annule l'action en cours (ex. Rejouer).</summary>
    public void Cancel()
    {
        onArrive = null;
        mode = Mode.Idle;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Vector2 input = GameInput.Move();
        IsMovingByInput = input.sqrMagnitude > 0.01f;

        // Le joueur reprend la main : l'action en attente est annulée.
        if (IsMovingByInput && mode != Mode.Idle)
        {
            Cancel();
            if (Cancelled != null) Cancelled();
        }

        Vector3 planar = Vector3.zero;   // vitesse horizontale (m/s)
        Quaternion? faceRot = null;

        if (mode == Mode.Walking)
        {
            Vector3 d = target - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist < 0.1f || stallTimer > 0.8f)
            {
                if (stallTimer > 0.8f) Teleport(target);   // chemin bloqué : on se place devant le serveur
                mode = Mode.Working;
                workTimer = 0f;
            }
            else
            {
                planar = d / dist * Mathf.Min(walkSpeed * 1.3f, dist / Mathf.Max(dt, 0.0001f));
                faceRot = Quaternion.LookRotation(d);
            }
        }
        else if (input.sqrMagnitude > 0.01f)
        {
            Vector3 fwd = cameraRig != null ? cameraRig.FlatForward() : Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, 90f, 0f) * fwd;
            Vector3 dir = fwd * input.y + right * input.x;
            planar = dir * walkSpeed * (GameInput.Sprint() ? sprintMultiplier : 1f);
            faceRot = Quaternion.LookRotation(dir);
        }

        // Gravité + saut
        bool grounded = controller != null && controller.isGrounded;
        if (grounded && vy < 0f) vy = -2f;
        if (grounded && mode == Mode.Idle && GameInput.Jump()) vy = Mathf.Sqrt(jumpHeight * 2f * 20f);
        vy -= 20f * dt;

        Vector3 before = transform.position;
        Vector3 motion = (planar + Vector3.up * vy) * dt;
        if (controller != null) controller.Move(motion); else transform.position += motion;

        if (mode == Mode.Walking)
        {
            Vector3 moved = transform.position - before; moved.y = 0f;
            stallTimer = moved.magnitude < planar.magnitude * dt * 0.2f ? stallTimer + dt : 0f;
        }

        // Orientation
        if (mode == Mode.Working && lookPoint != Vector3.zero)
        {
            Vector3 l = lookPoint - transform.position; l.y = 0f;
            if (l.sqrMagnitude > 0.01f) faceRot = Quaternion.LookRotation(l);
        }
        if (faceRot.HasValue)
            transform.rotation = Quaternion.Slerp(transform.rotation, faceRot.Value, 14f * dt);

        if (tool != null && tool.activeSelf != (mode == Mode.Working)) tool.SetActive(mode == Mode.Working);

        Animate(planar.magnitude, dt);

        if (mode == Mode.Working)
        {
            workTimer += dt;
            if (workTimer >= workDuration)
            {
                mode = Mode.Idle;
                Action? cb = onArrive;
                onArrive = null;
                if (cb != null) cb();
            }
        }
    }

    private void Teleport(Vector3 p)
    {
        if (controller != null) controller.enabled = false;
        transform.position = new Vector3(p.x, transform.position.y, p.z);
        if (controller != null) controller.enabled = true;
    }

    private void Animate(float speed, float dt)
    {
        if (speed > 0.1f)
        {
            phase += dt * speed * 2.2f;
            float swing = Mathf.Sin(phase) * 40f;
            Swing(legL, swing); Swing(legR, -swing);
            // Le genou plie quand la jambe revient vers l'avant.
            Swing(kneeL, Mathf.Max(0f, Mathf.Sin(phase - 0.9f)) * 55f);
            Swing(kneeR, Mathf.Max(0f, Mathf.Sin(phase - 0.9f + Mathf.PI)) * 55f);
            if (mode == Mode.Working)
            {
                Swing(armL, -75f); Swing(armR, -75f);
            }
            else
            {
                Swing(armL, -swing * 0.8f); Swing(armR, swing * 0.8f);
            }
            Bob(Mathf.Abs(Mathf.Sin(phase)) * 0.05f);
            return;
        }

        Swing(legL, Mathf.LerpAngle(CurrentX(legL), 0f, 12f * dt));
        Swing(legR, Mathf.LerpAngle(CurrentX(legR), 0f, 12f * dt));
        Swing(kneeL, Mathf.LerpAngle(CurrentX(kneeL), 0f, 12f * dt));
        Swing(kneeR, Mathf.LerpAngle(CurrentX(kneeR), 0f, 12f * dt));

        if (mode == Mode.Working)
        {
            Swing(armL, Mathf.LerpAngle(CurrentX(armL), -75f, 14f * dt));
            Swing(armR, -75f + Mathf.Sin(workTimer * 22f) * 14f);   // « tape » sur le serveur
            Bob(0f);
        }
        else
        {
            Swing(armL, Mathf.LerpAngle(CurrentX(armL), 0f, 10f * dt));
            Swing(armR, Mathf.LerpAngle(CurrentX(armR), 0f, 10f * dt));
            Bob(Mathf.Sin(Time.time * 2f) * 0.008f);   // respiration
        }
    }

    private static void Swing(Transform? t, float degrees)
    {
        if (t != null) t.localRotation = Quaternion.Euler(degrees, 0f, 0f);
    }

    private static float CurrentX(Transform? t)
    {
        return t == null ? 0f : t.localEulerAngles.x;
    }

    private void Bob(float offset)
    {
        if (body == null) return;
        Vector3 p = body.localPosition;
        p.y = bodyBaseY + offset;
        body.localPosition = p;
    }
}
}
