using UnityEngine;

public class _TestBullet : MonoBehaviour
{
    public ElementType Element;
    public float BaseDamage = 10f;
    public float Speed = 8f;

    public Transform player;

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
        }

        if (player != null)
        {
            Vector3 direction = (player.position - transform.position);
            Initialize(ElementType.Fire, direction);
        }
        else
        {
            Debug.LogWarning("No player found for _TestBullet to target.");
        }
    }

    public void Initialize(ElementType element, Vector3 direction)
    {
        Element = element;
        rb.linearVelocity = direction.normalized * Speed;
    }
}