using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// The castle boss. It sits in the middle of the arena and can't be hurt by punches.
// It turns to face the nearest frog, then either
//   - STRIKES (frog within strikeRange): rears up and hisses (warning), then lunges and hits a cone in front, or
//   - SPITS venom (frog farther away): a slow ball the frogs can dodge.
// The only way to beat it is the axe: pull the 3 levers (AxeDrop), the axe falls, AxeDrop calls Kill().
public class SnakeBoss : MonoBehaviour
{
    [Header("Model")]
    public Transform model;                 // the snake model (child); turned and moved for the lunge
    public Animator animator;               // optional: uses Hiss / Attack / Die triggers if the controller has them
    public float headHeight = 4f;           // where the axe lands (metres above the boss's position)

    [Header("Strike (close)")]
    public float strikeRange = 9f;
    [Range(10f, 360f)] public float strikeArc = 160f;   // degrees in front that the lunge covers
    public float closeRadius = 6f;          // frogs this close are hit whatever way the snake faces
    public float lungeDrop = 1.8f;          // the head dives this far down during the lunge (frogs are small)
    public int strikeDamage = 6;
    public float strikeKnockback = 6f;
    public float strikeWarning = 1.2f;      // rear-up + hiss time: the frogs' cue to get out (a red circle shows the reach)
    public float lungeDistance = 3f;

    [Header("Spit (far)")]
    public float spitRange = 26f;           // short enough that it can't reach the NPC in the entrance hall
    public int spitDamage = 3;
    public float spitSpeed = 14f;
    public float spitWarning = 0.5f;

    [Header("Timing")]
    public float cooldown = 2f;             // rest between attacks
    public float turnSpeed = 120f;          // degrees per second

    [Header("Waking up")]
    public bool startAsleep = true;         // does nothing until Wake() (a BossWakeZone at the arena door calls it)

    [Header("Sound")]
    public AudioClip hissSound;
    public UnityEvent onDefeated = new UnityEvent();

    public bool IsDead { get; private set; }
    public bool IsAwake { get; private set; }

    GameObject warning;                     // red disc on the floor during the strike warning

    AudioSource voice;
    float nextAttack;
    bool busy;
    Vector3 modelHome;

    void Awake()
    {
        if (!model) model = transform;
        if (!animator) animator = GetComponentInChildren<Animator>();
        modelHome = model.localPosition;
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 0f;            // 2D: both frogs hear the hiss clearly (testers said it was too quiet)
        nextAttack = Time.time + 3f;
        IsAwake = !startAsleep;

        warning = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(warning.GetComponent<Collider>());
        warning.name = "Strike Warning";
        warning.transform.SetParent(transform, false);
        warning.transform.localPosition = Vector3.up * 0.04f;
        warning.transform.localScale = new Vector3(strikeRange * 2f, 0.01f, strikeRange * 2f);
        warning.GetComponent<Renderer>().material.color = new Color(0.8f, 0.1f, 0.08f);
        warning.SetActive(false);
    }

    public void Wake()
    {
        if (IsAwake) return;
        IsAwake = true;
        nextAttack = Time.time + 2f;
        if (hissSound) { voice.PlayOneShot(hissSound); voice.PlayOneShot(hissSound); }
    }

    void Update()
    {
        if (IsDead || busy || !IsAwake) return;
        Transform target = NearestFrog(out float dist);
        if (!target) return;

        TurnTowards(target.position, turnSpeed * Time.deltaTime);
        if (Time.time < nextAttack || dist > spitRange) return;

        StartCoroutine(dist <= strikeRange ? Strike() : Spit(target));
    }

