using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Capture tool used to make the README GIFs and report screenshots.
/// Renders the main camera to PNG frames at a fixed rate while a small scripted scenario plays.
/// It does not change gameplay and is not used by the game itself.
/// </summary>
public class FrameRecorder : MonoBehaviour
{
    public enum Scenario { None, Guard, Spell }

    public Scenario scenario = Scenario.None;
    public string outDir = "";
    public float fps = 10f;
    public float seconds = 6f;
    public int width = 640;
    public int height = 360;
    public bool done;

    private IEnumerator Start()
    {
        Camera cam = Camera.main;
        Camera shot = null;
        if (scenario == Scenario.Guard) { shot = MakeShotCamera(); cam = shot; }
        foreach (Canvas c in FindObjectsByType<Canvas>())
            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f;
            }

        Directory.CreateDirectory(outDir);
        var rt = new RenderTexture(width, height, 24);
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        int total = Mathf.RoundToInt(fps * seconds);
        float start = Time.unscaledTime;
        float nextCast = 0.4f;
        bool placed = false;
        var caster = FindAnyObjectByType<SpellCaster>();
        var motor = FindAnyObjectByType<PlayerMotor>();

        for (int i = 0; i < total; i++)
        {
            float target = start + i / fps;
            while (Time.unscaledTime < target)
            {
                yield return null;
                RunScenario(Time.unscaledTime - start, ref placed, ref nextCast, caster, motor);
            }
            RunScenario(Time.unscaledTime - start, ref placed, ref nextCast, caster, motor);

            if (shot != null) AimShotCamera(shot);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(outDir, "f" + i.ToString("D4") + ".png"), tex.EncodeToPNG());
        }
        done = true;
        Debug.Log("[FrameRecorder] wrote " + total + " frames to " + outDir);
    }

    private Camera MakeShotCamera()
    {
        GameObject go = Instantiate(Camera.main.gameObject);
        go.name = "ShotCamera";
        go.tag = "Untagged";
        foreach (var c in go.GetComponents<Component>())
        {
            string n = c.GetType().Name;
            if (n == "CinemachineBrain" || n == "CameraObstructionFix" || n == "AudioListener") Destroy(c);
        }
        Camera cam = go.GetComponent<Camera>();
        cam.enabled = true;
        return cam;
    }

    private void AimShotCamera(Camera shot)
    {
        GuardAI g = null;
        foreach (var x in FindObjectsByType<GuardAI>()) if (x.name == "Guard_1") g = x;
        var motor = FindAnyObjectByType<PlayerMotor>();
        if (g == null || motor == null) return;
        Vector3 mid = (g.transform.position + motor.transform.position) * 0.5f + Vector3.up * 1.0f;
        Vector3 pos = mid + new Vector3(0f, 10f, -2.5f);
        shot.transform.position = Vector3.Lerp(shot.transform.position, pos, 0.25f);
        shot.transform.rotation = Quaternion.Slerp(shot.transform.rotation, Quaternion.LookRotation(mid - shot.transform.position), 0.25f);
    }

    private void RunScenario(float t, ref bool placed, ref float nextCast, SpellCaster caster, PlayerMotor motor)
    {
        if (scenario == Scenario.Guard && !placed && t > 0.6f && motor != null)
        {
            GuardAI g = null;
            foreach (var x in FindObjectsByType<GuardAI>()) if (x.name == "Guard_1") g = x;
            if (g != null)
            {
                Vector3 f = g.transform.forward; f.y = 0f; f.Normalize();
                Vector3 p = g.transform.position + f * 6f;
                p.x = Mathf.Clamp(p.x, -18f, 18f); p.z = Mathf.Clamp(p.z, -6.5f, 4f);
                motor.Teleport(p, Quaternion.LookRotation(-f));
            }
            placed = true;
        }
        if (scenario == Scenario.Spell && !placed && t > 0.3f && motor != null)
        {
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (var d in FindObjectsByType<TargetDummy>()) { sum += d.transform.position; n++; }
            if (n > 0)
            {
                Vector3 c = sum / n;
                motor.Teleport(new Vector3(c.x, c.y, c.z - 2.6f), Quaternion.identity);
            }
            placed = true;
        }
        if (scenario == Scenario.Spell && placed && caster != null && t > nextCast)
        {
            caster.TryCast();
            nextCast = t + 0.95f;
        }
    }
}
