using System.Collections;
using ArcadesTemplate.Core;
using UnityEngine;

/// Second floor, right after the bed crashed through the hole: the noise brings him up the stairs.
/// He comes up, then patrols - first around the hole, then around the desk, and round again - and
/// doesn't stop until she has left the floor. His vision cone works as usual (stay out of it or
/// hide under the coat); if he loses her during a chase he goes back to his round.
/// If he catches her and she retries, he is back on the floor after a head start, at the far end.
public class Floor2Patrol : MonoBehaviour
{
    [SerializeField] private EntityAI psycho;
    [Tooltip("Where he appears at the top of the stairs.")]
    [SerializeField] private Transform stairsTop;
    [Tooltip("His first step off the stairs into the hall.")]
    [SerializeField] private Transform offStairs;
    [Tooltip("Patrol: the points around the hole first, then the ones around the desk (it loops).")]
    [SerializeField] private Transform[] patrol;
    [SerializeField] private float startDelay = 2f;
    [SerializeField] private string message = "Heavy steps on the stairs... he's coming up!";

    const float RetryDelay = 5f;

    private bool retry, started;

    void Start()
    {
        // bed already down on arrival and the patrol not over: he caught her here and this is the retry
        retry = GameProgress.Get(StoryFlag.BedDropped);
        if (GameProgress.Get(StoryFlag.Floor2PatrolDone)) enabled = false;
    }

    void Update()
    {
        if (started || psycho == null) return;
        if (GameProgress.Get(StoryFlag.BedDropped)) { started = true; StartCoroutine(Come()); }
    }

    IEnumerator Come()
    {
        float delay = retry ? RetryDelay : startDelay;
        Debug.Log($"[Floor2Patrol] He comes in {delay} s (retry: {retry}).", this);
        yield return new WaitForSeconds(delay);
        if (RoomTransition.IsBusy) yield break;
        if (ArcadeMessageService.Instance != null && !string.IsNullOrEmpty(message)) ArcadeMessageService.Instance.ShowMessage(message);

        // she respawns close to the stairs, so on a retry he starts at the far end, looking away
        int farIndex = retry ? FarthestFromHer() : -1;
        Transform far = farIndex >= 0 ? patrol[farIndex] : null;
        Vector2 from = far != null ? far.position : stairsTop.position;
        Vector2 step = far == null && offStairs != null ? (Vector2)offStairs.position : from;
        var her = FindFirstObjectByType<TopDownMovement>();
        Vector2 look = far != null && her != null ? from - (Vector2)her.transform.position : step - from;
        psycho.ScriptAppear(from, look);
        if (far == null && offStairs != null)
        {
            psycho.ScriptWalkTo(step);
            while (!psycho.ScriptArrived || psycho.Hunting)
            {
                if (psycho.Current == EntityAI.State.Grabbing) yield break;
                yield return null;
            }
        }
        Debug.Log("[Floor2Patrol] He's on the floor - patrolling the hole, then the desk, until she leaves.", this);
        // on a retry he carries on round the loop from there instead of heading back past her
        psycho.BeginPatrol(patrol, far != null ? (farIndex + 1) % patrol.Length : 0);
    }

    int FarthestFromHer()
    {
        var her = FindFirstObjectByType<TopDownMovement>();
        if (her == null || patrol == null) return -1;
        int best = -1;
        float bestDistance = -1f;
        for (int i = 0; i < patrol.Length; i++)
        {
            if (patrol[i] == null) continue;
            float d = Vector2.Distance(patrol[i].position, her.transform.position);
            if (d > bestDistance) { bestDistance = d; best = i; }
        }
        return best;
    }

    // she left the floor: his patrol here is over for good (not when the Retry reloads it)
    void OnDestroy()
    {
        if (started && psycho.Current != EntityAI.State.Grabbing) GameProgress.Set(StoryFlag.Floor2PatrolDone);
    }

    void OnDrawGizmosSelected()
    {
        if (patrol == null) return;
        Gizmos.color = Color.magenta;
        for (int i = 0; i < patrol.Length; i++)
            if (patrol[i] != null && patrol[(i + 1) % patrol.Length] != null)
                Gizmos.DrawLine(patrol[i].position, patrol[(i + 1) % patrol.Length].position);
        if (stairsTop != null) Gizmos.DrawWireSphere(stairsTop.position, 0.3f);
    }
}
