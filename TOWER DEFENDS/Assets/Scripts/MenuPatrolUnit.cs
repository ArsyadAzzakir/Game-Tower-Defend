using UnityEngine;

public class MenuPatrolUnit : MonoBehaviour
{
    [Header("Jalur Patroli (Tarik Objek Induk Path ke Sini)")]
    public Transform pathParent;
    public float moveSpeed = 1.35f;
    [Tooltip("Titik awal berbeda tiap unit agar langsung tersebar saat menu dibuka")]
    public int startWaypointIndex = 0;

    private Transform[] waypoints;
    private int currentIndex;
    private SpriteRenderer sr;

    private void Start()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (pathParent == null || pathParent.childCount == 0) return;

        waypoints = new Transform[pathParent.childCount];
        for (int i = 0; i < pathParent.childCount; i++)
        {
            waypoints[i] = pathParent.GetChild(i);
        }

        currentIndex = Mathf.Clamp(startWaypointIndex, 0, waypoints.Length - 1);
        transform.position = waypoints[currentIndex].position;
        currentIndex = (currentIndex + 1) % waypoints.Length;
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Transform target = waypoints[currentIndex];
        Vector3 prevPos = transform.position;
        transform.position = Vector3.MoveTowards(transform.position, target.position, moveSpeed * Time.deltaTime);

        // Otomatis menghadap kiri/kanan sesuai arah jalan
        if (sr != null)
        {
            float dx = transform.position.x - prevPos.x;
            if (Mathf.Abs(dx) > 0.001f)
            {
                sr.flipX = dx < 0f;
            }
        }

        if (Vector3.Distance(transform.position, target.position) < 0.08f)
        {
            currentIndex++;
            if (currentIndex >= waypoints.Length)
            {
                // Kembali ke pintu masuk jalur secara mulus
                currentIndex = 0;
                transform.position = waypoints[0].position;
                currentIndex = waypoints.Length > 1 ? 1 : 0;
            }
        }
    }
}