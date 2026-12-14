using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace InfraVerseXR.Gameplay
{

public enum CameraMode { ThirdPerson, FirstPerson, TopDown, Overview }

/// <summary>
/// Caméra à modes multiples : 3e personne, 1re personne, vue du dessus, vue d'ensemble fixe.
/// Souris = tourner (curseur capturé), Échap/Alt = libérer le curseur, molette = zoom, Tab = mode suivant, touches 1-2-3-4 = mode direct.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform? target;
    public CameraMode mode = CameraMode.ThirdPerson;
    public float distance = 6.5f;       // 3e personne
    public float topDownDistance = 15f; // vue du dessus
    public float height = 1.5f;
    public float yaw = 0f;
    public float pitch = 22f;

    public event Action<CameraMode>? ModeChanged;

    [Header("Vue d'ensemble (mode 4)")]
    public Vector3 overviewCenter = new Vector3(0f, 0f, 3f);
    public Vector3 overviewOffset = new Vector3(0f, 11f, -11f);

    private Renderer[]? avatarRenderers;
    private bool captured = true;     // curseur capturé = la souris fait tourner la caméra (comme Minecraft)
    private bool lastLocked;

    /// <summary>Vrai quand la souris pilote la caméra.</summary>
    public bool MouseLookActive { get; private set; }

    /// <summary>Capture/libère le curseur : Échap ou Alt maintenu = libre (pour cliquer les boutons), clic dans la scène = recapture.</summary>
    private void UpdateCursor()
    {
        if (GameInput.EscapePressed()) captured = false;
        if (!captured && GameInput.ClickPressed() &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            captured = true;

        // Pendant un dialogue (GameInput.Blocked), la souris est libre pour cliquer les boutons.
        bool wantLock = captured && !GameInput.Blocked && mode != CameraMode.Overview && !GameInput.FreeCursorHeld();
        MouseLookActive = wantLock;
        if (wantLock != lastLocked || Cursor.lockState != (wantLock ? CursorLockMode.Locked : CursorLockMode.None))
        {
            Cursor.lockState = wantLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !wantLock;
            lastLocked = wantLock;
        }
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static string ModeLabel(CameraMode m)
    {
        switch (m)
        {
            case CameraMode.FirstPerson: return "1re personne";
            case CameraMode.TopDown: return "Vue du dessus";
            case CameraMode.Overview: return "Vue d'ensemble";
            default: return "3e personne";
        }
    }

    public void Cycle()
    {
        SetMode((CameraMode)(((int)mode + 1) % 4));
    }

    public void SetMode(CameraMode m)
    {
        mode = m;
        switch (m)
        {
            case CameraMode.ThirdPerson: pitch = 22f; break;
            case CameraMode.FirstPerson: pitch = 5f; break;
            case CameraMode.TopDown: pitch = 68f; break;
        }
        ApplyAvatarVisibility();
        if (ModeChanged != null) ModeChanged(m);
    }

    private void Start()
    {
        ApplyAvatarVisibility();
    }

    /// <summary>En 1re personne, le corps est masqué (on ne voit pas l'intérieur de la tête).</summary>
    private void ApplyAvatarVisibility()
    {
        if (target == null) return;
        if (avatarRenderers == null) avatarRenderers = target.GetComponentsInChildren<Renderer>(true);
        bool visible = mode != CameraMode.FirstPerson;
        foreach (Renderer r in avatarRenderers)
            if (r != null) r.enabled = visible;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        UpdateCursor();
        if (GameInput.CameraCycle()) Cycle();
        int direct = GameInput.CameraDirect();
        if (direct >= 1 && direct <= 4 && (CameraMode)(direct - 1) != mode) SetMode((CameraMode)(direct - 1));

        if (mode == CameraMode.Overview)
        {
            Vector3 ovPos = overviewCenter + overviewOffset;
            Vector3 ovLook = overviewCenter + Vector3.up * 0.8f;
            transform.position = Vector3.Lerp(transform.position, ovPos, 1f - Mathf.Exp(-8f * Time.deltaTime));
            Quaternion look = Quaternion.LookRotation(ovLook - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-8f * Time.deltaTime));
            return;
        }

        if (MouseLookActive)
        {
            Vector2 d = GameInput.LookDelta();
            yaw += d.x * 0.15f;
            if (mode == CameraMode.FirstPerson) pitch = Mathf.Clamp(pitch - d.y * 0.15f, -85f, 85f);
            else if (mode == CameraMode.ThirdPerson) pitch = Mathf.Clamp(pitch - d.y * 0.15f, -15f, 80f);
            else if (mode == CameraMode.TopDown) pitch = Mathf.Clamp(pitch - d.y * 0.15f, 35f, 89f);
        }

        float scroll = GameInput.Scroll();
        if (Mathf.Abs(scroll) > 0.01f)
        {
            if (mode == CameraMode.ThirdPerson) distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 0.6f, 3f, 12f);
            else if (mode == CameraMode.TopDown) topDownDistance = Mathf.Clamp(topDownDistance - Mathf.Sign(scroll) * 1.2f, 7f, 24f);
        }

        if (mode == CameraMode.FirstPerson)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = target.position + Vector3.up * 1.72f + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.2f;
            transform.rotation = rot;
            return;
        }

        Vector3 focus = target.position + Vector3.up * height;
        float dist = mode == CameraMode.TopDown ? topDownDistance : distance;
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = -(orbit * Vector3.forward);
        // La caméra ne traverse ni murs ni serveurs : on la rapproche du joueur si un obstacle est derrière lui.
        RaycastHit hit;
        if (Physics.SphereCast(focus, 0.25f, back, out hit, dist, ~0, QueryTriggerInteraction.Ignore))
            dist = Mathf.Max(hit.distance - 0.1f, 0.6f);
        Vector3 pos = focus + back * dist;
        pos.y = Mathf.Max(pos.y, 0.4f);

        transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-14f * Time.deltaTime));
        transform.rotation = Quaternion.LookRotation(focus - transform.position);
    }

    /// <summary>Direction « avant » de la caméra, à plat (pour déplacer le joueur).</summary>
    public Vector3 FlatForward()
    {
        return Quaternion.Euler(0f, mode == CameraMode.Overview ? 0f : yaw, 0f) * Vector3.forward;
    }
}
}