    IEnumerator Strike()
    {
        busy = true;
        Trigger("Hiss");
        if (hissSound) voice.PlayOneShot(hissSound);

        // Warning: rear up (rise a little), still tracking the frogs
        Vector3 up = modelHome + Vector3.up * 0.8f;
        warning.SetActive(true);
        for (float t = 0; t < strikeWarning; t += Time.deltaTime)
        {
            model.localPosition = Vector3.Lerp(modelHome, up, t / strikeWarning);
            if (NearestFrog(out _) is Transform f) TurnTowards(f.position, turnSpeed * 0.5f * Time.deltaTime);
            yield return null;
        }

        // Lunge forward fast, hit everything in the cone, then pull back
        Trigger("Attack");
        Vector3 fwd = Flat(model.forward);
        Vector3 localFwd = model.parent ? model.parent.InverseTransformDirection(fwd) : fwd;
        Vector3 lunge = modelHome + localFwd * lungeDistance + Vector3.down * lungeDrop;
        yield return Move(up, lunge, 0.12f);
        HitCone(fwd);
        warning.SetActive(false);
        Sfx.Play("impactPunch_heavy", transform.position + fwd * strikeRange * 0.6f, 1f);
        yield return Move(lunge, modelHome, 0.4f);

        nextAttack = Time.time + cooldown;
        busy = false;
    }

    IEnumerator Spit(Transform target)
    {
        busy = true;
        Trigger("Hiss");
        for (float t = 0; t < spitWarning; t += Time.deltaTime)
        {
            TurnTowards(target.position, turnSpeed * Time.deltaTime);
            yield return null;
        }
        Trigger("Attack");
        Vector3 mouth = transform.position + Vector3.up * headHeight * 0.8f + Flat(model.forward) * 2f;
        Vector3 aim = target.position + Vector3.up * 1f;
        VenomBall.Fire(mouth, (aim - mouth).normalized * spitSpeed, spitDamage);

        nextAttack = Time.time + cooldown * 0.75f;
        busy = false;
    }

    void HitCone(Vector3 fwd)
    {
        foreach (var p in PlayerInput.all)
        {
            Vector3 to = p.transform.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            if (d > strikeRange + lungeDistance + 1f) continue;
            if (d > closeRadius && Vector3.Angle(fwd, to) > strikeArc / 2f) continue;
            if (p.TryGetComponent(out Health h)) h.TakeDamage(strikeDamage);
            if (p.TryGetComponent(out Knockback kb)) kb.Push(transform.position, strikeKnockback);
        }
    }

    // Called by AxeDrop when the axe lands.
    public void Kill()
    {
        if (IsDead) return;
        IsDead = true;
        StopAllCoroutines();
        if (warning) warning.SetActive(false);
        Trigger("Die");
        StartCoroutine(Sink());
        onDefeated.Invoke();
    }

    IEnumerator Sink()
    {
        Vector3 start = model.localScale;
        for (float t = 0; t < 1.5f; t += Time.deltaTime)
        {
            model.localScale = Vector3.Lerp(start, new Vector3(start.x * 1.3f, start.y * 0.15f, start.z * 1.3f), t / 1.5f);   // squashed flat
            yield return null;
        }
    }

    // ---------- helpers ----------

    Transform NearestFrog(out float dist)
    {
        Transform best = null;
        dist = float.MaxValue;
        foreach (var p in PlayerInput.all)
        {
            if (p.TryGetComponent(out Health h) && h.IsDead) continue;
            Vector3 d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < dist) { dist = d.magnitude; best = p.transform; }
        }
        return best;
    }

    void TurnTowards(Vector3 point, float maxDegrees)
    {
        Vector3 d = Flat(point - transform.position);
        if (d.sqrMagnitude < 0.01f) return;
        model.rotation = Quaternion.RotateTowards(model.rotation, Quaternion.LookRotation(d), maxDegrees);
    }

    IEnumerator Move(Vector3 from, Vector3 to, float time)
    {
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            model.localPosition = Vector3.Lerp(from, to, t / time);
            yield return null;
        }
        model.localPosition = to;
    }

    void Trigger(string name)
    {
        if (!animator || !animator.runtimeAnimatorController) return;
        foreach (var p in animator.parameters)
            if (p.name == name && p.type == AnimatorControllerParameterType.Trigger) { animator.SetTrigger(name); return; }
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, strikeRange);
        Gizmos.color = new Color(0.4f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, spitRange);
    }
}
