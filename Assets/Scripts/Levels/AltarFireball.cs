using System.Collections;
using UnityEngine;

// The Giant Wasp puzzle: light every altar with a torch and a great fireball launches from the altars
// and kills the boss. `altars` are Ignitables; `target` is the boss's Health.
public class AltarFireball : MonoBehaviour
{
    public Ignitable[] altars;
    public Health target;
    public float flightTime = 1.2f;
    public float arcHeight = 10f;

    bool fired;

    void Update()
    {
        if (fired || !target || target.IsDead) return;
        int lit = 0;
        foreach (var a in altars) if (a && a.IsLit) lit++;
        if (lit < altars.Length) return;
        fired = true;
        StartCoroutine(Launch());
    }

    IEnumerator Launch()
    {
        ScreenMessage.Show("The altars roar to life!", 3f);
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.name = "Altar Fireball";
        ball.transform.localScale = Vector3.one * 2.2f;
        var r = ball.GetComponent<Renderer>();
        r.material.color = new Color(1f, 0.55f, 0.1f);
        r.material.EnableKeyword("_EMISSION");
        r.material.SetColor("_EmissionColor", new Color(1f, 0.5f, 0.1f) * 4f);
        var light = ball.AddComponent<Light>();
        light.type = LightType.Point; light.range = 25f; light.intensity = 8f; light.color = new Color(1f, 0.6f, 0.25f);

        Vector3 start = Vector3.zero;
        foreach (var a in altars) start += a.transform.position;
        start = start / altars.Length + Vector3.up * 3f;
        for (float t = 0; t < flightTime; t += Time.deltaTime)
        {
            if (!target) break;
            float k = t / flightTime;
            Vector3 end = target.transform.position + Vector3.up * 2f;     // follows the boss
            ball.transform.position = Vector3.Lerp(start, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * arcHeight;
            yield return null;
        }
        Sfx.Play("impactPunch_heavy", ball.transform.position, 1f);
        Destroy(ball);
        if (target) target.TakeDamage(target.maxHealth * 10);   // way past its health: invulnerability can't save it
        // a second hit in case the boss was briefly invulnerable from a frog's punch
        yield return new WaitForSeconds(0.3f);
        if (target && !target.IsDead) target.TakeDamage(target.maxHealth * 10);
    }
}
